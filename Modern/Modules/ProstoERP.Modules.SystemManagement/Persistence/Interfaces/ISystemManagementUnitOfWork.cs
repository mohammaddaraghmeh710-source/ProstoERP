using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Core.Entities.Audiences;
using ProstoERP.Modules.SystemManagement.Core.Entities.Brands;
using ProstoERP.Modules.SystemManagement.Core.Entities.Genders;
using ProstoERP.Modules.SystemManagement.Core.Entities.JobTitleItemTypes;
using ProstoERP.Modules.SystemManagement.Core.Entities.Nationalities;
using ProstoERP.Modules.SystemManagement.Core.Entities.PublishModes;
using ProstoERP.Modules.SystemManagement.Core.Entities.Shifts;
using ProstoERP.Modules.SystemManagement.Core.Entities.SystemGuideLevels;
using ProstoERP.Modules.SystemManagement.Core.Entities.UserStatuses;
using ProstoERP.Modules.SystemManagement.Core.Entities.UserTypes;

namespace ProstoERP.Modules.SystemManagement.Persistence.Interfaces;

internal interface ISystemManagementUnitOfWork : IUnitOfWork
{
    IBaseRepository<Brand> BrandRepository { get; }
    IBaseRepository<UserType> UserTypeRepository { get; }
    IBaseRepository<PublishMode> PublishModeRepository { get; }
    IBaseRepository<Audience> AudienceRepository { get; }
    IBaseRepository<UserStatus> UserStatusRepository { get; }
    IBaseRepository<Gender> GenderRepository { get; }
    IBaseRepository<Nationality> NationalityRepository { get; }
    IBaseRepository<JobTitleItemType> JobTitleItemTypeRepository { get; }
    IBaseRepository<Shift> ShiftRepository { get; }
    IBaseRepository<SystemGuideLevel> SystemGuideLevelRepository { get; }
    Task PublishAsync(bool replay = false, CancellationToken token = default);
}
