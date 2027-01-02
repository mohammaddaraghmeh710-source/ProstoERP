namespace ProstoERP.Framework.HttpClient.Services;

/// <summary>
///     Interface for resolving client IP addresses securely
/// </summary>
public interface IClientIpResolver
{
    /// <summary>
    ///     Gets the client's real IP address securely
    /// </summary>
    /// <returns>The validated client IP address</returns>
    string? GetClientIpAddress();
}
