using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.OperatorFilters;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

public sealed class OperatorFilterLookupEndpoints : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        LookupEndpoints.MapRead<IOperatorFilterLookupService, OperatorFilterLookupResponse>(routes, "OperatorFilterLookup");
    }
}
