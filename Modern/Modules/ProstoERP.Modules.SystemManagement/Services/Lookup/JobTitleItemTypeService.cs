using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.JobTitleItemTypes;
using ProstoERP.Modules.SystemManagement.Core.Entities.JobTitleItemTypes;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class JobTitleItemTypeService(ISystemManagementUnitOfWork unitOfWork,
    ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : LookupService<JobTitleItemType, JobTitleItemTypeDetail, JobTitleItemTypeResponse, JobTitleItemTypeRequest>(
        unitOfWork, unitOfWork.JobTitleItemTypeRepository, reader.JobTitleItemTypeRepository, mapper,
        query => query.OrderBy(row => row.SortOrder),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search)),
        (row, active) => row.IsActive = active), IJobTitleItemTypeService;
