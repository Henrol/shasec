using System;

namespace Shasec.Data.Entities;

public class Secret
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public string Content { get; set; } = string.Empty;
    
    public string ContentType { get; set; } = "text"; // "text" or "file"
    
    public string? FileName { get; set; }
    
    public int? CreatedByUserId { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime ExpiresAt { get; set; }
    
    public string? AllowedIPs { get; set; } // JSON array of IP addresses
    
    public bool OneTimeRead { get; set; } = false;
    
    public int AccessCount { get; set; } = 0;
    
    public bool IsExpired { get; set; } = false;
    
    public bool PasswordProtected { get; set; } = false;
    
    public string? PasswordHash { get; set; } // Bcrypt hashed password
    
    public string Language { get; set; } = "en";
    
    public int? ReadWarningThreshold { get; set; } = 100; // Warn if more than this many reads
    
    public DateTime? DeletedAt { get; set; }
    
    public string? DeleteReason { get; set; }
}
