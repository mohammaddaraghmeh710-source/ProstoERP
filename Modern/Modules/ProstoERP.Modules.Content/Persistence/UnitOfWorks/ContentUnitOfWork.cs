using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Framework.Data.Persistence.Repositories;
using ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Audiences;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Brands;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.PublishModes;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.UserTypes;
using ProstoERP.Modules.Content.Persistence.Interfaces;
using WriteUnitOfWork = ProstoERP.Framework.Data.Persistence.UnitOfWork.UnitOfWork;

namespace ProstoERP.Modules.Content.Persistence.UnitOfWorks;

internal sealed class ContentUnitOfWork(ProstoERPDbContext context) : WriteUnitOfWork(context), IContentUnitOfWork
{
    public IBaseRepository<InformationPage> InformationPageRepository { get; } =
        new BaseRepository<InformationPage>(context);
    public IBaseRepository<InformationPageDetail> InformationPageDetailRepository { get; } =
        new BaseRepository<InformationPageDetail>(context);
    public IBaseRepository<InformationPageBrand> InformationPageBrandRepository { get; } =
        new BaseRepository<InformationPageBrand>(context);
    public IBaseRepository<InformationPageRole> InformationPageRoleRepository { get; } =
        new BaseRepository<InformationPageRole>(context);
    public IBaseRepository<Brand> BrandRepository { get; } =
        new BaseRepository<Brand>(context);
    public IBaseRepository<UserType> UserTypeRepository { get; } =
        new BaseRepository<UserType>(context);
    public IBaseRepository<PublishMode> PublishModeRepository { get; } =
        new BaseRepository<PublishMode>(context);
    public IBaseRepository<Audience> AudienceRepository { get; } =
        new BaseRepository<Audience>(context);
}
