using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.SystemManagement.Core.Entities.Audiences;
using ProstoERP.Modules.SystemManagement.Core.Entities.Brands;
using ProstoERP.Modules.SystemManagement.Core.Entities.Genders;
using ProstoERP.Modules.SystemManagement.Core.Entities.JobTitleItemTypes;
using ProstoERP.Modules.SystemManagement.Core.Entities.Nationalities;
using ProstoERP.Modules.SystemManagement.Core.Entities.OperatorFilters;
using ProstoERP.Modules.SystemManagement.Core.Entities.PublishModes;
using ProstoERP.Modules.SystemManagement.Core.Entities.Shifts;
using ProstoERP.Modules.SystemManagement.Core.Entities.SortDirections;
using ProstoERP.Modules.SystemManagement.Core.Entities.SystemGuideLevels;
using ProstoERP.Modules.SystemManagement.Core.Entities.UserStatuses;
using ProstoERP.Modules.SystemManagement.Core.Entities.UserTypes;

namespace ProstoERP.Modules.SystemManagement.Persistence.Interfaces;

internal interface ISystemManagementReadOnlyUnitOfWork : IReadOnlyUnitOfWork
{
    IReadOnlyRepository<Brand> BrandRepository { get; }
    IReadOnlyRepository<UserType> UserTypeRepository { get; }
    IReadOnlyRepository<PublishMode> PublishModeRepository { get; }
    IReadOnlyRepository<Audience> AudienceRepository { get; }
    IReadOnlyRepository<UserStatus> UserStatusRepository { get; }
    IReadOnlyRepository<Gender> GenderRepository { get; }
    IReadOnlyRepository<Nationality> NationalityRepository { get; }
    IReadOnlyRepository<JobTitleItemType> JobTitleItemTypeRepository { get; }
    IReadOnlyRepository<Shift> ShiftRepository { get; }
    IReadOnlyRepository<SystemGuideLevel> SystemGuideLevelRepository { get; }
    IReadOnlyRepository<SortDirectionLookup> SortDirectionLookupRepository { get; }
    IReadOnlyRepository<OperatorFilterLookup> OperatorFilterLookupRepository { get; }
}
