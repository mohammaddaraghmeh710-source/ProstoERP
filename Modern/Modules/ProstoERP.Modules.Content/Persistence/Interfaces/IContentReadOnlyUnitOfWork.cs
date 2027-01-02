using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;

namespace ProstoERP.Modules.Content.Persistence.Interfaces;

internal interface IContentReadOnlyUnitOfWork : IReadOnlyUnitOfWork
{
    IReadOnlyRepository<InformationPage> InformationPageRepository { get; }
    IReadOnlyRepository<InformationPageDetail> InformationPageDetailRepository { get; }
    IReadOnlyRepository<InformationPageBrand> InformationPageBrandRepository { get; }
    IReadOnlyRepository<InformationPageRole> InformationPageRoleRepository { get; }
    IInformationPagesRepository LegacyInformationPages { get; }
}
