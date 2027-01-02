using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Framework.Data.Utilities;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Data.Contexts;

public sealed class ProstoERPReadOnlyDbContext(
    DbContextOptions<ProstoERPReadOnlyDbContext> options,
    IEnumerable<IModularStartup> modules) : DbContext(options)
{
    public string Locale => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "ar";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyModuleConfigurations(modules);
        modelBuilder.SetQueryFilterOnAllEntities<ISoftDelete>(entity => !entity.IsDeleted);
        modelBuilder.SetQueryFilterOnAllEntities<ILocalization>(detail => detail.Locale == Locale);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("The read-only context cannot save changes.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The read-only context cannot save changes.");
}
