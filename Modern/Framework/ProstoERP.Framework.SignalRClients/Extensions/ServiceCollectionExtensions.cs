using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Framework.SignalRClients.Factories;
using ProstoERP.Framework.SignalRClients.Interfaces;

namespace ProstoERP.Framework.SignalRClients.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSignalRClientFactory(this IServiceCollection services)
    {
        services.AddSingleton<ISignalRClientFactory, SignalRClientFactory>();
        return services;
    }
}
