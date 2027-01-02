using AutoMapper;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Framework.Data.Persistence.Repositories;
using ProstoERP.Framework.Data.Persistence.UnitOfWork;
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
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Persistence.UnitOfWorks;

internal sealed class SystemManagementReadOnlyUnitOfWork(ProstoERPReadOnlyDbContext context, IMapper mapper)
    : ReadOnlyUnitOfWork(context), ISystemManagementReadOnlyUnitOfWork
{
    public IReadOnlyRepository<Brand> BrandRepository { get; } =
        new ReadOnlyBaseRepository<Brand>(context, mapper);
    public IReadOnlyRepository<UserType> UserTypeRepository { get; } =
        new ReadOnlyBaseRepository<UserType>(context, mapper);
    public IReadOnlyRepository<PublishMode> PublishModeRepository { get; } =
        new ReadOnlyBaseRepository<PublishMode>(context, mapper);
    public IReadOnlyRepository<Audience> AudienceRepository { get; } =
        new ReadOnlyBaseRepository<Audience>(context, mapper);
    public IReadOnlyRepository<UserStatus> UserStatusRepository { get; } =
        new ReadOnlyBaseRepository<UserStatus>(context, mapper);
    public IReadOnlyRepository<Gender> GenderRepository { get; } =
        new ReadOnlyBaseRepository<Gender>(context, mapper);
    public IReadOnlyRepository<Nationality> NationalityRepository { get; } =
        new ReadOnlyBaseRepository<Nationality>(context, mapper);
    public IReadOnlyRepository<JobTitleItemType> JobTitleItemTypeRepository { get; } =
        new ReadOnlyBaseRepository<JobTitleItemType>(context, mapper);
    public IReadOnlyRepository<Shift> ShiftRepository { get; } =
        new ReadOnlyBaseRepository<Shift>(context, mapper);
    public IReadOnlyRepository<SystemGuideLevel> SystemGuideLevelRepository { get; } =
        new ReadOnlyBaseRepository<SystemGuideLevel>(context, mapper);
    public IReadOnlyRepository<SortDirectionLookup> SortDirectionLookupRepository { get; } =
        new ReadOnlyBaseRepository<SortDirectionLookup>(context, mapper);
    public IReadOnlyRepository<OperatorFilterLookup> OperatorFilterLookupRepository { get; } =
        new ReadOnlyBaseRepository<OperatorFilterLookup>(context, mapper);
}
