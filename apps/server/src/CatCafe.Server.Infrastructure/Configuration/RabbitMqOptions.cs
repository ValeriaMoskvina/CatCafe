namespace CatCafe.Server.Infrastructure.Configuration;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string UserName { get; init; } = "catcafe";
    public string Password { get; init; } = "catcafe_pass";
    public string VirtualHost { get; init; } = "/";
    public string ExchangeName { get; init; } = "catcafe.events";
    public string ServerQueueName { get; init; } = "catcafe-server.events";
}
