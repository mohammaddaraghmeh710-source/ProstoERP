using ProstoERP.Framework.SignalRClients.Core.Contracts;

namespace ProstoERP.Framework.SignalRClients.Interfaces;

public interface ISignalRClient : IAsyncDisposable
{
    Task ConnectAsync();
    Task DisconnectAsync();
    Task SendNotificationAsync(string connectionId, NotificationPayload payload);
    Task SendBulkNotificationsAsync(IEnumerable<string> connectionIds, NotificationPayload payload);
}
