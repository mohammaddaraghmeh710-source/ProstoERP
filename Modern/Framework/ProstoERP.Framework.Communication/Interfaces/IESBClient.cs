using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Communication.Interfaces;

public interface IESBClient
{
    Task ProduceAsync<T>(T value) where T : IEvent;

    Task WithEventHandlerAsync<TEvent>(IEventHandler<TEvent> handler) where TEvent : IEvent;
}
