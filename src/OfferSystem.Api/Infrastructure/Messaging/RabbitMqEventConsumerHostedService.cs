using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using OfferSystem.Api.Approvals;
using OfferSystem.Api.Infrastructure.Messaging.Events;
using OfferSystem.Api.Offers;

namespace OfferSystem.Api.Infrastructure.Messaging;

public class RabbitMqEventConsumerHostedService : BackgroundService
{
    private const string ExchangeName = "offersystem.events";
    private const string QueueName = "offersystem.api";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RabbitMqEventConsumerHostedService> _logger;
    private readonly RabbitMqOptions _options;

    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMqEventConsumerHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<RabbitMqEventConsumerHostedService> logger,
        IOptions<RabbitMqOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _ = Task.Run(async () =>
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var factory = new ConnectionFactory
                    {
                        HostName = _options.Host,
                        Port = _options.Port,
                        UserName = _options.User,
                        Password = _options.Pass,
                        DispatchConsumersAsync = true
                    };

                    _connection = factory.CreateConnection();
                    _channel = _connection.CreateModel();

                    _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true);
                    _channel.QueueDeclare(queue: QueueName, durable: true, exclusive: false, autoDelete: false);

                    Bind(OfferSubmittedIntegrationEventType);
                    Bind(OfferApprovedIntegrationEventType);
                    Bind(OfferRejectedIntegrationEventType);

                    var consumer = new AsyncEventingBasicConsumer(_channel);
                    consumer.Received += OnMessageReceivedAsync;

                    _channel.BasicConsume(queue: QueueName, autoAck: false, consumer: consumer);

                    _logger.LogInformation("RabbitMQ consumer connected at {Host}:{Port}", _options.Host, _options.Port);
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "RabbitMQ connection failed. Retrying in 5 seconds...");
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
        }, stoppingToken);

        stoppingToken.Register(Close);

        return Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs eventArgs)
    {
        return ProcessMessageAsync(eventArgs);
    }

    private async Task ProcessMessageAsync(BasicDeliverEventArgs eventArgs)
    {
        var channel = _channel;
        if (channel == null || !_connection!.IsOpen)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var body = eventArgs.Body.ToArray();
        var message = Encoding.UTF8.GetString(body);
        var routingKey = eventArgs.RoutingKey;

        try
        {
            if (routingKey == OfferSubmittedIntegrationEventType)
            {
                var evt = JsonSerializer.Deserialize<OfferSubmittedIntegrationEvent>(message);
                if (evt != null)
                {
                    await HandleOfferSubmittedAsync(db, evt, CancellationToken.None);
                }
            }
            else if (routingKey == OfferApprovedIntegrationEventType)
            {
                var evt = JsonSerializer.Deserialize<OfferApprovedIntegrationEvent>(message);
                if (evt != null)
                {
                    await HandleOfferApprovedAsync(db, evt, CancellationToken.None);
                }
            }
            else if (routingKey == OfferRejectedIntegrationEventType)
            {
                var evt = JsonSerializer.Deserialize<OfferRejectedIntegrationEvent>(message);
                if (evt != null)
                {
                    await HandleOfferRejectedAsync(db, evt, CancellationToken.None);
                }
            }

            await db.SaveChangesAsync(CancellationToken.None);
            channel.BasicAck(deliveryTag: eventArgs.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process message {RoutingKey}", routingKey);
            channel.BasicNack(deliveryTag: eventArgs.DeliveryTag, multiple: false, requeue: false);
        }
    }

    private static Task HandleOfferSubmittedAsync(AppDbContext db, OfferSubmittedIntegrationEvent evt, CancellationToken cancellationToken)
    {
        var requiredRole = evt.TotalNet switch
        {
            >= 50000m => ApprovalRole.Director,
            >= 10000m => ApprovalRole.Manager,
            _ => ApprovalRole.Admin
        };

        var approval = new ApprovalRequest
        {
            Id = Guid.NewGuid(),
            OfferId = evt.OfferId,
            RequiredRole = requiredRole,
            State = ApprovalState.Pending,
            RequestedBy = evt.RequestedBy,
            RequestedAtUtc = evt.OccurredOnUtc
        };

        db.ApprovalRequests.Add(approval);

        return Task.CompletedTask;
    }

    private static async Task HandleOfferApprovedAsync(AppDbContext db, OfferApprovedIntegrationEvent evt, CancellationToken cancellationToken)
    {
        var offer = await db.Offers.FirstOrDefaultAsync(o => o.Id == evt.OfferId, cancellationToken);
        if (offer != null)
        {
            offer.Status = OfferStatus.Approved;
            offer.UpdatedAtUtc = DateTime.UtcNow;
            offer.Version += 1;
        }

        var approval = await db.ApprovalRequests.FirstOrDefaultAsync(a => a.Id == evt.ApprovalId, cancellationToken);
        if (approval != null)
        {
            approval.State = ApprovalState.Approved;
            approval.DecidedAtUtc = evt.OccurredOnUtc;
            approval.DecidedBy = evt.DecidedBy;
        }
    }

    private static async Task HandleOfferRejectedAsync(AppDbContext db, OfferRejectedIntegrationEvent evt, CancellationToken cancellationToken)
    {
        var offer = await db.Offers.FirstOrDefaultAsync(o => o.Id == evt.OfferId, cancellationToken);
        if (offer != null)
        {
            offer.Status = OfferStatus.Rejected;
            offer.UpdatedAtUtc = DateTime.UtcNow;
            offer.Version += 1;
        }

        var approval = await db.ApprovalRequests.FirstOrDefaultAsync(a => a.Id == evt.ApprovalId, cancellationToken);
        if (approval != null)
        {
            approval.State = ApprovalState.Rejected;
            approval.DecidedAtUtc = evt.OccurredOnUtc;
            approval.DecidedBy = evt.DecidedBy;
        }
    }

    private void Bind(string routingKey)
    {
        _channel!.QueueBind(queue: QueueName, exchange: ExchangeName, routingKey: routingKey);
    }

    public override void Dispose()
    {
        Close();
        base.Dispose();
    }

    private void Close()
    {
        try
        {
            _channel?.Close();
            _connection?.Close();
        }
        catch
        {
            // ignore
        }
        finally
        {
            _channel?.Dispose();
            _connection?.Dispose();
        }
    }

    private const string OfferSubmittedIntegrationEventType = "OfferSubmittedIntegrationEvent";
    private const string OfferApprovedIntegrationEventType = "OfferApprovedIntegrationEvent";
    private const string OfferRejectedIntegrationEventType = "OfferRejectedIntegrationEvent";
}
