using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Framework.Data.Persistence.Repositories;
using ProstoERP.Framework.Data.Persistence.UnitOfWork;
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
using ProstoERP.Modules.SystemManagement.Persistence.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Persistence.UnitOfWorks;

internal sealed class SystemManagementUnitOfWork(ProstoERPDbContext db,
    IHttpContextAccessor http, TimeProvider clock,
    IEnumerable<ILookupPublisher> publishers, ILogger<SystemManagementUnitOfWork> logger)
    : UnitOfWork(db), ISystemManagementUnitOfWork
{
    private ProstoERPDbContext Context { get; } = db;

    public IBaseRepository<Brand> BrandRepository { get; } = new BaseRepository<Brand>(db);
    public IBaseRepository<UserType> UserTypeRepository { get; } = new BaseRepository<UserType>(db);
    public IBaseRepository<PublishMode> PublishModeRepository { get; } = new BaseRepository<PublishMode>(db);
    public IBaseRepository<Audience> AudienceRepository { get; } = new BaseRepository<Audience>(db);
    public IBaseRepository<UserStatus> UserStatusRepository { get; } =
        new BaseRepository<UserStatus>(db);
    public IBaseRepository<Gender> GenderRepository { get; } =
        new BaseRepository<Gender>(db);
    public IBaseRepository<Nationality> NationalityRepository { get; } =
        new BaseRepository<Nationality>(db);
    public IBaseRepository<JobTitleItemType> JobTitleItemTypeRepository { get; } =
        new BaseRepository<JobTitleItemType>(db);
    public IBaseRepository<Shift> ShiftRepository { get; } =
        new BaseRepository<Shift>(db);
    public IBaseRepository<SystemGuideLevel> SystemGuideLevelRepository { get; } =
        new BaseRepository<SystemGuideLevel>(db);

    protected override Task<int> PersistAsync(CancellationToken token)
    {
        var actor = http.HttpContext?.User.Identities
            .FirstOrDefault(identity => identity.IsAuthenticated && identity.AuthenticationType == "Portal")
            ?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        LookupChanges.Stamp(Context, actor, clock.GetUtcNow());
        return base.PersistAsync(token);
    }

    protected override async Task OnCommittedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await PublishAsync(token: cancellationToken);
        }
        catch (Exception error)
        {
            logger.LogError(error, "Committed lookup changes remain pending for delivery.");
        }
    }

    public async Task PublishAsync(bool replay = false, CancellationToken token = default)
    {
        EnsureStandaloneCommit();
        List<Exception> failures = [];
        foreach (var publisher in publishers)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                await publisher.PublishAsync(replay, token);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // A failed catalog must not prevent delivery of unrelated catalogs.
                failures.Add(error);
            }
        }

        if (failures.Count != 0) throw new AggregateException(failures);
    }

    private void EnsureStandaloneCommit()
    {
        if (Context.Database.CurrentTransaction != null || System.Transactions.Transaction.Current != null)
            throw new InvalidOperationException(nameof(SystemManagementUnitOfWork));
    }
}
