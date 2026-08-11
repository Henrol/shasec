using System;

namespace Shasec.Data.Entities;

public class User
{
    public int Id { get; set; }
    
    public string Username { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string? PasswordHash { get; set; } // Null for OIDC users
    
    public string? OidcProviderName { get; set; } // "AzureEntra", "Google", etc. (null for local accounts)
    
    public string? OidcSubject { get; set; } // OIDC subject claim (unique identifier from provider)
    
    public string DisplayName { get; set; } = string.Empty;
    
    public bool IsAdmin { get; set; } = false;
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? LastLoginAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
    
    public string? UpdatedBy { get; set; }
}
