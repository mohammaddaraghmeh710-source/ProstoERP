using ProstoERP.Contracts.Common.Resources.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProstoERP.Contracts.Common.Mobile;
using ProstoERP.Contracts.Content.InformationPages;
using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Framework.Common.Mobile;
using ProstoERP.Modules.Content.Services.Interfaces;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Modules.Content.Endpoints;

internal static class InformationPagesEndpoints
{
    internal static void MapInformationPages(this WebApplication app)
    {
        app.MapGet("/api/Get_InfoPages", GetAsync)
            .WithName("GetEmployeeInformationPages")
            .WithTags("Content")
            .WithDescription("Employee bearer session required. Returns all authorized information pages.")
            .Produces<InformationPagesResponse>()
            .Produces(401).Produces(403).Produces(429).Produces(500)
            .AddEndpointFilter<EmployeeSessionFilter>()
            .ValidateMappedRequest(
                http => http.RequestServices.GetRequiredService<MagicMapper>()
                    .Map<InformationPagesRequest>(http.Features.Get<EmployeeSession>()!),
                EmployeeSessionFilter.Unauthorized);
    }

    private static async Task<IResult> GetAsync(HttpContext http, ILoggerFactory loggerFactory, CancellationToken token)
    {
        var session = http.Features.Get<EmployeeSession>();
        var request = http.Features.Get<InformationPagesRequest>();
        if (session is null || request is null)
            return EmployeeSessionFilter.Unauthorized(http);

        try
        {
            var service = http.RequestServices.GetRequiredService<IInformationPagesService>();
            var pages = await service.GetVisibleAsync(request, token);
            return MobileResponse.Json(new InformationPagesResponse(pages, session));
        }
        catch (SqlException ex) when (ex.Number == 51953)
        {
            return MobileResponse.Error(403, "BRAND_ACCESS_DENIED", SharedResource.BrandAccessDenied);
        }
        catch (SqlException ex) when (ex.Number == 51710)
        {
            return MobileResponse.Error(403, "DEVICE_APPROVAL_REQUIRED", SharedResource.DeviceApprovalRequired);
        }
        catch (SqlException ex) when (ex.Number == 51713)
        {
            return MobileResponse.Error(429, "DEVICE_REQUEST_LIMIT", SharedResource.DeviceRequestLimit);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            loggerFactory.CreateLogger("Content.InformationPages")
                .LogError("Unable to load employee information pages ({ErrorType})", ex.GetType().Name);
            return MobileResponse.Error(500, "SERVER_ERROR", SharedResource.ServerError);
        }
    }
}
