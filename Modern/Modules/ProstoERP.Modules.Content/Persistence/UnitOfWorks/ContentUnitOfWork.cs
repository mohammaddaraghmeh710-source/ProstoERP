using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Framework.Data.Persistence.Repositories;
using ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;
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
}
