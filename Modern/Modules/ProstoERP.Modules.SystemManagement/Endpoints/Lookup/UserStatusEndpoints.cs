using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

public sealed class UserStatusEndpoints : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        LookupEndpoints.MapRead<IUserStatusService, UserStatusResponse>(routes, "UserStatus");
        LookupEndpoints.MapWrite<IUserStatusService, UserStatusResponse, UserStatusRequest>(routes, "UserStatus");
    }
}
