using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProstoERP.Framework.SignalRClients.Core.Contracts;
using ProstoERP.Framework.SignalRClients.Core.Options;
using ProstoERP.Framework.SignalRClients.Interfaces;

namespace ProstoERP.Framework.SignalRClients.Clients;

public class SignalRClient : ISignalRClient
{
    private readonly HubConnection _hubConnection;
    private readonly ILogger<SignalRClient> _logger;
    private readonly SignalRNotificationsOptions _options;

    public SignalRClient(IOptions<SignalRNotificationsOptions> options, ILogger<SignalRClient> logger)
    {
        _logger = logger;
        _options = options.Value;

        if (string.IsNullOrWhiteSpace(_options.Endpoint))
            throw new ArgumentException("SignalR endpoint must be configured", nameof(options));

        var hubUrl = _options.Endpoint;

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(hubUrl, httpOptions =>
            {
                var accessToken = _options.AccessToken;
                if (!string.IsNullOrWhiteSpace(accessToken))
                    httpOptions.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);

                foreach (var header in _options.Headers)
                    httpOptions.Headers[header.Key] = header.Value;

                httpOptions.HttpMessageHandlerFactory = handler =>
                {
                    if (!_options.ValidateServerCertificate && handler is HttpClientHandler clientHandler)
                        clientHandler.ServerCertificateCustomValidationCallback =
                            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
                    return handler;
                };
            })
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.Reconnecting += OnReconnecting;
        _hubConnection.Reconnected += OnReconnected;
        _hubConnection.Closed += OnClosed;
    }

    public async Task ConnectAsync()
    {
        try
        {
            await _hubConnection.StartAsync();
            _logger.LogInformation("Connected to SignalR notification hub at {Endpoint}", _options.Endpoint);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to SignalR notification hub at {Endpoint}", _options.Endpoint);
            throw;
        }
    }

    public async Task SendNotificationAsync(string connectionId, NotificationPayload payload)
    {
        try
        {
            await _hubConnection.InvokeAsync("SendNotificationAsync", connectionId, payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send notification to connection {ConnectionId}", connectionId);
            throw;
        }
    }

    public async Task SendBulkNotificationsAsync(IEnumerable<string> connectionIds, NotificationPayload payload)
    {
        try
        {
            await _hubConnection.InvokeAsync("SendBulkNotificationsAsync", connectionIds, payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send bulk notifications");
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _hubConnection.DisposeAsync();
    }

    public async Task DisconnectAsync()
    {
        try
        {
            if (_hubConnection.State == HubConnectionState.Disconnected)
            {
                _logger.LogInformation("SignalR connection is already disconnected.");
                return;
            }

            await _hubConnection.StopAsync();
            _logger.LogInformation("Disconnected from SignalR notification hub at {Endpoint}", _options.Endpoint);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disconnect from SignalR notification hub at {Endpoint}", _options.Endpoint);
        }
    }

    private Task OnReconnecting(Exception? exception)
    {
        _logger.LogWarning(exception, "Reconnecting to SignalR notification hub");
        return Task.CompletedTask;
    }

    private Task OnReconnected(string? connectionId)
    {
        _logger.LogInformation("Reconnected to SignalR notification hub. ConnectionId: {ConnectionId}", connectionId);
        return Task.CompletedTask;
    }

    private Task OnClosed(Exception? exception)
    {
        _logger.LogError(exception, "Connection to SignalR notification hub closed");
        return Task.CompletedTask;
    }
}
