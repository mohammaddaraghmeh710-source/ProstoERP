using ProstoERP.Framework.Data.Security;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.Data.Contexts;

namespace ProstoERP.Framework.Data.Extensions;

public static class DataExtensions
{
    public static void AddProstoData(this IServiceCollection services, IConfiguration configuration,
        Assembly[] moduleAssemblies)
    {
        // MagicMapper 14.0.2 ships its DI extension under this compatibility name.
        services.AddAutoMapper(moduleAssemblies);
        services.AddScoped<IObjectKeyResolver, ObjectKeyResolver>();
        services.AddDbContext<ProstoERPDbContext>(options =>
            options.UseSqlServer(RequiredConnection(configuration, nameof(ProstoERPDbContext))));
        services.AddDbContext<ProstoERPReadOnlyDbContext>(options =>
            options.UseSqlServer(RequiredConnection(configuration, nameof(ProstoERPReadOnlyDbContext)))
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
    }

    private static string RequiredConnection(IConfiguration configuration, string name)
    {
        var value = configuration.GetConnectionString(name);
        return !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Configure ConnectionStrings:{name} before using persistence.");
    }
}
