using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Communication.Interfaces;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Persistence;

internal sealed class LookupPublisher<TEntity, TKey, TDetail, TEvent>(
    ProstoERPDbContext context, IESBClient esbClient, IMapper mapper) : ILookupPublisher
    where TEntity : class, IPublishedLookup, IBaseEntity<TKey>, ISoftDelete
    where TKey : struct
    where TDetail : class, IDetails, ISoftDelete
    where TEvent : LookupEvent<TKey>
{
    public async Task PublishAsync(bool replay, CancellationToken token)
    {
        var rows = context.Set<TEntity>().IgnoreQueryFilters([nameof(ISoftDelete), nameof(ILocalization), "ActiveParent"]);
        var pending = replay ? rows :
            rows.Where(row => EF.Property<long>(row, LookupChanges.PublishedRevision) < row.Revision);
        Guid? cursor = null;
        while (true)
        {
            var page = cursor is Guid last ? pending.Where(row => row.ObjectKey.CompareTo(last) > 0) : pending;
            var batch = await page.AsNoTracking().OrderBy(row => row.ObjectKey).Take(100)
                .Include(row => EF.Property<ICollection<TDetail>>(row, "Details")).ToListAsync(token);
            if (batch.Count == 0)
                return;

            foreach (var row in batch)
            {
                token.ThrowIfCancellationRequested();
                await esbClient.ProduceAsync(mapper.Map<TEvent>(row));
                // Never acknowledge a newer change committed while this snapshot was in flight.
                await rows.Where(item => item.ObjectKey == row.ObjectKey && item.Revision == row.Revision &&
                        EF.Property<long>(item, LookupChanges.PublishedRevision) < row.Revision)
                    .ExecuteUpdateAsync(set => set.SetProperty(
                        item => EF.Property<long>(item, LookupChanges.PublishedRevision), row.Revision), token);
                cursor = row.ObjectKey;
            }
        }
    }
}
