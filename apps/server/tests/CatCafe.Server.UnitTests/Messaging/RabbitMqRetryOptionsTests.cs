using System;
using System.Collections.Generic;
using CatCafe.Server.Infrastructure.Configuration;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class RabbitMqRetryOptionsTests
{
    [Fact]
    public void Configuration_BindsRetryOptionsCorrectly()
    {
        var configData = new Dictionary<string, string?>
        {
            ["RabbitMq:HostName"] = "custom-rabbit",
            ["RabbitMq:Port"] = "5673",
            ["RabbitMq:Retry:InitialIntervalMs"] = "1500",
            ["RabbitMq:Retry:MaxIntervalMs"] = "45000",
            ["RabbitMq:Retry:BackoffMultiplier"] = "2.5",
            ["RabbitMq:Retry:JitterFactor"] = "0.15"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var options = configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>();

        options.Should().NotBeNull();
        options!.HostName.Should().Be("custom-rabbit");
        options.Port.Should().Be(5673);
        options.Retry.Should().NotBeNull();
        options.Retry.InitialIntervalMs.Should().Be(1500);
        options.Retry.MaxIntervalMs.Should().Be(45000);
        options.Retry.BackoffMultiplier.Should().Be(2.5);
        options.Retry.JitterFactor.Should().Be(0.15);
    }

    [Fact]
    public void GetDelay_WithNoJitter_ComputesExactExponentialBackoff()
    {
        var retry = new RabbitMqRetryOptions
        {
            InitialIntervalMs = 1000,
            MaxIntervalMs = 30000,
            BackoffMultiplier = 2.0,
            JitterFactor = 0.0
        };

        retry.GetDelay(1).TotalMilliseconds.Should().Be(1000);
        retry.GetDelay(2).TotalMilliseconds.Should().Be(2000);
        retry.GetDelay(3).TotalMilliseconds.Should().Be(4000);
        retry.GetDelay(4).TotalMilliseconds.Should().Be(8000);
        retry.GetDelay(5).TotalMilliseconds.Should().Be(16000);
        retry.GetDelay(6).TotalMilliseconds.Should().Be(30000);
        retry.GetDelay(10).TotalMilliseconds.Should().Be(30000);
    }

    [Fact]
    public void GetDelay_WithJitter_StaysWithinExpectedBounds()
    {
        var retry = new RabbitMqRetryOptions
        {
            InitialIntervalMs = 1000,
            MaxIntervalMs = 30000,
            BackoffMultiplier = 2.0,
            JitterFactor = 0.2
        };

        for (int attempt = 1; attempt <= 10; attempt++)
        {
            double baseInterval = Math.Min(retry.MaxIntervalMs, retry.InitialIntervalMs * Math.Pow(retry.BackoffMultiplier, attempt - 1));
            double minExpected = baseInterval * (1.0 - retry.JitterFactor);
            double maxExpected = baseInterval * (1.0 + retry.JitterFactor);

            for (int i = 0; i < 20; i++)
            {
                var delay = retry.GetDelay(attempt);
                delay.TotalMilliseconds.Should().BeInRange(minExpected - 1.0, maxExpected + 1.0);
            }
        }
    }

    [Fact]
    public void GetDelay_WithAttemptZeroOrNegative_DefaultsToAttemptOne()
    {
        var retry = new RabbitMqRetryOptions
        {
            InitialIntervalMs = 1000,
            MaxIntervalMs = 30000,
            BackoffMultiplier = 2.0,
            JitterFactor = 0.0
        };

        retry.GetDelay(0).TotalMilliseconds.Should().Be(1000);
        retry.GetDelay(-5).TotalMilliseconds.Should().Be(1000);
    }

    [Fact]
    public void Configuration_BindsConsumerRetryIntervalsAndFallsBackWhenEmpty()
    {
        var configData = new Dictionary<string, string?>
        {
            ["RabbitMq:Retry:ConsumerRetryIntervalsMs:0"] = "200",
            ["RabbitMq:Retry:ConsumerRetryIntervalsMs:1"] = "500"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var options = configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>();

        options.Should().NotBeNull();
        options!.Retry.GetConsumerRetryIntervals().Should().Equal(
            TimeSpan.FromMilliseconds(200),
            TimeSpan.FromMilliseconds(500));

        var emptyOptions = new RabbitMqRetryOptions { ConsumerRetryIntervalsMs = [] };
        emptyOptions.GetConsumerRetryIntervals().Should().Equal(
            TimeSpan.FromMilliseconds(150),
            TimeSpan.FromMilliseconds(350),
            TimeSpan.FromMilliseconds(750));
    }
}
