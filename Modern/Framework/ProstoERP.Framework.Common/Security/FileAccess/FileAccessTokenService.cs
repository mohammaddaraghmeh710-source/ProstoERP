using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace ProstoERP.Framework.Common.Security.FileAccess;

public sealed class FileAccessTokenService(IDataProtectionProvider provider,
    IHttpContextAccessor accessor, IOptions<FileAccessOptions> options) : IFileAccessTokenService
{
    private ITimeLimitedDataProtector Protector()
    {
        var user = accessor.HttpContext?.User ?? throw new InvalidOperationException();
        var caller = user.Identity?.IsAuthenticated == true
            ? "user:" + (user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException())
            : "anonymous";
        return provider.CreateProtector("ProstoERP.FileAccess", caller).ToTimeLimitedDataProtector();
    }

    public string Create(Guid fileId)
    {
        if (fileId == Guid.Empty) throw new ArgumentException(nameof(fileId));
        return Protector().Protect(fileId.ToString("N"), options.Value.TokenLifetime);
    }

    public bool Validate(string? requestId, Guid fileId)
    {
        if (fileId == Guid.Empty || string.IsNullOrWhiteSpace(requestId)) return false;
        try
        {
            return Protector().Unprotect(requestId) == fileId.ToString("N");
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
