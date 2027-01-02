using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Communication.Interfaces;

public interface IExternalEsbClient
{
    Task ProduceAsync<T>(T value) where T : IEvent;

    Task WithEventHandlerAsync<TEvent>(IEventHandler<TEvent> handler, string? group = null) where TEvent : IEvent;
}
