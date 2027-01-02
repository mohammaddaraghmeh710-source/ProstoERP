using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;
using ProstoERP.Modules.SystemManagement.Core.Entities.SystemGuideLevels;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class SystemGuideLevelService(ISystemManagementUnitOfWork unitOfWork,
    ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : LookupService<SystemGuideLevel, SystemGuideLevelDetail, SystemGuideLevelResponse, SystemGuideLevelRequest>(
        unitOfWork, unitOfWork.SystemGuideLevelRepository, reader.SystemGuideLevelRepository, mapper,
        query => query.OrderBy(row => row.SortOrder),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search)),
        (row, active) => row.IsActive = active), ISystemGuideLevelService;
