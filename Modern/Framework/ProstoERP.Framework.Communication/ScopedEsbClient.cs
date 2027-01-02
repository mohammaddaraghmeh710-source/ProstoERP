using System.Collections.Concurrent;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Communication.Interfaces;

namespace ProstoERP.Framework.Communication;

// The host subscribes scoped handler proxies through BusBuilder.
// Delivery completes only after all consumers acknowledge the event.
public sealed class ScopedEsbClient : IESBClient
{
    private readonly ConcurrentDictionary<Type, List<object>> _subscriptions = new();

    public async Task ProduceAsync<T>(T value) where T : IEvent
    {
        if (!_subscriptions.TryGetValue(typeof(T), out var subscribers))
            throw new InvalidOperationException(typeof(T).FullName);

        IEventHandler<T>[] handlers;
        lock (subscribers)
            handlers = subscribers.Cast<IEventHandler<T>>().ToArray();

        if (handlers.Length == 0)
            throw new InvalidOperationException(typeof(T).FullName);

        await Task.WhenAll(handlers.Select(handler => InvokeAsync(handler, value)));
    }

    public Task WithEventHandlerAsync<T>(IEventHandler<T> handler) where T : IEvent
    {
        var subscribers = _subscriptions.GetOrAdd(typeof(T), _ => []);
        lock (subscribers)
        {
            if (!subscribers.Contains(handler))
                subscribers.Add(handler);
        }

        return Task.CompletedTask;
    }

    private static async Task InvokeAsync<T>(IEventHandler<T> handler, T value) where T : IEvent =>
        await handler.HandleAsync(value);
}
