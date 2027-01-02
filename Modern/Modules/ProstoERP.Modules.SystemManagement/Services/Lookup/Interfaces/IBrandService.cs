using ProstoERP.Contracts.SystemManagement.Contracts.Lookup.Brands;
using ProstoERP.Framework.Common.Services.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Services.Lookup.Interfaces;

internal interface IBrandService : ILookupService<BrandResponse, BrandRequest>;
