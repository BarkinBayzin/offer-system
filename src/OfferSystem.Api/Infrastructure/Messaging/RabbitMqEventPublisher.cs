using System.Text;
using RabbitMQ.Client;
using OfferSystem.BuildingBlocks.Messaging;
using Microsoft.Extensions.Options;

namespace OfferSystem.Api.Infrastructure.Messaging;

public class RabbitMqEventPublisher : IEventPublisher, IDisposable
{
    private readonly ConnectionFactory _factory;
    private IConnection? _connection;
    private IModel? _channel;
    private const string ExchangeName = "offersystem.events";

    public RabbitMqEventPublisher(IOptions<RabbitMqOptions> options)
    {
        var cfg = options.Value;
        _factory = new ConnectionFactory
        {
            HostName = cfg.Host,
            Port = cfg.Port,
            UserName = cfg.User,
            Password = cfg.Pass,
            DispatchConsumersAsync = true
        };
    }

    public Task PublishAsync(string routingKey, string payloadJson, CancellationToken cancellationToken = default)
    {
        EnsureChannel();

        var channel = _channel ?? throw new InvalidOperationException("RabbitMQ channel is not available.");

        var body = Encoding.UTF8.GetBytes(payloadJson);

        channel.ExchangeDeclare(exchange: ExchangeName, type: ExchangeType.Topic, durable: true);

        var properties = channel.CreateBasicProperties();
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;

        channel.BasicPublish(
            exchange: ExchangeName,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: properties,
            body: body);

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }

    private void EnsureChannel()
    {
        if (_connection is { IsOpen: true } && _channel is { IsOpen: true })
        {
            return;
        }

        _channel?.Dispose();
        _connection?.Dispose();

        _connection = _factory.CreateConnection();
        _channel = _connection.CreateModel();
    }
}
