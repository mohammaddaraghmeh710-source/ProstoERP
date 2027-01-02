using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.Common.Mobile;
using ProstoERP.Framework.Common.Extensions;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Framework.Common.Mobile;

public static class EmployeeEndpointExtensions
{
    // For legacy GETs whose only input is the employee session. Never bind identity from the URL.
    public static RouteHandlerBuilder MapEmployeeGet<TService, TRequest, TData, TResponse>(
        this IEndpointRouteBuilder routes, string pattern,
        Func<TService, TRequest, CancellationToken, Task<TData>> execute)
        where TService : class
        where TRequest : class
    {
        return routes.MapGet(pattern, async (HttpContext http, CancellationToken token) =>
        {
            var session = http.Features.Get<EmployeeSession>();
            var request = http.Features.Get<TRequest>();
            if (session is null || request is null)
                return EmployeeSessionFilter.Unauthorized(http);

            // Minimal API parameter binding precedes filters. Defer scoped persistence until validation passes.
            var service = http.RequestServices.GetRequiredService<TService>();
            var data = await execute(service, request, token);
            var mapper = http.RequestServices.GetRequiredService<MagicMapper>();
            return MobileResponse.Json(mapper.Map<TResponse>((data, session)));
        })
        .Produces<TResponse>()
        .Produces(401).Produces(403).Produces(429).Produces(500)
        .AddEndpointFilter<EmployeeSessionFilter>()
        .ValidateMappedRequest(
            http => http.RequestServices.GetRequiredService<MagicMapper>()
                .Map<TRequest>(http.Features.Get<EmployeeSession>()!),
            EmployeeSessionFilter.Unauthorized);
    }
}
