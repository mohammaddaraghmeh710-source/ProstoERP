using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.Docs.Interfaces;
using ProstoERP.Framework.Docs.Services;

namespace ProstoERP.Framework.Docs.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOpenXmlProvider(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<IDocxProvider, PanDocProvider>();
        return services;
    }
}
