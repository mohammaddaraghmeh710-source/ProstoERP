using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using ProstoERP.Contracts.Common.Mobile;
using ProstoERP.Contracts.Common.Resources.Shared;
using ProstoERP.Framework.Common.Mobile;

namespace ProstoERP.Services.Api.Mobile;

internal sealed class EmployeeExceptionHandler(ILogger<EmployeeExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken token)
    {
        if (context.Features.Get<EmployeeSession>() is null || context.RequestAborted.IsCancellationRequested)
            return false;

        var result = exception switch
        {
            SqlException { Number: 51953 } =>
                MobileResponse.Error(403, "BRAND_ACCESS_DENIED", SharedResource.BrandAccessDenied),
            SqlException { Number: 51710 } =>
                MobileResponse.Error(403, "DEVICE_APPROVAL_REQUIRED", SharedResource.DeviceApprovalRequired),
            SqlException { Number: 51713 } =>
                MobileResponse.Error(429, "DEVICE_REQUEST_LIMIT", SharedResource.DeviceRequestLimit),
            _ => ServerError(exception)
        };

        // Exception middleware clears the response headers set by the session filter.
        context.Response.Headers.ContentLanguage = System.Globalization.CultureInfo.CurrentUICulture.Name;
        await result.ExecuteAsync(context);
        return true;
    }

    private IResult ServerError(Exception exception)
    {
        logger.LogError("Employee API request failed ({ErrorType})", exception.GetType().Name);
        return MobileResponse.Error(500, "SERVER_ERROR", SharedResource.ServerError);
    }
}
