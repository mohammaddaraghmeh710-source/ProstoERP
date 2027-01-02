using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

public sealed class NationalityEndpoints : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        LookupEndpoints.MapRead<INationalityService, NationalityResponse>(routes, "Nationality");
        LookupEndpoints.MapWrite<INationalityService, NationalityResponse, NationalityRequest>(routes, "Nationality");
    }
}
