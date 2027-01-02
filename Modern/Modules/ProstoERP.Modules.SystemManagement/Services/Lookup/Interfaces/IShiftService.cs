using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Shifts;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface IShiftService : ILookupService<ShiftResponse, ShiftRequest>;
