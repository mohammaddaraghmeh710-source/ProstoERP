using ProstoERP.Contracts.Common.Resources.Shared;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ProstoERP.Framework.Common.Extensions;

public static class ValidationExtensions
{
    // Compatibility routes can build a request from authenticated server state instead of client input.
    public static RouteHandlerBuilder ValidateMappedRequest<TRequest>(this RouteHandlerBuilder endpoint,
        Func<HttpContext, TRequest> map, Func<HttpContext, IResult> invalid)
        where TRequest : class =>
        endpoint.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var request = map(http);
            var validator = http.RequestServices.GetRequiredService<IValidator<TRequest>>();
            if (!(await validator.ValidateAsync(request, http.RequestAborted)).IsValid)
                return invalid(http);

            http.Features.Set(request);
            return await next(context);
        });

    // Each module registers the validator for its concrete Contracts request.
    public static RouteHandlerBuilder ValidateRequest<TRequest>(this RouteHandlerBuilder endpoint)
        where TRequest : class =>
        endpoint.AddEndpointFilter(async (context, next) =>
        {
            var request = context.Arguments.OfType<TRequest>().SingleOrDefault();
            if (request is null)
                return Results.BadRequest(SharedResource.InvalidRequest);

            var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
            var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
            if (!result.IsValid)
                return Results.ValidationProblem(result.ToDictionary(), title: SharedResource.InvalidRequest);

            return await next(context);
        });
}
