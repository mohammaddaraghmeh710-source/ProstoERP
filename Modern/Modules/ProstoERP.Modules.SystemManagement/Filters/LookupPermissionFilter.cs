using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ProstoERP.Contracts.Common.Contracts.Base;
using ProstoERP.Contracts.Common.Resources.Shared;

namespace ProstoERP.Modules.SystemManagement.Filters;

internal sealed class LookupPermissionFilter(string catalog, string operation) : IEndpointFilter
{
    private readonly string _permission = $"SystemManagement.{catalog}.{operation}";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        // Global catalogs require a trusted portal principal with the catalog grant.
        var identity = context.HttpContext.User.Identities.FirstOrDefault(item =>
            item.IsAuthenticated && item.AuthenticationType == "Portal");
        if (identity is null)
            return Results.Json(BaseResponse<bool>.Error(SharedResource.AuthenticationFailed), statusCode: 401);

        if (string.IsNullOrWhiteSpace(identity.FindFirst(ClaimTypes.NameIdentifier)?.Value) ||
            !identity.HasClaim("permission", _permission))
            return Results.Json(BaseResponse<bool>.Error(SharedResource.LookupForbidden), statusCode: 403);

        return await next(context);
    }
}
