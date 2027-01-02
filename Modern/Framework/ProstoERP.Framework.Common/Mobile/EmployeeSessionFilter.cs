using ProstoERP.Contracts.Common.Resources.Shared;
using System.Buffers.Text;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProstoERP.Contracts.Common.Mobile;

namespace ProstoERP.Framework.Common.Mobile;

public sealed class EmployeeSessionFilter(IConfiguration configuration, ILogger<EmployeeSessionFilter> logger)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext invocation, EndpointFilterDelegate next)
    {
        var http = invocation.HttpContext;
        http.Response.Headers.CacheControl = "private, no-store";
        if (!http.Request.IsHttps && !configuration.GetValue<bool>("MobileApi:AllowHttp"))
            return MobileResponse.Error(403, "HTTPS_REQUIRED", SharedResource.HttpsRequired);

        var hash = GetTokenHash(http.Request);
        if (hash is null)
            return Unauthorized(http);

        EmployeeSession? session;
        try
        {
            var idleMinutes = configuration.GetValue("MobileApi:IdleMinutes", 480);
            if (idleMinutes is < 1 or > 525600)
                throw new InvalidOperationException("Invalid MobileApi:IdleMinutes.");

            var store = http.RequestServices.GetRequiredService<IEmployeeSessionStore>();
            session = await store.AuthenticateAsync(hash, idleMinutes, http.RequestAborted);
        }
        catch (Exception ex) when (!http.RequestAborted.IsCancellationRequested)
        {
            logger.LogError("Employee authentication failed ({ErrorType})", ex.GetType().Name);
            return MobileResponse.Error(500, "SERVER_ERROR", SharedResource.AuthenticationFailed);
        }

        if (session is null)
            return Unauthorized(http);

        http.Features.Set(session);
        http.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, session.UserID.ToString(System.Globalization.CultureInfo.InvariantCulture))],
            "Bearer"));
        return await next(invocation);
    }

    private static byte[]? GetTokenHash(HttpRequest request)
    {
        if (request.Headers.Authorization.Count != 1 ||
            !AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var header) ||
            !header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) ||
            header.Parameter is not { Length: 43 } token)
            return null;

        Span<byte> bytes = stackalloc byte[32];
        if (!Base64Url.IsValid(token) || !Base64Url.TryDecodeFromChars(token, bytes, out var count) ||
            count != bytes.Length ||
            Base64Url.EncodeToString(bytes) != token)
            return null;

        return SHA256.HashData(bytes);
    }

    public static IResult Unauthorized(HttpContext http)
    {
        http.Response.Headers.WWWAuthenticate = "Bearer";
        return MobileResponse.Error(401, "SESSION_INVALID", SharedResource.SessionInvalid);
    }
}
