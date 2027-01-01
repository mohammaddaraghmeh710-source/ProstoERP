using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ProstoERP.Framework.Common.Extensions;

public static class ValidationExtensions
{
    // Each module registers the validator for its concrete Contracts request.
    public static RouteHandlerBuilder ValidateRequest<TRequest>(this RouteHandlerBuilder endpoint)
        where TRequest : class =>
        endpoint.AddEndpointFilter(async (context, next) =>
        {
            var request = context.Arguments.OfType<TRequest>().SingleOrDefault();
            if (request is null)
                return Results.BadRequest();

            var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
            var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
            if (!result.IsValid)
                return Results.ValidationProblem(result.ToDictionary());

            return await next(context);
        });
}
