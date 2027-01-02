using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Audiences;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface IAudienceService : IReadOnlyLookupService<AudienceResponse>;
