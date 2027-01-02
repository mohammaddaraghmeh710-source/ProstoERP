using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.StringUtils.Interfaces;
using ProstoERP.Framework.StringUtils.StringTokenization;

namespace ProstoERP.Framework.StringUtils.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStringTokenization(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<IStringTokenization, StringTokenizationProvider>();
        return services;
    }
}
