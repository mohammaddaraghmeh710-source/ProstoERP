using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.Content.Core.Entities.InformationPageEntity;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Audiences;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.Brands;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.PublishModes;
using ProstoERP.Modules.Content.Core.Entities.SystemManagement.Lookup.UserTypes;

namespace ProstoERP.Modules.Content.Persistence.Interfaces;

internal interface IContentUnitOfWork : IUnitOfWork
{
    IBaseRepository<InformationPage> InformationPageRepository { get; }
    IBaseRepository<InformationPageDetail> InformationPageDetailRepository { get; }
    IBaseRepository<InformationPageBrand> InformationPageBrandRepository { get; }
    IBaseRepository<InformationPageRole> InformationPageRoleRepository { get; }
    IBaseRepository<Brand> BrandRepository { get; }
    IBaseRepository<UserType> UserTypeRepository { get; }
    IBaseRepository<PublishMode> PublishModeRepository { get; }
    IBaseRepository<Audience> AudienceRepository { get; }
}
