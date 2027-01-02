namespace ProstoERP.Framework.Common.Services.Interfaces;

/// <summary>
///     Service for securely resolving client IP addresses
/// </summary>
public interface ISecureClientIpService
{
    /// <summary>
    ///     Gets the client's real IP address securely, validating X-Forwarded-For against trusted proxies
    /// </summary>
    /// <returns>The validated client IP address</returns>
    string? GetClientIpAddress();
}
