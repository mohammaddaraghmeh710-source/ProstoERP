using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.PublishModes;
using ProstoERP.Contracts.SystemManagement.Enums;
using ProstoERP.Modules.SystemManagement.Core.Entities.PublishModes;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class PublishModeService(ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : ReadOnlyLookupService<PublishMode, PublishModeEnum, PublishModeDetail, PublishModeResponse>(
        reader.PublishModeRepository, mapper,
        query => query.OrderBy(row => row.Id),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search))), IPublishModeService;
