using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Audiences;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Modules.SystemManagement.Core.Entities.Audiences;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class AudienceService(ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : ReadOnlyLookupService<Audience, AudienceEnum, AudienceDetail, AudienceResponse>(
        reader.AudienceRepository, mapper,
        query => query.OrderBy(row => row.Id),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search))), IAudienceService;
