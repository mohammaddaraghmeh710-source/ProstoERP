using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SystemGuideLevels;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface ISystemGuideLevelService : ILookupService<SystemGuideLevelResponse, SystemGuideLevelRequest>;
