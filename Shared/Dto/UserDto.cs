using System;

namespace Shasec.Shared.Dto;

/// <summary>
/// DTO for user login
/// </summary>
public class LoginDto
{
    public string Username { get; set; } = string.Empty;
    
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// DTO for login response
/// </summary>
public class LoginResponseDto
{
    public bool Success { get; set; }
    
    public string? Token { get; set; }
    
    public UserDto? User { get; set; }
    
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// DTO for user information
/// </summary>
public class UserDto
{
    public int Id { get; set; }
    
    public string Username { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string DisplayName { get; set; } = string.Empty;
    
    public bool IsAdmin { get; set; }
    
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO for creating a local user (admin only)
/// </summary>
public class CreateUserDto
{
    public string Username { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string DisplayName { get; set; } = string.Empty;
    
    public string Password { get; set; } = string.Empty;
    
    public bool IsAdmin { get; set; } = false;
}
