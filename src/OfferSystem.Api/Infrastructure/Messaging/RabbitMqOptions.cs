namespace OfferSystem.Api.Infrastructure.Messaging;

public class RabbitMqOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "app";
    public string Pass { get; set; } = "app";
}
