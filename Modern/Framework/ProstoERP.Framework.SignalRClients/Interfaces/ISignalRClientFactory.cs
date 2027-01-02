using ProstoERP.Framework.SignalRClients.Core.Options;

namespace ProstoERP.Framework.SignalRClients.Interfaces;

public interface ISignalRClientFactory
{
    ISignalRClient CreateClient(SignalRNotificationsOptions options);
}
