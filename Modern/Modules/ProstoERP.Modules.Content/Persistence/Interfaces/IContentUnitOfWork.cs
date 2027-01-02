using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;

namespace ProstoERP.Modules.Content.Persistence.Interfaces;

internal interface IContentUnitOfWork : IUnitOfWork
{
    IBaseRepository<InformationPage> InformationPageRepository { get; }
    IBaseRepository<InformationPageDetail> InformationPageDetailRepository { get; }
    IBaseRepository<InformationPageBrand> InformationPageBrandRepository { get; }
    IBaseRepository<InformationPageRole> InformationPageRoleRepository { get; }
}
