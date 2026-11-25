using System.Net.Sockets;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using FluentAssertions;
using RabbitMQ.Client.Exceptions;

namespace CatCafe.Server.UnitTests.Messaging;

public class OutboxBrokerExceptionTests
{
    [Theory]
    [InlineData(typeof(BrokerUnreachableException))]
    [InlineData(typeof(ConnectFailureException))]
    [InlineData(typeof(SocketException))]
    [InlineData(typeof(TimeoutException))]
    public void IsBrokerConnectionException_DetectsTransportAndNetworkExceptions(Type exceptionType)
    {
        Exception ex;
        if (exceptionType == typeof(BrokerUnreachableException))
        {
            ex = new BrokerUnreachableException(new Exception("Inner error"));
        }
        else if (exceptionType == typeof(ConnectFailureException))
        {
            ex = new ConnectFailureException("Connection failed", new Exception());
        }
        else
        {
            ex = (Exception)Activator.CreateInstance(exceptionType)!;
        }

        OutboxProcessorBackgroundService.IsBrokerConnectionException(ex).Should().BeTrue();
    }
}
