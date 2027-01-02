using AutoMapper;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Brands;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Handlers.SystemManagement.Lookup;

internal sealed class BrandEventHandler(IContentUnitOfWork unitOfWork, IMapper mapper)
    : LookupHandler<Brand, int, BrandDetail, BrandEvent>(
        unitOfWork, unitOfWork.BrandRepository, mapper, row => row.Details);
