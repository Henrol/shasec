using Microsoft.AspNetCore.Mvc;
using Shasec.Data;
using Shasec.Shared.Dto;
using Shasec.Common;
using Shasec.Common.Utilities;
using Microsoft.EntityFrameworkCore;

namespace Shasec.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly ShasecDbContext _dbContext;
    private readonly ILogger<AdminController> _logger;

    public AdminController(ShasecDbContext dbContext, ILogger<AdminController> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Create a local user (admin only)
    /// </summary>
    [HttpPost("users")]
    public async Task<ActionResult<UserDto>> CreateUser([FromBody] CreateUserDto dto)
    {
        try
        {
            if (!User.IsInRole("Admin"))
                return StatusCode(403, new { error = "Access denied" });

            if (string.IsNullOrEmpty(dto.Username) || string.IsNullOrEmpty(dto.Password) || 
                string.IsNullOrEmpty(dto.Email))
                return BadRequest(new { error = "Username, email, and password are required" });

            var existingUser = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Username == dto.Username);
            
            if (existingUser != null)
                return BadRequest(new { error = "Username already exists" });

            var user = new Data.Entities.User
            {
                Username = dto.Username,
                Email = dto.Email,
                DisplayName = dto.DisplayName,
                PasswordHash = PasswordHasher.HashPassword(dto.Password),
                IsAdmin = dto.IsAdmin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation($"User created by admin: {user.Username}");

            return CreatedAtAction(nameof(GetUser), new { userId = user.Id }, new UserDto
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
            _logger.LogError(ex, "Error creating user");
            return StatusCode(500, new { error = Constants.ErrorMessages.ServerError });
        }
    }

    /// <summary>
    /// Get user by ID (admin only)
    /// </summary>
    [HttpGet("users/{userId}")]
    public async Task<ActionResult<UserDto>> GetUser(int userId)
    {
        try
        {
            if (!User.IsInRole("Admin"))
                return StatusCode(403, new { error = "Access denied" });

            var user = await _dbContext.Users.FindAsync(userId);

            if (user == null)
                return NotFound();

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
            _logger.LogError(ex, $"Error getting user {userId}");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// List all users (admin only)
    /// </summary>
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserDto>>> ListUsers([FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        try
        {
            if (!User.IsInRole("Admin"))
                return StatusCode(403, new { error = "Access denied" });

            var users = await _dbContext.Users
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    Email = u.Email,
                    DisplayName = u.DisplayName,
                    IsAdmin = u.IsAdmin,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error listing users");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// Delete user (admin only)
    /// </summary>
    [HttpDelete("users/{userId}")]
    public async Task<ActionResult> DeleteUser(int userId)
    {
        try
        {
            if (!User.IsInRole("Admin"))
                return StatusCode(403, new { error = "Access denied" });

            var user = await _dbContext.Users.FindAsync(userId);

            if (user == null)
                return NotFound();

            user.IsActive = false;
            user.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation($"User deleted by admin: {user.Username}");

            return Ok(new { message = "User deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting user {userId}");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// Get audit logs (admin only)
    /// </summary>
    [HttpGet("audit-logs")]
    public async Task<ActionResult<IEnumerable<dynamic>>> GetAuditLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        try
        {
            if (!User.IsInRole("Admin"))
                return StatusCode(403, new { error = "Access denied" });

            var logs = await _dbContext.AuditLogs
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new
                {
                    l.Id,
                    l.UserId,
                    l.Action,
                    l.EntityType,
                    l.EntityId,
                    l.Details,
                    l.IpAddress,
                    l.Success,
                    l.ErrorMessage,
                    l.Timestamp
                })
                .ToListAsync();

            return Ok(logs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audit logs");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// Get system stats (admin only)
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<dynamic>> GetStats()
    {
        try
        {
            if (!User.IsInRole("Admin"))
                return StatusCode(403, new { error = "Access denied" });

            var totalUsers = await _dbContext.Users.CountAsync();
            var totalSecrets = await _dbContext.Secrets.CountAsync();
            var expiredSecrets = await _dbContext.Secrets.Where(s => s.IsExpired).CountAsync();
            var activeSecrets = totalSecrets - expiredSecrets;

            return Ok(new
            {
                totalUsers,
                totalSecrets,
                activeSecrets,
                expiredSecrets,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting stats");
            return StatusCode(500);
        }
    }
}
