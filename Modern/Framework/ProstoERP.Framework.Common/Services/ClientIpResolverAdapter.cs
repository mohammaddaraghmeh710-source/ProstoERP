using ProstoERP.Framework.Common.Services.Interfaces;
using ProstoERP.Framework.HttpClient.Services;

namespace ProstoERP.Framework.Common.Services;

/// <summary>
///     Adapter to make SecureClientIpService available as IClientIpResolver
/// </summary>
public class ClientIpResolverAdapter : IClientIpResolver
{
    private readonly ISecureClientIpService _secureClientIpService;

    public ClientIpResolverAdapter(ISecureClientIpService secureClientIpService)
    {
        _secureClientIpService = secureClientIpService;
    }

    public string? GetClientIpAddress()
    {
        return _secureClientIpService.GetClientIpAddress();
    }
}
