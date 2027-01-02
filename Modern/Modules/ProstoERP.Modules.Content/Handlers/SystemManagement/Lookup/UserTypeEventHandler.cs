using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.UserTypes;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Handlers.SystemManagement.Lookup;

internal sealed class UserTypeEventHandler(IContentUnitOfWork unitOfWork, IMapper mapper)
    : LookupHandler<UserType, int, UserTypeDetail, UserTypeEvent>(
        unitOfWork, unitOfWork.UserTypeRepository, mapper, row => row.Details);
