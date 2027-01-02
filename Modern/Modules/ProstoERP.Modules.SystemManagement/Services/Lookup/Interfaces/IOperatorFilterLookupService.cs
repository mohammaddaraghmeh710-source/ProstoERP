using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.OperatorFilters;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface IOperatorFilterLookupService : IReadOnlyLookupService<OperatorFilterLookupResponse>;
