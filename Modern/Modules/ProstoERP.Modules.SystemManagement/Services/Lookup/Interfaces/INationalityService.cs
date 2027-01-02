using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Nationalities;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface INationalityService : ILookupService<NationalityResponse, NationalityRequest>;
