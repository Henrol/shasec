using Org.BouncyCastle.Crypto.Generators;
using System;
using System.Text;

namespace Shasec.Common.Utilities;

/// <summary>
/// Utility class for password hashing and verification using bcrypt
/// </summary>
public static class PasswordHasher
{
    private const int WorkFactor = 12; // Bcrypt cost factor
    
    /// <summary>
    /// Hash a password using bcrypt
    /// </summary>
    public static string HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be null or empty", nameof(password));
        
        var salt = BCrypt.Net.BCrypt.GenerateSalt(WorkFactor);
        return BCrypt.Net.BCrypt.HashPassword(password, salt);
    }
    
    /// <summary>
    /// Verify a password against a hash
    /// </summary>
    public static bool VerifyPassword(string password, string hash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hash))
            return false;
        
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch
        {
            return false;
        }
    }
}
