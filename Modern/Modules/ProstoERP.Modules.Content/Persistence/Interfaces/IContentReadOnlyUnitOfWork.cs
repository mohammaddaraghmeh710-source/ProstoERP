using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Audiences;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Brands;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.PublishModes;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.UserTypes;

namespace ProstoERP.Modules.Content.Persistence.Interfaces;

internal interface IContentReadOnlyUnitOfWork : IReadOnlyUnitOfWork
{
    IReadOnlyRepository<InformationPage> InformationPageRepository { get; }
    IReadOnlyRepository<InformationPageDetail> InformationPageDetailRepository { get; }
    IReadOnlyRepository<InformationPageBrand> InformationPageBrandRepository { get; }
    IReadOnlyRepository<InformationPageRole> InformationPageRoleRepository { get; }
    IInformationPagesRepository LegacyInformationPages { get; }
    IReadOnlyRepository<Brand> BrandRepository { get; }
    IReadOnlyRepository<UserType> UserTypeRepository { get; }
    IReadOnlyRepository<PublishMode> PublishModeRepository { get; }
    IReadOnlyRepository<Audience> AudienceRepository { get; }
}
