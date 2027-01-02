using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Audiences;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Handlers.SystemManagement.Lookup;

internal sealed class AudienceEventHandler(IContentUnitOfWork unitOfWork, IMapper mapper)
    : LookupHandler<Audience, AudienceEnum, AudienceDetail, AudienceEvent>(
        unitOfWork, unitOfWork.AudienceRepository, mapper, row => row.Details);
