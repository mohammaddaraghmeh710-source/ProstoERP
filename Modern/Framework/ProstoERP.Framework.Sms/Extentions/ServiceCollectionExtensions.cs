using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.Sms.Interfaces;

namespace ProstoERP.Framework.Sms.Extentions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSmsProvider<T>(this IServiceCollection services)
        where T : class, ISmsProvider
    {
        services.AddTransient<ISmsProvider, T>();
        return services;
    }
}
