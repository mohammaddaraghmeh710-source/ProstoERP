using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;
using ProstoERP.Modules.SystemManagement.Core.Entities.UserStatuses;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class UserStatusService(ISystemManagementUnitOfWork unitOfWork,
    ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : LookupService<UserStatus, UserStatusDetail, UserStatusResponse, UserStatusRequest>(
        unitOfWork, unitOfWork.UserStatusRepository, reader.UserStatusRepository, mapper,
        query => query.OrderBy(row => row.SortOrder),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search)),
        (row, active) => row.IsActive = active), IUserStatusService;
