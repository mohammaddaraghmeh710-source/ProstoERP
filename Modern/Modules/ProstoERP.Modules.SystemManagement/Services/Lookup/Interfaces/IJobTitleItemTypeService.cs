using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface IJobTitleItemTypeService : ILookupService<JobTitleItemTypeResponse, JobTitleItemTypeRequest>;
