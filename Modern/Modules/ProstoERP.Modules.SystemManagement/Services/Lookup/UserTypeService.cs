using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserTypes;
using ProstoERP.Modules.SystemManagement.Core.Entities.UserTypes;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class UserTypeService(ISystemManagementUnitOfWork unitOfWork,
    ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : LookupService<UserType, UserTypeDetail, UserTypeResponse, UserTypeRequest>(
        unitOfWork, unitOfWork.UserTypeRepository, reader.UserTypeRepository, mapper,
        query => query.OrderBy(row => row.SortOrder),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search)),
        (row, active) => row.IsActive = active), IUserTypeService;
