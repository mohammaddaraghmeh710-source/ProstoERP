using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProstoERP.Contracts.Common.Interfaces;
using ProstoERP.Framework.Communication.Interfaces;
using ProstoERP.Framework.Communication.RabbitMQ.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ProstoERP.Framework.Communication.RabbitMQ;

public sealed class RabbitMq(IOptions<RabbitMqOption> settings, IServiceScopeFactory scopes,
    ILogger<RabbitMq> logger) : IExternalEsbClient, IAsyncDisposable
{
    private readonly Lazy<Task<IConnection>> _connection = new(() =>
    {
        var options = settings.Value;
        var factory = new ConnectionFactory
        {
            UserName = options.Username,
            Password = options.Password,
            VirtualHost = options.VirtualHost,
            Port = options.Port
        };
        return factory.CreateConnectionAsync(options.Hostnames);
    });

    private async Task<IChannel> OpenChannelAsync()
    {
        var connection = await _connection.Value;
        var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(settings.Value.ExchangeName, ExchangeType.Topic, durable: true);
        return channel;
    }

    public async Task ProduceAsync<T>(T value) where T : IEvent
    {
        await using var channel = await OpenChannelAsync();
        await channel.BasicPublishAsync(settings.Value.ExchangeName, typeof(T).Name, false,
            new BasicProperties { Persistent = true }, JsonSerializer.SerializeToUtf8Bytes(value));
    }

    public async Task WithEventHandlerAsync<TEvent>(IEventHandler<TEvent> handler, string? group = null)
        where TEvent : IEvent
    {
        var handlerType = handler.GetType();
        var route = typeof(TEvent).Name;
        var queue = $"{group ?? settings.Value.ConsumerGroup}.{route}.{handlerType.FullName}";
        var channel = await OpenChannelAsync();
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(queue, settings.Value.ExchangeName, route);
        await channel.BasicQosAsync(0, 1, false);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<TEvent>(delivery.Body.Span) ?? throw new JsonException();
                await using var scope = scopes.CreateAsyncScope();
                var target = scope.ServiceProvider.GetServices<IEventHandler<TEvent>>()
                    .Single(candidate => candidate.GetType() == handlerType && candidate.GetHandlerGroup() == group);
                await target.HandleAsync(message);
            }
            catch (Exception error)
            {
                logger.LogError("Failed to process {Event} ({ErrorType}).", route, error.GetType().Name);
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
                return;
            }
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };
        await channel.BasicConsumeAsync(queue, autoAck: false, consumer: consumer);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection.IsValueCreated && _connection.Value.IsCompletedSuccessfully)
            await (await _connection.Value).DisposeAsync();
    }
}
