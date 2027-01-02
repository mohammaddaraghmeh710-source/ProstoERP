using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Communication.Interfaces;

namespace ProstoERP.Framework.Communication.BusFactory;

internal sealed class ScopedEventHandler<TEvent> : IEventHandler<TEvent> where TEvent : IEvent
{
    private readonly Func<IServiceProvider, IEventHandler<TEvent>> _resolve;
    private readonly IServiceProvider _services;

    public ScopedEventHandler(IServiceProvider services, Func<IServiceProvider, IEventHandler<TEvent>> resolve)
    {
        _services = services;
        _resolve = resolve;
    }

    public async Task HandleAsync(TEvent @event)
    {
        using var scope = _services.CreateScope();
        await _resolve(scope.ServiceProvider).HandleAsync(@event);
    }
}
