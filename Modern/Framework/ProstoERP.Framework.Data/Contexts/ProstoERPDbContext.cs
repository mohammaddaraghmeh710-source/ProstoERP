using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ProstoERP.Framework.Data.Core.Interfaces;
using ProstoERP.Framework.Data.Utilities;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Data.Contexts;

public sealed class ProstoERPDbContext(
    DbContextOptions<ProstoERPDbContext> options,
    IEnumerable<IModularStartup> modules) : DbContext(options)
{
    public string Locale => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "ar";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyModuleConfigurations(modules);
        modelBuilder.SetQueryFilterOnAllEntities<ISoftDelete>(entity => !entity.IsDeleted);
        modelBuilder.SetQueryFilterOnAllEntities<ILocalization>(detail => detail.Locale == Locale);
    }
}
