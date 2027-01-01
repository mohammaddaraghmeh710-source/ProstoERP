using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Data.Contexts;

public sealed class ProstoERPReadOnlyDbContext(
    DbContextOptions<ProstoERPReadOnlyDbContext> options,
    IEnumerable<IModularStartup> modules) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyModuleConfigurations(modules);

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("The read-only context cannot save changes.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The read-only context cannot save changes.");
}
