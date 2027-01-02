using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Framework.Common.Services;

/// <summary>
///     Secure service to resolve the client's real IP address
///     Prevents IP spoofing by validating X-Forwarded-For against trusted proxies
/// </summary>
public class SecureClientIpService : ISecureClientIpService
{
    // List of trusted proxy IP addresses/ranges
    // Configure these based on your infrastructure (load balancers, reverse proxies, etc.)
    private static readonly HashSet<string> _trustedProxies = new()
    {
        "127.0.0.1", // Localhost
        "::1" // IPv6 localhost
        // Add your load balancer/proxy IPs here
        // Examples:
        // "10.0.0.0/8",     // Private network
        // "172.16.0.0/12",  // Private network
        // "192.168.0.0/16", // Private network
    };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<SecureClientIpService> _logger;

    public SecureClientIpService(
        IHttpContextAccessor httpContextAccessor,
        ILogger<SecureClientIpService> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    /// <summary>
    ///     Gets the client's real IP address securely
    /// </summary>
    /// <returns>The validated client IP address</returns>
    public string? GetClientIpAddress()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null) return null;

        // Get the direct connection IP address (this is always trustworthy)
        var remoteIp = httpContext.Connection.RemoteIpAddress;

        // If there's no remote IP, return null
        if (remoteIp == null)
        {
            _logger.LogWarning("Unable to determine remote IP address");
            return null;
        }

        // Check if the request came through a trusted proxy
        var isTrustedProxy = IsTrustedProxy(remoteIp);

        // Only trust X-Forwarded-For if the request came from a trusted proxy
        if (isTrustedProxy && httpContext.Request.Headers.ContainsKey("X-Forwarded-For"))
        {
            var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].ToString();
            var clientIp = ParseXForwardedFor(forwardedFor);

            if (clientIp != null)
            {
                _logger.LogInformation(
                    "Client IP resolved from X-Forwarded-For: {ClientIp} (via trusted proxy {ProxyIp})",
                    clientIp, remoteIp);
                return clientIp;
            }
        }

        // If not from a trusted proxy, or X-Forwarded-For is invalid,
        // return the direct connection IP
        if (!isTrustedProxy && httpContext.Request.Headers.ContainsKey("X-Forwarded-For"))
            _logger.LogWarning(
                "Ignoring X-Forwarded-For from untrusted source: {RemoteIp}. " +
                "This could be an IP spoofing attempt.",
                remoteIp);

        return remoteIp.ToString();
    }

    /// <summary>
    ///     Parses the X-Forwarded-For header and returns the leftmost (client) IP
    /// </summary>
    /// <param name="forwardedFor">The X-Forwarded-For header value</param>
    /// <returns>The client IP address, or null if invalid</returns>
    private string? ParseXForwardedFor(string forwardedFor)
    {
        if (string.IsNullOrWhiteSpace(forwardedFor)) return null;

        // X-Forwarded-For format: client, proxy1, proxy2
        // We want the leftmost (client) IP
        var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (ips.Length == 0) return null;

        // Take the first IP (client IP) and validate it
        var clientIp = ips[0].Trim();

        // Validate that it's a real IP address and not a malicious value
        if (IPAddress.TryParse(clientIp, out var parsedIp))
        {
            // Additional check: reject obviously fake IPs
            if (IsValidPublicIp(parsedIp)) return clientIp;

            _logger.LogWarning("X-Forwarded-For contains invalid IP: {ClientIp}", clientIp);
        }

        return null;
    }

    /// <summary>
    ///     Checks if an IP address belongs to a trusted proxy
    /// </summary>
    private bool IsTrustedProxy(IPAddress ipAddress)
    {
        var ipString = ipAddress.ToString();

        // Check if it's in our trusted list
        if (_trustedProxies.Contains(ipString)) return true;

        // Check for localhost
        if (IPAddress.IsLoopback(ipAddress)) return true;

        // Add CIDR range checking here if needed
        // For now, we only check exact matches

        return false;
    }

    /// <summary>
    ///     Validates if an IP address is a valid public IP
    ///     Rejects localhost, private networks, and special-use addresses
    /// </summary>
    private bool IsValidPublicIp(IPAddress ipAddress)
    {
        // Reject localhost
        if (IPAddress.IsLoopback(ipAddress)) return false;

        // For IPv4, check if it's a private network
        if (ipAddress.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = ipAddress.GetAddressBytes();

            // Reject private networks (10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16)
            if (bytes[0] == 10 ||
                (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                (bytes[0] == 192 && bytes[1] == 168))
                return false;

            // Reject link-local (169.254.0.0/16)
            if (bytes[0] == 169 && bytes[1] == 254) return false;

            // Reject multicast (224.0.0.0/4)
            if (bytes[0] >= 224 && bytes[0] <= 239) return false;
        }

        return true;
    }
}
