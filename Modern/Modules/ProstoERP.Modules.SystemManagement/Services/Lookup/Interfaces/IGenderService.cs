using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Genders;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface IGenderService : ILookupService<GenderResponse, GenderRequest>;
