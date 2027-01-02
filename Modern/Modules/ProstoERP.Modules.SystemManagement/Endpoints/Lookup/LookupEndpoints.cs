using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup;
using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

internal static class LookupEndpoints
{
    public static void MapRead<TService, TResult>(IEndpointRouteBuilder routes, string catalog)
        where TService : class, IReadOnlyLookupService<TResult>
    {
        var group = Group(routes, catalog, "Read");
        group.MapPost("/query", async (HttpContext http, LookupGridRequest request, CancellationToken token) =>
            Respond(await http.RequestServices.GetRequiredService<TService>().GetPagedResultAsync(request, token)))
            .ValidateRequest<LookupGridRequest>();
        group.MapGet("/{objectKey:guid}", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            Respond(await http.RequestServices.GetRequiredService<TService>().GetByIdAsync(objectKey, token)));
    }

    public static void MapWrite<TService, TResult, TRequest>(IEndpointRouteBuilder routes, string catalog)
        where TService : class, ILookupService<TResult, TRequest> where TRequest : class
    {
        var group = Group(routes, catalog, "Write");
        group.MapPost("/", async (HttpContext http, TRequest request, CancellationToken token) =>
            Respond(await http.RequestServices.GetRequiredService<TService>().CreateAsync(request, token)))
            .ValidateRequest<TRequest>();
        group.MapPut("/{objectKey:guid}", async (HttpContext http, Guid objectKey, TRequest request, CancellationToken token) =>
            Respond(await http.RequestServices.GetRequiredService<TService>().UpdateAsync(objectKey, request, token)))
            .ValidateRequest<TRequest>();
        group.MapDelete("/{objectKey:guid}", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            Respond(await http.RequestServices.GetRequiredService<TService>().DeleteAsync(objectKey, token)));
        group.MapPut("/{objectKey:guid}/activate", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            Respond(await http.RequestServices.GetRequiredService<TService>().SetActive(objectKey, token)));
        group.MapPut("/{objectKey:guid}/deactivate", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            Respond(await http.RequestServices.GetRequiredService<TService>().SetInactive(objectKey, token)));
    }

    private static RouteGroupBuilder Group(IEndpointRouteBuilder routes, string catalog, string operation)
    {
        var group = routes.MapGroup($"/SystemManagementApi/{catalog}").WithTags(catalog);
        var permission = $"SystemManagement.{catalog}.{operation}";
        group.AddEndpointFilter(async (context, next) =>
        {
            // These catalogs are global. Only a trusted portal principal may hold this grant.
            var identity = context.HttpContext.User.Identities.FirstOrDefault(item =>
                item.IsAuthenticated && item.AuthenticationType == "Portal");
            if (identity is null)
                return Results.Json(BaseResponse<bool>.Error(SharedResource.AuthenticationFailed), statusCode: 401);
            if (string.IsNullOrWhiteSpace(identity.FindFirst(ClaimTypes.NameIdentifier)?.Value) ||
                !identity.HasClaim("permission", permission))
                return Results.Json(BaseResponse<bool>.Error(SharedResource.LookupForbidden), statusCode: 403);

            return await next(context);
        });
        return group;
    }

    private static IResult Respond<T>(BaseResponse<T> response) =>
        response.IsSuccess ? Results.Ok(response) : Results.NotFound(response);
}
