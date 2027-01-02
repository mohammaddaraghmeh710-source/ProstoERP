using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Genders;
using ProstoERP.Modules.SystemManagement.Core.Entities.Genders;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class GenderService(ISystemManagementUnitOfWork unitOfWork,
    ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : LookupService<Gender, GenderDetail, GenderResponse, GenderRequest>(
        unitOfWork, unitOfWork.GenderRepository, reader.GenderRepository, mapper,
        query => query.OrderBy(row => row.SortOrder),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search)),
        (row, active) => row.IsActive = active), IGenderService;
