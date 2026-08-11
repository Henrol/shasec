using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace Shasec.Common.Utilities;

/// <summary>
/// Utility class for IP address validation and checking
/// </summary>
public static class IpAddressValidator
{
    /// <summary>
    /// Check if an IP address is allowed based on allowed IPs list
    /// </summary>
    public static bool IsIpAllowed(string ipToCheck, string? allowedIpsJson)
    {
        if (string.IsNullOrEmpty(allowedIpsJson))
            return true; // No restrictions
        
        try
        {
            var allowedIps = System.Text.Json.JsonSerializer.Deserialize<List<string>>(allowedIpsJson);
            if (allowedIps == null || allowedIps.Count == 0)
                return true;
            
            return allowedIps.Any(ip => IsIpInRange(ipToCheck, ip));
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// Check if an IP matches a single IP or CIDR range
    /// </summary>
    private static bool IsIpInRange(string ipToCheck, string ipRange)
    {
        if (!IPAddress.TryParse(ipToCheck, out var checkIp))
            return false;
        
        // Check for exact match
        if (ipRange.Contains("/"))
        {
            // CIDR notation
            return IsIpInCidrRange(checkIp, ipRange);
        }
        else
        {
            // Exact IP
            if (IPAddress.TryParse(ipRange, out var rangeIp))
                return checkIp.Equals(rangeIp);
        }
        
        return false;
    }
    
    /// <summary>
    /// Check if IP is within a CIDR range
    /// </summary>
    private static bool IsIpInCidrRange(IPAddress ipToCheck, string cidrRange)
    {
        try
        {
            var parts = cidrRange.Split('/');
            if (parts.Length != 2)
                return false;
            
            if (!IPAddress.TryParse(parts[0], out var networkAddress))
                return false;
            
            if (!int.TryParse(parts[1], out var maskBits))
                return false;
            
            var addressBytes = ipToCheck.GetAddressBytes();
            var networkBytes = networkAddress.GetAddressBytes();
            
            if (addressBytes.Length != networkBytes.Length)
                return false;
            
            var maskBytes = GetMaskBytes(maskBits, addressBytes.Length);
            
            for (int i = 0; i < addressBytes.Length; i++)
            {
                if ((addressBytes[i] & maskBytes[i]) != (networkBytes[i] & maskBytes[i]))
                    return false;
            }
            
            return true;
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// Get mask bytes for CIDR notation
    /// </summary>
    private static byte[] GetMaskBytes(int maskBits, int addressLength)
    {
        var maskBytes = new byte[addressLength];
        var totalBits = addressLength * 8;
        
        if (maskBits >= totalBits)
        {
            for (int i = 0; i < addressLength; i++)
                maskBytes[i] = 0xFF;
        }
        else
        {
            var remainingBits = maskBits;
            for (int i = 0; i < addressLength; i++)
            {
                if (remainingBits >= 8)
                {
                    maskBytes[i] = 0xFF;
                    remainingBits -= 8;
                }
                else if (remainingBits > 0)
                {
                    maskBytes[i] = (byte)(0xFF << (8 - remainingBits));
                    remainingBits = 0;
                }
                else
                {
                    maskBytes[i] = 0x00;
                }
            }
        }
        
        return maskBytes;
    }
}
