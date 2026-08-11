using Microsoft.AspNetCore.Mvc;
using Shasec.Data;
using Shasec.Shared.Dto;
using Shasec.Common;
using Shasec.Common.Utilities;
using Microsoft.EntityFrameworkCore;

namespace Shasec.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ShasecDbContext _dbContext;
    private readonly ILogger<AuthController> _logger;
    private readonly IConfiguration _configuration;

    public AuthController(ShasecDbContext dbContext, ILogger<AuthController> logger, IConfiguration configuration)
    {
        _dbContext = dbContext;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Login with username and password (local accounts only)
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginDto dto)
    {
        try
        {
            if (string.IsNullOrEmpty(dto.Username) || string.IsNullOrEmpty(dto.Password))
                return BadRequest(new LoginResponseDto 
                { 
                    Success = false, 
                    ErrorMessage = "Username and password are required" 
                });

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Username == dto.Username && string.IsNullOrEmpty(u.OidcProviderName));

            if (user == null || string.IsNullOrEmpty(user.PasswordHash) || 
                !PasswordHasher.VerifyPassword(dto.Password, user.PasswordHash))
            {
                _logger.LogWarning($"Failed login attempt for user: {dto.Username}");
                return Unauthorized(new LoginResponseDto 
                { 
                    Success = false, 
                    ErrorMessage = "Invalid username or password" 
                });
            }

            if (!user.IsActive)
            {
                return Unauthorized(new LoginResponseDto 
                { 
                    Success = false, 
                    ErrorMessage = "User account is disabled" 
                });
            }

            // Update last login
            user.LastLoginAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation($"User logged in: {user.Username}");

            // Generate JWT token
            var token = GenerateJwtToken(user);

            return Ok(new LoginResponseDto
            {
                Success = true,
                Token = token,
                User = new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    DisplayName = user.DisplayName,
                    IsAdmin = user.IsAdmin,
                    CreatedAt = user.CreatedAt
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(500, new LoginResponseDto 
            { 
                Success = false, 
                ErrorMessage = Common.Constants.ErrorMessages.ServerError 
            });
        }
    }

    /// <summary>
    /// Get current user information (requires auth token)
    /// </summary>
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        try
        {
            var userIdClaim = User.FindFirst("sub")?.Value ?? User.FindFirst("userid")?.Value;
            
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                return Unauthorized();

            var user = await _dbContext.Users.FindAsync(userId);
            
            if (user == null || !user.IsActive)
                return Unauthorized();

            return Ok(new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                DisplayName = user.DisplayName,
                IsAdmin = user.IsAdmin,
                CreatedAt = user.CreatedAt
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current user");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// Logout (invalidates token on client side)
    /// </summary>
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _logger.LogInformation("User logged out");
        return Ok(new { message = Common.Constants.SuccessMessages.LogoutSuccess });
    }

    /// <summary>
    /// OIDC callback handler
    /// </summary>
    [HttpPost("oidc/callback")]
    public async Task<ActionResult<LoginResponseDto>> OidcCallback([FromBody] dynamic callbackData)
    {
        try
        {
            // This would handle OIDC provider callbacks
            // Implementation depends on specific OIDC provider configuration
            
            _logger.LogInformation("OIDC callback received");
            
            return Ok(new LoginResponseDto 
            { 
                Success = false, 
                ErrorMessage = "OIDC implementation pending" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling OIDC callback");
            return StatusCode(500, new LoginResponseDto 
            { 
                Success = false, 
                ErrorMessage = Common.Constants.ErrorMessages.ServerError 
            });
        }
    }

    private string GenerateJwtToken(Data.Entities.User user)
    {
        // Simple JWT generation - in production use proper JWT library
        var jwtSecret = _configuration["Jwt:Secret"];
        var jwtIssuer = _configuration["Jwt:Issuer"] ?? "Shasec";
        var jwtAudience = _configuration["Jwt:Audience"] ?? "Shasec";
        var jwtExpiration = _configuration.GetValue<int>("Jwt:ExpirationMinutes", 60);

        // This is a placeholder. In production, use a proper JWT library like System.IdentityModel.Tokens.Jwt
        var tokenData = $"{user.Id}|{user.Username}|{DateTime.UtcNow.AddMinutes(jwtExpiration):O}";
        var tokenBytes = System.Text.Encoding.UTF8.GetBytes(tokenData);
        return Convert.ToBase64String(tokenBytes);
    }
}
