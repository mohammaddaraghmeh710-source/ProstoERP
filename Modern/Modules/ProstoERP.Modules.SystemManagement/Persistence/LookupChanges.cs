using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Data.Contexts;
using ProstoERP.Framework.Data.Core.Interfaces;

namespace ProstoERP.Modules.SystemManagement.Persistence;

internal static class LookupChanges
{
    internal const string PublishedRevision = nameof(PublishedRevision);

    internal static void Configure<TEntity>(EntityTypeBuilder<TEntity> entity)
        where TEntity : class, IPublishedLookup
    {
        entity.Property(row => row.Revision).IsConcurrencyToken();
        entity.Property<long>(PublishedRevision).HasDefaultValue(0L);
    }

    internal static void Stamp(ProstoERPDbContext context, string? actor, DateTimeOffset now)
    {
        // A translated name can change without changing a single scalar on its parent.
        var changedParents = context.ChangeTracker.Entries<IDetails>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .SelectMany(entry => entry.References)
            .Select(reference => reference.CurrentValue)
            .OfType<IBaseEntity>()
            .ToHashSet(ReferenceEqualityComparer.Instance);

        foreach (var entry in context.ChangeTracker.Entries<IBaseEntity>().ToArray())
        {
            if (entry.State == EntityState.Deleted && entry.Entity is ISoftDelete retired)
            {
                entry.State = EntityState.Unchanged;
                retired.IsDeleted = true;
            }
            else if (entry.State is not (EntityState.Added or EntityState.Modified) &&
                     !changedParents.Contains(entry.Entity))
                continue;

            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedOn = now;
                entry.Entity.CreatedBy = actor;
            }
            else
            {
                entry.Entity.UpdatedOn = now;
                entry.Entity.UpdatedBy = actor;
            }

            if (entry.Entity is not IPublishedLookup lookup) continue;
            lookup.Revision = checked(lookup.Revision + 1);
            lookup.EventId = Guid.NewGuid();
        }
    }
}
