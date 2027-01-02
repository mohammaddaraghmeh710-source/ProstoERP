using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Communication.Interfaces;

namespace ProstoERP.Framework.Communication.InMemory;

public class InMemoryClient : IESBClient
{
    private readonly ConcurrentDictionary<string, List<object>> Subscribers = new();
    private readonly ILogger<InMemoryClient> _logger;
    private readonly InMemoryEventQueue _queue;

    public InMemoryClient(ILogger<InMemoryClient> logger,
        InMemoryEventQueue queue)
    {
        _logger = logger;
        _queue = queue;
    }

    /// <summary>
    /// Hands every subscribed handler to the worker threads and returns immediately — the API request never waits
    /// for a handler, never starts a thread, and never blocks when the queue is busy. Handlers run on the bus's
    /// own threads, capped at the configured worker count.
    /// </summary>
    public Task ProduceAsync<T>(T value) where T : IEvent
    {
        var eventName = typeof(T).Name;
        if (!Subscribers.TryGetValue(eventName, out var handlers))
            return Task.CompletedTask;

        // Snapshot under the lock: subscriptions may still be added while an event is being produced.
        object[] snapshot;
        lock (handlers)
        {
            snapshot = handlers.ToArray();
        }

        foreach (var subscriber in snapshot)
        {
            if (subscriber is not IEventHandler<T> handler)
            {
                _logger.LogError("Subscriber {Subscriber} is not a handler for {EventName}; skipped.",
                    subscriber.GetType().Name, eventName);
                continue;
            }

            if (!_queue.TryEnqueue(() => InvokeHandlerAsync(handler, value, eventName)))
                _logger.LogError(
                    "Event {EventName} was dropped for handler {Handler}: the in-memory bus queue is full ({Pending} pending, {Dropped} dropped so far).",
                    eventName, handler.GetType().Name, _queue.PendingCount, _queue.DroppedCount);
        }

        return Task.CompletedTask;
    }

    public Task WithEventHandlerAsync<TEvent>(IEventHandler<TEvent> handler) where TEvent : IEvent
    {
        var handlers = Subscribers.GetOrAdd(typeof(TEvent).Name, _ => new List<object>());
        lock (handlers)
        {
            handlers.Add(handler);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Runs one handler on a worker. Every failure — including a failure while reporting the failure — is contained
    /// here, so a throwing handler can never bring the worker or the process down.
    /// </summary>
    private async Task InvokeHandlerAsync<T>(IEventHandler<T> handler, T value, string eventName) where T : IEvent
    {
        try
        {
            await handler.HandleAsync(value);
        }
        catch (Exception e)
        {
            _logger.LogError("Event {EventName} failed ({ErrorType}).", eventName, e.GetType().Name);
        }
    }
}
