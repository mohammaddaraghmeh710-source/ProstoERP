using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.PublishModes;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Handlers.SystemManagement.Lookup;

internal sealed class PublishModeEventHandler(IContentUnitOfWork unitOfWork, IMapper mapper)
    : LookupHandler<PublishMode, PublishModeEnum, PublishModeDetail, PublishModeEvent>(
        unitOfWork, unitOfWork.PublishModeRepository, mapper, row => row.Details);
