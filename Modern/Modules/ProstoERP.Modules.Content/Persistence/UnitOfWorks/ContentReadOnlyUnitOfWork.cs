using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Framework.Data.Persistence.Repositories;
using ProstoERP.Framework.Data.Persistence.UnitOfWork;
using ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Audiences;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Brands;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.PublishModes;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.UserTypes;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using MagicMapper = AutoMapper.IMapper;

namespace ProstoERP.Modules.Content.Persistence.UnitOfWorks;

internal sealed class ContentReadOnlyUnitOfWork(ProstoERPReadOnlyDbContext context,
    MagicMapper mapper, IInformationPagesRepository legacyInformationPages)
    : ReadOnlyUnitOfWork(context), IContentReadOnlyUnitOfWork
{
    public IReadOnlyRepository<InformationPage> InformationPageRepository { get; } =
        new ReadOnlyBaseRepository<InformationPage>(context, mapper);
    public IReadOnlyRepository<InformationPageDetail> InformationPageDetailRepository { get; } =
        new ReadOnlyBaseRepository<InformationPageDetail>(context, mapper);
    public IReadOnlyRepository<InformationPageBrand> InformationPageBrandRepository { get; } =
        new ReadOnlyBaseRepository<InformationPageBrand>(context, mapper);
    public IReadOnlyRepository<InformationPageRole> InformationPageRoleRepository { get; } =
        new ReadOnlyBaseRepository<InformationPageRole>(context, mapper);
    public IInformationPagesRepository LegacyInformationPages { get; } = legacyInformationPages;
    public IReadOnlyRepository<Brand> BrandRepository { get; } =
        new ReadOnlyBaseRepository<Brand>(context, mapper);
    public IReadOnlyRepository<UserType> UserTypeRepository { get; } =
        new ReadOnlyBaseRepository<UserType>(context, mapper);
    public IReadOnlyRepository<PublishMode> PublishModeRepository { get; } =
        new ReadOnlyBaseRepository<PublishMode>(context, mapper);
    public IReadOnlyRepository<Audience> AudienceRepository { get; } =
        new ReadOnlyBaseRepository<Audience>(context, mapper);
}
