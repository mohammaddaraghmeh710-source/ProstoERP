using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Communication.Interfaces;

namespace ProstoERP.Framework.Communication;

// Each message uses a fresh scope. Acknowledgement requires every subscribed handler to complete.
public sealed class ScopedEsbClient(IServiceScopeFactory scopes) : IESBClient
{
    private readonly Dictionary<Type, List<object>> _subscriptions = [];

    public async Task ProduceAsync<T>(T value) where T : IEvent
    {
        await using var scope = scopes.CreateAsyncScope();
        var handlers = scope.ServiceProvider.GetServices<IEventHandler<T>>().ToList();
        if (_subscriptions.TryGetValue(typeof(T), out var additional))
            handlers.AddRange(additional.Cast<IEventHandler<T>>());
        if (handlers.Count == 0)
            throw new InvalidOperationException(typeof(T).FullName);

        foreach (var handler in handlers.Distinct())
            await handler.HandleAsync(value);
    }

    public Task WithEventHandlerAsync<T>(IEventHandler<T> handler) where T : IEvent
    {
        if (!_subscriptions.TryGetValue(typeof(T), out var handlers))
            _subscriptions[typeof(T)] = handlers = [];
        handlers.Add(handler);
        return Task.CompletedTask;
    }
}
