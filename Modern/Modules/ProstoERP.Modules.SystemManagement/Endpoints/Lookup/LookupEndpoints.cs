using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup;
using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Framework.Common.Services.Interfaces;
using ProstoERP.Modules.SystemManagement.Extensions;
using ProstoERP.Modules.SystemManagement.Filters;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

internal static class LookupEndpoints
{
    public static void MapRead<TService, TResult>(IEndpointRouteBuilder routes, string catalog)
        where TService : class, IReadOnlyLookupService<TResult>
    {
        var group = routes.MapGroup($"/SystemManagementApi/{catalog}").WithTags(catalog)
            .AddEndpointFilter(new LookupPermissionFilter(catalog, "Read"));
        group.MapPost("/query", async (HttpContext http, LookupGridRequest request, CancellationToken token) =>
            (await http.RequestServices.GetRequiredService<TService>().GetPagedResultAsync(request, token)).ToLookupResult())
            .ValidateRequest<LookupGridRequest>();
        group.MapGet("/{objectKey:guid}", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            (await http.RequestServices.GetRequiredService<TService>().GetByIdAsync(objectKey, token)).ToLookupResult());
    }

    public static void MapWrite<TService, TResult, TRequest>(IEndpointRouteBuilder routes, string catalog)
        where TService : class, ILookupService<TResult, TRequest> where TRequest : class
    {
        var group = routes.MapGroup($"/SystemManagementApi/{catalog}").WithTags(catalog)
            .AddEndpointFilter(new LookupPermissionFilter(catalog, "Write"));
        group.MapPost("/", async (HttpContext http, TRequest request, CancellationToken token) =>
            (await http.RequestServices.GetRequiredService<TService>().CreateAsync(request, token)).ToLookupResult())
            .ValidateRequest<TRequest>();
        group.MapPut("/{objectKey:guid}", async (HttpContext http, Guid objectKey, TRequest request, CancellationToken token) =>
            (await http.RequestServices.GetRequiredService<TService>().UpdateAsync(objectKey, request, token)).ToLookupResult())
            .ValidateRequest<TRequest>();
        group.MapDelete("/{objectKey:guid}", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            (await http.RequestServices.GetRequiredService<TService>().DeleteAsync(objectKey, token)).ToLookupResult());
        group.MapPut("/{objectKey:guid}/activate", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            (await http.RequestServices.GetRequiredService<TService>().SetActive(objectKey, token)).ToLookupResult());
        group.MapPut("/{objectKey:guid}/deactivate", async (HttpContext http, Guid objectKey, CancellationToken token) =>
            (await http.RequestServices.GetRequiredService<TService>().SetInactive(objectKey, token)).ToLookupResult());
    }
}
