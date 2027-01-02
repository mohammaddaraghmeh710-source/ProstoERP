using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Framework.Common.Mobile;
using ProstoERP.Modules.Content.Services.InformationPage;

namespace ProstoERP.Modules.Content.Endpoints;

public sealed class InformationPageEndpoint : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api").WithTags("Content");
        group.MapEmployeeGet<LegacyInformationPageAdapter, InformationPagesRequest,
                IReadOnlyList<InformationPageResponse>, InformationPagesResponse>(
                "/Get_InfoPages", (service, request, token) => service.GetVisibleAsync(request, token))
            .WithName("GetEmployeeInformationPages")
            .WithDescription("Employee bearer session required. Returns all authorized information pages.");
    }
}
