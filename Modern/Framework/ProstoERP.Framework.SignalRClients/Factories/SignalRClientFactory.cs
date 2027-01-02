using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProstoERP.Framework.SignalRClients.Clients;
using ProstoERP.Framework.SignalRClients.Core.Options;
using ProstoERP.Framework.SignalRClients.Interfaces;

namespace ProstoERP.Framework.SignalRClients.Factories;

public class SignalRClientFactory : ISignalRClientFactory
{
    private readonly ILoggerFactory _loggerFactory;

    public SignalRClientFactory(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }

    public ISignalRClient CreateClient(SignalRNotificationsOptions options)
    {
        var logger = _loggerFactory.CreateLogger<SignalRClient>();
        return new SignalRClient(Options.Create(options), logger);
    }
}
