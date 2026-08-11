using Microsoft.AspNetCore.Mvc;
using Shasec.Data;
using Shasec.Shared.Dto;
using Shasec.Common;
using Shasec.Common.Utilities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Shasec.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SecretsController : ControllerBase
{
    private readonly ShasecDbContext _dbContext;
    private readonly ILogger<SecretsController> _logger;
    private readonly IConfiguration _configuration;

    public SecretsController(ShasecDbContext dbContext, ILogger<SecretsController> logger, IConfiguration configuration)
    {
        _dbContext = dbContext;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Create a new secret (anonymous or authenticated)
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CreateSecretResponseDto>> CreateSecret([FromBody] CreateSecretDto dto)
    {
        try
        {
            if (string.IsNullOrEmpty(dto.Content))
                return BadRequest(new { error = "Content is required" });

            if (dto.LifetimeMinutes < Common.Constants.MinSecretLifetimeMinutes || 
                dto.LifetimeMinutes > Common.Constants.MaxSecretLifetimeMinutes)
                return BadRequest(new { error = $"Lifetime must be between {Common.Constants.MinSecretLifetimeMinutes} and {Common.Constants.MaxSecretLifetimeMinutes} minutes" });

            // Verify IP is allowed if restricted
            if (!string.IsNullOrEmpty(dto.AllowedIPs))
            {
                var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
                if (!IpAddressValidator.IsIpAllowed(clientIp ?? "", dto.AllowedIPs))
                {
                    _logger.LogWarning($"Attempt to create secret with restricted IP from {clientIp}");
                    return StatusCode(403, new { error = Constants.ErrorMessages.AccessDenied });
                }
            }

            var secretId = Guid.NewGuid();
            var expiresAt = DateTime.UtcNow.AddMinutes(dto.LifetimeMinutes);

            var secret = new Data.Entities.Secret
            {
                Id = secretId,
                Content = EncryptContent(dto.Content),
                ContentType = dto.ContentType,
                FileName = dto.FileName,
                ExpiresAt = expiresAt,
                AllowedIPs = dto.AllowedIPs,
                OneTimeRead = dto.OneTimeRead,
                PasswordProtected = !string.IsNullOrEmpty(dto.Password),
                PasswordHash = string.IsNullOrEmpty(dto.Password) ? null : PasswordHasher.HashPassword(dto.Password),
                Language = dto.Language ?? Common.Constants.DefaultLanguage,
                ReadWarningThreshold = dto.ReadWarningThreshold ?? Common.Constants.DefaultReadWarningThreshold,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Secrets.Add(secret);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation($"Secret created: {secretId}");

            return Ok(new CreateSecretResponseDto
            {
                SecretId = secretId,
                ShareLink = $"/secrets/{secretId}",
                ExpiresAt = expiresAt,
                Message = Common.Constants.SuccessMessages.SecretCreated
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating secret");
            return StatusCode(500, new { error = Common.Constants.ErrorMessages.ServerError });
        }
    }

    /// <summary>
    /// Retrieve a secret by ID
    /// </summary>
    [HttpGet("{secretId}")]
    public async Task<ActionResult<SecretDto>> GetSecret(Guid secretId, [FromQuery] string? password = null)
    {
        try
        {
            var secret = await _dbContext.Secrets.FindAsync(secretId);

            if (secret == null || secret.IsExpired || DateTime.UtcNow >= secret.ExpiresAt)
                return NotFound(new { error = Common.Constants.ErrorMessages.SecretNotFound });

            // Verify IP restriction
            var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (!IpAddressValidator.IsIpAllowed(clientIp ?? "", secret.AllowedIPs))
            {
                _logger.LogWarning($"Unauthorized IP access attempt to secret {secretId} from {clientIp}");
                return StatusCode(403, new { error = Constants.ErrorMessages.AccessDenied });
            }

            // Verify password if required
            if (secret.PasswordProtected && !PasswordHasher.VerifyPassword(password ?? "", secret.PasswordHash ?? ""))
                return Unauthorized(new { error = Common.Constants.ErrorMessages.InvalidPassword });

            // Check access count
            secret.AccessCount++;
            if (secret.AccessCount > (secret.ReadWarningThreshold ?? Common.Constants.DefaultReadWarningThreshold))
                _logger.LogWarning($"Secret {secretId} accessed unusually many times: {secret.AccessCount}");

            // Handle one-time read
            if (secret.OneTimeRead)
            {
                secret.IsExpired = true;
                secret.DeletedAt = DateTime.UtcNow;
                secret.DeleteReason = "One-time read accessed";
            }

            await _dbContext.SaveChangesAsync();

            var dto = new SecretDto
            {
                Id = secret.Id,
                Content = DecryptContent(secret.Content),
                ContentType = secret.ContentType,
                FileName = secret.FileName,
                CreatedAt = secret.CreatedAt,
                ExpiresAt = secret.ExpiresAt,
                AccessCount = secret.AccessCount,
                PasswordProtected = secret.PasswordProtected,
                Language = secret.Language
            };

            return Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error retrieving secret {secretId}");
            return StatusCode(500, new { error = Common.Constants.ErrorMessages.ServerError });
        }
    }

    /// <summary>
    /// Verify password for a secret without retrieving it
    /// </summary>
    [HttpPost("{secretId}/verify-password")]
    public async Task<ActionResult<dynamic>> VerifyPassword(Guid secretId, [FromBody] VerifyPasswordDto dto)
    {
        try
        {
            var secret = await _dbContext.Secrets.FindAsync(secretId);

            if (secret == null || secret.IsExpired)
                return NotFound(new { error = Common.Constants.ErrorMessages.SecretNotFound });

            if (!secret.PasswordProtected)
                return BadRequest(new { error = "Secret is not password protected" });

            var isValid = PasswordHasher.VerifyPassword(dto.Password, secret.PasswordHash ?? "");
            return Ok(new { valid = isValid });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error verifying password for secret {secretId}");
            return StatusCode(500, new { error = Common.Constants.ErrorMessages.ServerError });
        }
    }

    /// <summary>
    /// Delete a secret (creator or admin)
    /// </summary>
    [HttpDelete("{secretId}")]
    public async Task<ActionResult> DeleteSecret(Guid secretId)
    {
        try
        {
            var secret = await _dbContext.Secrets.FindAsync(secretId);

            if (secret == null)
                return NotFound(new { error = Common.Constants.ErrorMessages.SecretNotFound });

            secret.IsExpired = true;
            secret.DeletedAt = DateTime.UtcNow;
            secret.DeleteReason = "Manually deleted";

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation($"Secret deleted: {secretId}");
            return Ok(new { message = Common.Constants.SuccessMessages.SecretDeleted });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting secret {secretId}");
            return StatusCode(500, new { error = Common.Constants.ErrorMessages.ServerError });
        }
    }

    private string EncryptContent(string content)
    {
        var keyString = _configuration["Encryption:Key"] ?? "DEFAULT_CHANGE_ME_32CHARS_MINIMUM";
        var key = Encoding.UTF8.GetBytes(keyString.PadRight(32).Substring(0, 32));
        using (var aes = Aes.Create())
        {
            aes.Key = key;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            var iv = aes.IV;
            using (var encryptor = aes.CreateEncryptor(aes.Key, iv))
            using (var ms = new MemoryStream())
            {
                ms.Write(iv, 0, iv.Length);
                using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                using (var sw = new StreamWriter(cs))
                {
                    sw.Write(content);
                }
                return Convert.ToBase64String(ms.ToArray());
            }
        }
    }

    private string DecryptContent(string encryptedContent)
    {
        try
        {
            var keyString = _configuration["Encryption:Key"] ?? "DEFAULT_CHANGE_ME_32CHARS_MINIMUM";
            var key = Encoding.UTF8.GetBytes(keyString.PadRight(32).Substring(0, 32));
            var buffer = Convert.FromBase64String(encryptedContent);

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                var iv = new byte[aes.IV.Length];
                Array.Copy(buffer, 0, iv, 0, iv.Length);

                using (var decryptor = aes.CreateDecryptor(aes.Key, iv))
                using (var ms = new MemoryStream(buffer, iv.Length, buffer.Length - iv.Length))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs))
                {
                    return sr.ReadToEnd();
                }
            }
        }
        catch
        {
            return "[Decryption failed]";
        }
    }
}
