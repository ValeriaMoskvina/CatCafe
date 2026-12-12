namespace CatCafe.CatsBrain.Infrastructure.Configuration;

public class RabbitMqOptions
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

    public string Username { get; init; } = string.Empty;

    public string UserName
    {
        get => Username;
        init => Username = value;
    }

    public string Password { get; init; } = string.Empty;

    public string ExchangeName { get; init; } = "catcafe.events";

    public string QueueName { get; init; } = "cats-brain.events";

    public RabbitMqRetryOptions Retry { get; init; } = new();
}

public class RabbitMqRetryOptions
{
    public int InitialIntervalMs { get; init; } = 1000;
    public int MaxIntervalMs { get; init; } = 30000;
    public double BackoffMultiplier { get; init; } = 2.0;
    public double JitterFactor { get; init; } = 0.2;
    public int[] ConsumerRetryIntervalsMs { get; init; } = [];

    public TimeSpan[] GetConsumerRetryIntervals()
    {
        var intervals = ConsumerRetryIntervalsMs is { Length: > 0 }
            ? ConsumerRetryIntervalsMs
            : [150, 350, 750];

        return intervals
            .Select(ms => TimeSpan.FromMilliseconds(Math.Max(1, ms)))
            .ToArray();
    }

    public TimeSpan GetDelay(int attempt)
    {
        if (attempt <= 0)
        {
            attempt = 1;
        }

        double interval = InitialIntervalMs * Math.Pow(BackoffMultiplier, attempt - 1);
        if (interval > MaxIntervalMs || double.IsInfinity(interval) || double.IsNaN(interval))
        {
            interval = MaxIntervalMs;
        }

        if (JitterFactor > 0)
        {
            double jitterRange = interval * Math.Clamp(JitterFactor, 0.0, 1.0);
            double jitter = (Random.Shared.NextDouble() * 2.0 - 1.0) * jitterRange;
            interval = Math.Max(0, interval + jitter);
        }

        return TimeSpan.FromMilliseconds(interval);
    }
}
