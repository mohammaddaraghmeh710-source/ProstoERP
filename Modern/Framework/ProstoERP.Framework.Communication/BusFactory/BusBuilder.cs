using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Communication.Interfaces;

namespace ProstoERP.Framework.Communication.BusFactory;

/// <summary>
/// Collects the event subscriptions and applies them once, against the application's own service provider.
/// <para>
/// Subscriptions are deferred on purpose. Resolving handlers from the <see cref="WebApplicationBuilder" />'s
/// service collection means calling <c>BuildServiceProvider()</c>, which produces a throwaway root provider:
/// every handler taken from it would carry that provider's <see cref="IServiceScopeFactory" /> and singletons
/// for the rest of the process. Anything a handler then resolved — the bus included — would come from a
/// container the host never starts, so events published from inside a handler were queued onto an
/// <see cref="InMemory.InMemoryEventQueue" /> whose worker threads never ran, and were lost silently.
/// </para>
/// <para>
/// What is subscribed is a proxy, not the handler itself. A subscription lives for the life of the process, so
/// holding a handler instance would pin whatever it was constructed with — a scoped unit of work or DbContext
/// would be captured once at startup and then shared by every event on every bus thread. The proxy instead
/// builds the handler inside a fresh scope per event, which is both the correct lifetime and the reason the
/// root provider is never asked for a scoped service.
/// </para>
/// </summary>
public class BusBuilder
{
    private readonly List<Action<IServiceProvider>> _subscriptions = new();
    private readonly HashSet<Type> _internalEvents = new();
    private readonly WebApplicationBuilder _webHost;

    public BusBuilder(WebApplicationBuilder webHost)
    {
        _webHost = webHost;
    }

    public BusBuilder SubscribeToEvent<TEvent>() where TEvent : IEvent
    {
        if (!_internalEvents.Add(typeof(TEvent)))
            return this;

        _subscriptions.Add(services =>
        {
            var bus = services.GetRequiredService<IESBClient>();
            var handlers = BuildHandlers<TEvent>(services);
            if (handlers.Count == 0)
                throw new InvalidOperationException(typeof(TEvent).FullName);

            foreach (var handler in handlers)
                bus.WithEventHandlerAsync(handler).GetAwaiter().GetResult();
        });

        return this;
    }

    public BusBuilder SubscribeToExternalEvent<TEvent>(string? group = null) where TEvent : IEvent
    {
        _subscriptions.Add(services =>
        {
            var externalBus = services.GetService<IExternalEsbClient>();
            if (externalBus == null) return;

            // The external client re-resolves the concrete handler from its own scope for every message and
            // only reads the group and the runtime type off what it is given, so a throwaway scope is enough
            // here — and it keeps the resolution off the root provider.
            using var scope = services.CreateScope();

            foreach (var handler in scope.ServiceProvider.GetServices<IEventHandler<TEvent>>())
                if (group == handler.GetHandlerGroup())
                    externalBus.WithEventHandlerAsync(handler, group).GetAwaiter().GetResult();
        });

        return this;
    }

    public WebApplication Build()
    {
        var app = _webHost.Build();

        // app.Services is the provider the host actually runs on, so handlers hold the live scope factory
        // and the same bus/queue singletons the hosted services started.
        foreach (var subscribe in _subscriptions) subscribe(app.Services);

        return app;
    }

    /// <summary>
    /// Turns every registration of <c>IEventHandler&lt;TEvent&gt;</c> into a proxy, reading the descriptors
    /// rather than resolving them so that nothing is constructed outside a scope.
    /// </summary>
    private List<IEventHandler<TEvent>> BuildHandlers<TEvent>(IServiceProvider services) where TEvent : IEvent
    {
        var serviceType = typeof(IEventHandler<TEvent>);
        var handlers = new List<IEventHandler<TEvent>>();

        foreach (var descriptor in _webHost.Services)
        {
            if (descriptor.IsKeyedService || descriptor.ServiceType != serviceType) continue;

            // Registered as a ready-made instance: its lifetime is the caller's choice, so it is kept as is.
            if (descriptor.ImplementationInstance is IEventHandler<TEvent> instance)
            {
                handlers.Add(instance);
                continue;
            }

            if (descriptor.ImplementationFactory is { } factory)
            {
                handlers.Add(new ScopedEventHandler<TEvent>(services,
                    scoped => (IEventHandler<TEvent>)factory(scoped)));
                continue;
            }

            if (descriptor.ImplementationType is { } implementationType)
                handlers.Add(new ScopedEventHandler<TEvent>(services,
                    scoped => (IEventHandler<TEvent>)ActivatorUtilities.CreateInstance(scoped,
                        implementationType)));
        }

        return handlers;
    }
}
