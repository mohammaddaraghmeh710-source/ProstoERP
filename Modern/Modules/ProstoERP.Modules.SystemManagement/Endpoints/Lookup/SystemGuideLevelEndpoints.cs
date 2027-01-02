using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

public sealed class SystemGuideLevelEndpoints : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        LookupEndpoints.MapRead<ISystemGuideLevelService, SystemGuideLevelResponse>(routes, "SystemGuideLevel");
        LookupEndpoints.MapWrite<ISystemGuideLevelService, SystemGuideLevelResponse, SystemGuideLevelRequest>(routes, "SystemGuideLevel");
    }
}
