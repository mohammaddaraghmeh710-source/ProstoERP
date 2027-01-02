using Microsoft.AspNetCore.Routing;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Endpoints.Lookup;

public sealed class JobTitleItemTypeEndpoints : IModularEndpoint
{
    public void ConfigureEndpoint(IEndpointRouteBuilder routes)
    {
        LookupEndpoints.MapRead<IJobTitleItemTypeService, JobTitleItemTypeResponse>(routes, "JobTitleItemType");
        LookupEndpoints.MapWrite<IJobTitleItemTypeService, JobTitleItemTypeResponse, JobTitleItemTypeRequest>(routes, "JobTitleItemType");
    }
}
