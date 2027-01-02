using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Framework.Common.RateLimiting;

public static class RateLimitingExtensions
{

    public static IServiceCollection AddPortalRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {

        if (services.Any(descriptor => descriptor.ServiceType == typeof(RateLimitingMarker)))
            return services;

        services.AddSingleton<RateLimitingMarker>();
        services.Configure<RateLimitingOptions>(configuration.GetSection(RateLimitingOptions.SectionName));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = OnRejectedAsync;

            options.AddPolicy(RateLimitPolicies.IntegrationService, IntegrationPartition);
            options.AddPolicy(RateLimitPolicies.Login, SensitivePartition);
            options.AddPolicy(RateLimitPolicies.Sensitive, SensitivePartition);

            options.AddPolicy(RateLimitPolicies.Anonymous, AnonymousTierPartition);
            options.AddPolicy(RateLimitPolicies.Upload, UploadPartition);
            options.AddPolicy(RateLimitPolicies.Download, DownloadPartition);

            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PartitionedRateLimiter.Create<HttpContext, string>(GlobalPartition),
                PartitionedRateLimiter.Create<HttpContext, string>(SustainedPartition));
        });

        return services;
    }

    [Obsolete("Call AddPortalRateLimiting(configuration) instead - it registers every shared policy, including the integration one.")]
    public static IServiceCollection AddIntegrationServiceRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
        => services.AddPortalRateLimiting(configuration);

    private static RateLimitPartition<string> GlobalPartition(HttpContext httpContext)
    {
        var endpoint = httpContext.GetEndpoint();

        if (endpoint is null)
            return NoLimiter;

        if (endpoint.Metadata.GetMetadata<DisableRateLimitingAttribute>() is not null
            || endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>() is not null)
            return NoLimiter;

        if (endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            return IsCreateAction(httpContext, endpoint)
                ? UserPartition(httpContext, "create", settings => settings.Create)
                : AuthenticatedPartition(httpContext);

        return SensitivePartition(httpContext);
    }

    private static RateLimitPartition<string> AnonymousTierPartition(HttpContext httpContext)
    {
        var settings = Settings(httpContext);
        if (!settings.Enabled)
            return NoLimiter;

        return FixedWindow(
            $"anon:{ResolveClientIp(httpContext)}:{ResolveEndpointPartitionKey(httpContext)}",
            settings.Anonymous);
    }

    private static RateLimitPartition<string> SensitivePartition(HttpContext httpContext)
    {
        var settings = Settings(httpContext);
        if (!settings.Enabled)
            return NoLimiter;

        return FixedWindow(
            $"sensitive:{ResolveClientIp(httpContext)}:{ResolveEndpointPartitionKey(httpContext)}",
            settings.Sensitive);
    }

    private static RateLimitPartition<string> AuthenticatedPartition(HttpContext httpContext)
    {
        var settings = Settings(httpContext);
        if (!settings.Enabled)
            return NoLimiter;

        var user = httpContext.User;
        if (user.Identity?.IsAuthenticated != true)
            return NoLimiter;

        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            userId = user.Identity.Name;
        if (string.IsNullOrWhiteSpace(userId))
            userId = ResolveClientIp(httpContext);

        return FixedWindow(
            $"user:{userId}:{ResolveEndpointPartitionKey(httpContext)}",
            settings.Authenticated);
    }

    private static RateLimitPartition<string> SustainedPartition(HttpContext httpContext)
    {
        var endpoint = httpContext.GetEndpoint();

        if (endpoint is null
            || endpoint.Metadata.GetMetadata<DisableRateLimitingAttribute>() is not null
            || endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>() is not null
            || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
            || !IsCreateAction(httpContext, endpoint))
            return NoLimiter;

        return UserPartition(httpContext, "create-sustained", settings => settings.CreateSustained);
    }

    private static bool IsCreateAction(HttpContext httpContext, Endpoint endpoint)
    {
        if (HttpMethods.IsGet(httpContext.Request.Method) || HttpMethods.IsHead(httpContext.Request.Method))
            return false;

        var action = endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()?.ActionName;

        return action is not null
               && (action.StartsWith("Create", StringComparison.OrdinalIgnoreCase)
                   || action.StartsWith("Add", StringComparison.OrdinalIgnoreCase));
    }

    private static RateLimitPartition<string> UploadPartition(HttpContext httpContext)
        => UserPartition(httpContext, "upload", settings => settings.Upload, fallBackToClientIp: true);

    private static RateLimitPartition<string> DownloadPartition(HttpContext httpContext)
        => UserPartition(httpContext, "download", settings => settings.Download, fallBackToClientIp: true);

    private static RateLimitPartition<string> UserPartition(
        HttpContext httpContext,
        string prefix,
        Func<RateLimitingOptions, RateLimitTier> tier,
        bool fallBackToClientIp = false)
    {
        var settings = Settings(httpContext);
        if (!settings.Enabled)
            return NoLimiter;

        var userId = ResolveUserId(httpContext);
        if (userId is null)
        {
            if (!fallBackToClientIp)
                return NoLimiter;

            userId = $"ip:{ResolveClientIp(httpContext)}";
        }

        return FixedWindow($"{prefix}:{userId}:{ResolveEndpointPartitionKey(httpContext)}", tier(settings));
    }

    private static string? ResolveUserId(HttpContext httpContext)
    {
        var user = httpContext.User;
        if (user.Identity?.IsAuthenticated != true)
            return null;

        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(userId))
            userId = user.Identity.Name;

        return string.IsNullOrWhiteSpace(userId) ? null : userId;
    }

    private static RateLimitPartition<string> IntegrationPartition(HttpContext httpContext)
    {
        var settings = Settings(httpContext);
        if (!settings.Enabled)
            return NoLimiter;

        var actorKey = httpContext.User.Identity?.IsAuthenticated == true
            ? httpContext.User.Identity!.Name ?? "authenticated"
            : ResolveClientIp(httpContext);

        return FixedWindow(
            $"integration:{actorKey}:{ResolveEndpointPartitionKey(httpContext)}",
            settings.Integration);
    }

    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;

        LogRejection(context.HttpContext);

        if (response.HasStarted)
            return;

        response.StatusCode = StatusCodes.Status429TooManyRequests;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        await response.WriteAsJsonAsync(BaseResponse<object>.Error(SharedResource.TooManyRequests), cancellationToken);
    }

    private static void LogRejection(HttpContext httpContext)
    {
        httpContext.RequestServices.GetService<ILoggerFactory>()
            ?.CreateLogger(typeof(RateLimitingExtensions).FullName!)
            .LogWarning(
                "Rate limit exceeded on {Endpoint} by user {UserId} from {ClientIp}",
                ResolveEndpointPartitionKey(httpContext),
                ResolveUserId(httpContext) ?? "anonymous",
                ResolveClientIp(httpContext));
    }

    private static RateLimitingOptions Settings(HttpContext httpContext)
        => httpContext.RequestServices.GetService<IOptionsMonitor<RateLimitingOptions>>()?.CurrentValue
           ?? new RateLimitingOptions();

    private static readonly RateLimitPartition<string> NoLimiter =
        RateLimitPartition.GetNoLimiter<string>("no-limit");

    private static RateLimitPartition<string> FixedWindow(string partitionKey, RateLimitTier tier)
        => RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = tier.EffectivePermitLimit,
            Window = tier.Window,
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });

    private static string ResolveClientIp(HttpContext httpContext)
    {
        var resolved = httpContext.RequestServices
            .GetService<ISecureClientIpService>()
            ?.GetClientIpAddress();

        if (!string.IsNullOrWhiteSpace(resolved))
            return resolved;

        return httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
    }

    private static string ResolveEndpointPartitionKey(HttpContext httpContext)
    {
        var endpoint = httpContext.GetEndpoint();
        var method = httpContext.Request.Method;

        if (endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>() is { } descriptor)
            return $"{method}:{descriptor.ControllerName}.{descriptor.ActionName}";

        if (endpoint is RouteEndpoint routeEndpoint && routeEndpoint.RoutePattern.RawText is { } pattern)
            return $"{method}:{pattern}";

        return $"{method}:{endpoint?.DisplayName ?? "unknown"}";
    }


}
