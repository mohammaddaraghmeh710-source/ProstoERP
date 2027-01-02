using AutoMapper;
using ProstoERP.Contracts.Common.Contracts.Data;
using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.OperatorFilters;
using ProstoERP.Modules.SystemManagement.Core.Entities.OperatorFilters;
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup;

internal sealed class OperatorFilterLookupService(ISystemManagementReadOnlyUnitOfWork reader, IMapper mapper)
    : ReadOnlyLookupService<OperatorFilterLookup, OperatorFilter, OperatorFilterLookupDetail, OperatorFilterLookupResponse>(
        reader.OperatorFilterLookupRepository, mapper,
        query => query.OrderBy(row => row.Id),
        row => row.Details,
        search => row => row.Details.Any(detail => detail.Name.Contains(search))), IOperatorFilterLookupService;
