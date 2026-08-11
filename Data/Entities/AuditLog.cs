using System;

namespace Shasec.Data.Entities;

public class AuditLog
{
    public int Id { get; set; }
    
    public int? UserId { get; set; }
    
    public string Action { get; set; } = string.Empty; // "SecretCreated", "SecretRead", "SecretDeleted", etc.
    
    public string EntityType { get; set; } = string.Empty; // "Secret", "User", etc.
    
    public string? EntityId { get; set; }
    
    public string? Details { get; set; } // JSON details
    
    public string? IpAddress { get; set; }
    
    public bool Success { get; set; } = true;
    
    public string? ErrorMessage { get; set; }
    
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
