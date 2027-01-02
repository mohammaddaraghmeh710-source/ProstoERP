using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;
using ProstoERP.Modules.SystemManagement.Core.Entities.Shifts;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class ShiftService(ISystemManagementUnitOfWork unitOfWork,
    ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : LookupService<Shift, ShiftDetail, ShiftResponse, ShiftRequest>(
        unitOfWork, unitOfWork.ShiftRepository, reader.ShiftRepository, mapper,
        query => query.OrderBy(row => row.Id),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search)),
        (row, active) => row.IsActive = active), IShiftService;
