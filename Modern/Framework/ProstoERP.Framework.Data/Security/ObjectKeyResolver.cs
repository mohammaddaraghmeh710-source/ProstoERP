using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Framework.Data.Contexts;

namespace ProstoERP.Framework.Data.Security;

/// <inheritdoc />
public sealed class ObjectKeyResolver(ProstoERPReadOnlyDbContext context) : IObjectKeyResolver
{
    public async Task<long?> ResolveIdAsync<TEntity>(Guid objectKey, CancellationToken cancellationToken = default)
        where TEntity : class, IBaseEntity<long>
    {
        if (objectKey == Guid.Empty)
            return null;

        return await context.Set<TEntity>()
            .Where(e => e.ObjectKey == objectKey)
            .Select(e => (long?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int?> ResolveIntIdAsync<TEntity>(Guid objectKey, CancellationToken cancellationToken = default)
        where TEntity : class, IBaseEntity<int>
    {
        if (objectKey == Guid.Empty)
            return null;

        return await context.Set<TEntity>()
            .Where(e => e.ObjectKey == objectKey)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
