using System;

namespace Shasec.Shared.Dto;

/// <summary>
/// DTO for creating a new secret (anonymous or authenticated)
/// </summary>
public class CreateSecretDto
{
    public string Content { get; set; } = string.Empty;
    
    public string ContentType { get; set; } = "text"; // "text" or "file"
    
    public string? FileName { get; set; }
    
    public int LifetimeMinutes { get; set; } = 60;
    
    public string? AllowedIPs { get; set; } // Comma-separated or JSON array
    
    public bool OneTimeRead { get; set; } = false;
    
    public string? Password { get; set; }
    
    public string Language { get; set; } = "en";
    
    public int? ReadWarningThreshold { get; set; } = 100;
}

/// <summary>
/// DTO for retrieving a secret
/// </summary>
public class SecretDto
{
    public Guid Id { get; set; }
    
    public string Content { get; set; } = string.Empty;
    
    public string ContentType { get; set; } = "text";
    
    public string? FileName { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime ExpiresAt { get; set; }
    
    public int AccessCount { get; set; }
    
    public bool PasswordProtected { get; set; }
    
    public string Language { get; set; } = "en";
    
    public int TimeRemainingSeconds => Math.Max(0, (int)(ExpiresAt - DateTime.UtcNow).TotalSeconds);
    
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
}

/// <summary>
/// DTO for secret creation response
/// </summary>
public class CreateSecretResponseDto
{
    public Guid SecretId { get; set; }
    
    public string ShareLink { get; set; } = string.Empty;
    
    public DateTime ExpiresAt { get; set; }
    
    public string Message { get; set; } = "Secret created successfully";
}

/// <summary>
/// DTO for password verification
/// </summary>
public class VerifyPasswordDto
{
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// DTO for retrieving secret with password
/// </summary>
public class RetrieveSecretDto
{
    public string? Password { get; set; }
}
