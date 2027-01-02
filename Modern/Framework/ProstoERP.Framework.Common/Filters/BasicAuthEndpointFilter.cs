using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ProstoERP.Framework.Common.Filters;

public sealed class BasicAuthEndpointFilter : IEndpointFilter
{
    private readonly string _configSectionPath;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BasicAuthEndpointFilter> _logger;

    public BasicAuthEndpointFilter(
        string configSectionPath,
        IConfiguration configuration,
        ILogger<BasicAuthEndpointFilter> logger)
    {
        _configSectionPath = configSectionPath;
        _configuration = configuration;
        _logger = logger;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var section = _configuration.GetSection(_configSectionPath);
        var expectedUser = section["Username"];
        var expectedPass = section["Password"];

        if (string.IsNullOrEmpty(expectedUser) && string.IsNullOrEmpty(expectedPass))
        {
            _logger.LogWarning("Basic auth is not configured at {Section}; allowing request without validation.", _configSectionPath);
            return await next(context);
        }

        var http = context.HttpContext;
        if (!http.Request.Headers.TryGetValue("Authorization", out var authValues))
            return Results.Unauthorized();

        var authHeader = authValues.ToString();
        if (!AuthenticationHeaderValue.TryParse(authHeader, out var auth)
            || !string.Equals(auth.Scheme, "Basic", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(auth.Parameter))
            return Results.Unauthorized();

        string decoded;
        try
        {
            var bytes = Convert.FromBase64String(auth.Parameter);
            decoded = Encoding.UTF8.GetString(bytes);
        }
        catch (FormatException)
        {
            return Results.Unauthorized();
        }

        var colon = decoded.IndexOf(':');
        if (colon < 0)
            return Results.Unauthorized();

        var user = decoded[..colon];
        var pass = decoded[(colon + 1)..];

        if (user != expectedUser || pass != expectedPass)
        {
            _logger.LogWarning("Basic authentication failed for user {User}.", user);
            return Results.Unauthorized();
        }

        return await next(context);
    }
}
