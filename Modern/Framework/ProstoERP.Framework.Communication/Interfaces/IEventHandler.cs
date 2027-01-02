using ProstoERP.Contracts.Common.Interfaces;

namespace ProstoERP.Framework.Communication.Interfaces;

public interface IEventHandler<in T> where T : IEvent
{
    Task HandleAsync(T @event);

    string? GetHandlerGroup()
    {
        return null;
    }
}
