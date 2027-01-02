using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.PublishModes;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

public sealed class PublishModeEndpoints : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        LookupEndpoints.MapRead<IPublishModeService, PublishModeResponse>(routes, "PublishMode");
    }
}
