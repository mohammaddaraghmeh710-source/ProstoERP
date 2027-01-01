using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Data.Contexts;

internal static class ModelBuilderExtensions
{
    internal static void ApplyModuleConfigurations(this ModelBuilder builder, IEnumerable<IModularStartup> modules)
    {
        foreach (var module in modules)
            builder.ApplyConfigurationsFromAssembly(module.GetType().Assembly);
    }
}
