using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.UserStatuses;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface IUserStatusService : ILookupService<UserStatusResponse, UserStatusRequest>;
