using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using Microsoft.Extensions.Options;

namespace OfferSystem.Api.Infrastructure.Messaging;

public class RabbitMqHealthCheck : IHealthCheck
{
    private readonly ConnectionFactory _factory;
    private const string ExchangeName = "offersystem.events";

    public RabbitMqHealthCheck(IOptions<RabbitMqOptions> options)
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

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _factory.CreateConnection();
            using var channel = connection.CreateModel();

            channel.ExchangeDeclare(exchange: ExchangeName, type: ExchangeType.Topic, durable: true);

            return Task.FromResult(HealthCheckResult.Healthy("RabbitMQ reachable"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("RabbitMQ unreachable", ex));
        }
    }
}
