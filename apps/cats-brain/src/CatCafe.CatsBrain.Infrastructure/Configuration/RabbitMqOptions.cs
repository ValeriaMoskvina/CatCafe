namespace CatCafe.CatsBrain.Infrastructure.Configuration;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; init; } = "localhost";

    public string HostName
    {
        get => Host;
        init => Host = value;
    }

    public string VirtualHost { get; init; } = "/";

    public int Port { get; init; } = 5672;

    public string Username { get; init; } = "catcafe";

    public string UserName
    {
        get => Username;
        init => Username = value;
    }

    public string Password { get; init; } = "catcafe_pass";

    public string ExchangeName { get; init; } = "catcafe.events";

    public string QueueName { get; init; } = "cats-brain.events";
}
