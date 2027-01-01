using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Data.Contexts;

public sealed class ProstoERPDbContext(
    DbContextOptions<ProstoERPDbContext> options,
    IEnumerable<IModularStartup> modules) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyModuleConfigurations(modules);
}
