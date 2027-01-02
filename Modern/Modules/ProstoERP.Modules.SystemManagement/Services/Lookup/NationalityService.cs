using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;
using ProstoERP.Modules.SystemManagement.Core.Entities.Nationalities;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class NationalityService(ISystemManagementUnitOfWork unitOfWork,
    ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : LookupService<Nationality, NationalityDetail, NationalityResponse, NationalityRequest>(
        unitOfWork, unitOfWork.NationalityRepository, reader.NationalityRepository, mapper,
        query => query.OrderBy(row => row.SortOrder),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search)),
        (row, active) => row.IsActive = active), INationalityService;
