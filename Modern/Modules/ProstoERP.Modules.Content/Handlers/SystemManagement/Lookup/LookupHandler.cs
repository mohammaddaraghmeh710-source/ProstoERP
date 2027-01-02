using System.Linq.Expressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Contracts.SystemManagement.Events.Lookup;
using ProstoERP.Framework.Communication.Interfaces;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Framework.Data.Persistence.Interfaces;
using ProstoERP.Modules.Content.Persistence;
using ProstoERP.Modules.Content.Persistence.Interfaces;

namespace ProstoERP.Modules.Content.Handlers.SystemManagement.Lookup;

internal abstract class LookupHandler<TEntity, TKey, TDetail, TEvent>(
    IContentUnitOfWork unitOfWork, IBaseRepository<TEntity> repository, IMapper mapper,
    Expression<Func<TEntity, ICollection<TDetail>>> details) : IEventHandler<TEvent>
    where TEntity : class, IBaseEntity<TKey>, ISoftDelete, ILookupProjection
    where TKey : struct
    where TDetail : class, IDetails, ISoftDelete
    where TEvent : LookupEvent<TKey>
{
    public async Task HandleAsync(TEvent snapshot)
    {
        // Include tombstones and both languages so replay cannot revive an older version.
        var row = await repository.GetSingleOrDefaultAsync(item => item.Id.Equals(snapshot.Id),
            query => query.IgnoreQueryFilters([nameof(ISoftDelete), nameof(ILocalization), "ActiveParent"])
                .Include(details));
        if (row is null)
            repository.Add(mapper.Map<TEntity>(snapshot));
        else
        {
            if (row.ObjectKey != snapshot.ObjectKey)
                throw new InvalidOperationException(typeof(TEntity).FullName);
            if (row.Revision >= snapshot.Revision)
                return;

            mapper.Map(snapshot, row);
            repository.Update(row);
        }

        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }
}
