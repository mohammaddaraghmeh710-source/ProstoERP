using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

public sealed class UserTypeEndpoints : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        LookupEndpoints.MapRead<IUserTypeService, UserTypeResponse>(routes, "UserType");
        LookupEndpoints.MapWrite<IUserTypeService, UserTypeResponse, UserTypeRequest>(routes, "UserType");
    }
}
