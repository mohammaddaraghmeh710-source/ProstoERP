using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyModel;
using Microsoft.Extensions.Logging;
using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Common.Extensions;

public static class ModuleExtensions
{
    public static Assembly[] AddAllModules(this WebApplicationBuilder builder)
    {
        var context = DependencyContext.Default
            ?? throw new InvalidOperationException("The API dependency manifest is unavailable.");

        // Only discover referenced module projects. Never scan arbitrary DLLs in the host folder.
        var modules = context.RuntimeLibraries
            .Where(library => library.Type == "project" &&
                library.Name.StartsWith("ProstoERP.Modules.", StringComparison.Ordinal))
            .OrderBy(library => library.Name, StringComparer.Ordinal)
            .Select(library => Assembly.Load(new AssemblyName(library.Name)))
            .ToArray();

        foreach (var assembly in modules)
        {
            var startup = assembly.GetType(assembly.GetName().Name + ".Startup", throwOnError: true)!;
            if (Activator.CreateInstance(startup) is not IModularStartup instance)
                throw new InvalidOperationException($"{startup.FullName} must implement IModularStartup.");

            instance.ConfigureServices(builder.Services, builder.Configuration);
            foreach (var endpoint in assembly.GetTypes()
                         .Where(type => type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters
                             && typeof(IModularEndpoint).IsAssignableFrom(type))
                         .OrderBy(type => type.FullName, StringComparer.Ordinal))
            {
                builder.Services.AddSingleton(typeof(IModularEndpoint), endpoint);
            }

            builder.Services.AddSingleton(instance);
        }

        return modules;
    }

    public static void UseAllModules(this WebApplication app)
    {
        var modules = app.Services.GetServices<IModularStartup>().ToArray();
        if (modules.Length == 0)
            throw new InvalidOperationException("No ProstoERP modules were registered.");

        foreach (var module in modules)
        {
            module.Configure(app);
            app.Logger.LogInformation("Registered {Module}", module.GetType().Namespace);
        }

        foreach (var endpoint in app.Services.GetServices<IModularEndpoint>())
            endpoint.ConfigureEndpoint(app);
    }
}
