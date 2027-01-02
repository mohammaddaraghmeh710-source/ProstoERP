using Microsoft.EntityFrameworkCore;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Data.Contexts;

internal static class ModelBuilderExtensions
{
    internal static void ApplyModuleConfigurations(this ModelBuilder builder, IEnumerable<IModularStartup> modules)
    {
        foreach (var assembly in modules.Select(module => module.GetType().Assembly).Distinct())
        {
            builder.ApplyConfigurationsFromAssembly(assembly,
                type => !typeof(IModularEntityProvider).IsAssignableFrom(type));
            foreach (var type in assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract
                         && !type.ContainsGenericParameters && typeof(IModularEntityProvider).IsAssignableFrom(type)))
            {
                var provider = (IModularEntityProvider)Activator.CreateInstance(type, nonPublic: true)!;
                provider.Configure(builder);
            }
        }
    }
}
