using AutoMapper;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.SortDirections;
using ProstoERP.Modules.SystemManagement.Core.Entities.SortDirections;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class SortDirectionLookupService(ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : ReadOnlyLookupService<SortDirectionLookup, SortDirection, SortDirectionLookupDetail, SortDirectionLookupResponse>(
        reader.SortDirectionLookupRepository, mapper,
        query => query.OrderBy(row => row.Id),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search))), ISortDirectionLookupService;
