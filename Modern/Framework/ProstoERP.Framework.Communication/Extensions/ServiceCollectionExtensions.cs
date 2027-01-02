using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using ProstoERP.Framework.Communication.InMemory;
using ProstoERP.Framework.Communication.InMemory.Options;
using ProstoERP.Framework.Communication.Interfaces;
using ProstoERP.Framework.Communication.RabbitMQ;
using ProstoERP.Framework.Communication.RabbitMQ.Options;

namespace ProstoERP.Framework.Communication.Extensions;

public static class ServiceCollectionExtensions
{
    // public static IServiceCollection AddKafkaClient(this IServiceCollection services, IConfiguration config)
    // {
    //     services.Configure<KafkaOptions>(options => config.GetSection("Kafka").Bind(options));
    //     services.AddSingleton<IExternalESBClient, KafkaClient>();
    //     return services;
    // }

    public static IServiceCollection AddScopedEsbClient(this IServiceCollection services)
    {
        services.AddSingleton<IESBClient, ScopedEsbClient>();
        return services;
    }

    public static IServiceCollection AddInMemoryClient(this IServiceCollection services)
    {
        // Bound from the "InMemoryBus" section of appsettings.json (MaxConcurrency defaults to 50).
        services.AddOptions<InMemoryBusOptions>()
            .Configure<IConfiguration>((options, config) =>
                config.GetSection(InMemoryBusOptions.SectionName).Bind(options));

        // One shared queue: registered as a singleton for the client and as a hosted service for its workers.
        services.AddSingleton<InMemoryEventQueue>();
        services.AddHostedService(sp => sp.GetRequiredService<InMemoryEventQueue>());
        services.AddSingleton<IESBClient, InMemoryClient>();
        return services;
    }


    public static IServiceCollection AddRabbitMqClient(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<RabbitMqOption>(options => config.GetSection("RabbitMq").Bind(options));
        services.AddSingleton<IExternalEsbClient, RabbitMq>();
        return services;
    }


    public static IServiceCollection HandlerAutoRegister(this IServiceCollection services, params Assembly[] assemblies)
    {
        services.Scan(scan => scan
            .FromAssemblies(assemblies)
            .AddClasses(classes => classes.AssignableTo(typeof(IEventHandler<>)))
            .AsImplementedInterfaces()
            .WithTransientLifetime());
        return services;
    }
}
