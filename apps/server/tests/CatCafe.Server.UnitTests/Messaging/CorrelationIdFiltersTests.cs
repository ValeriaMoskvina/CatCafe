using System.Diagnostics;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Observability;
using CatCafe.Server.Infrastructure.Messaging;
using FluentAssertions;
using MassTransit;
using MassTransit.Serialization;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CatCafe.Server.UnitTests.Messaging;

public class CorrelationIdFiltersTests
{
    [Fact]
    public async Task ConsumeFilter_WhenNoActiveActivity_RestoresCorrelationIdFromHeaderIntoContextAndLogScope()
    {
        Activity.Current = null;

        var loggerMock = new Mock<ILogger<CorrelationIdConsumeFilter<CatFedIntegrationEvent>>>();
        IDictionary<string, object>? capturedScope = null;
        loggerMock
            .Setup(l => l.BeginScope(It.IsAny<Dictionary<string, object>>()))
            .Callback<Dictionary<string, object>>(s => capturedScope = s)
            .Returns(Mock.Of<IDisposable>());

        var headersMock = new Mock<Headers>();
        headersMock
            .Setup(h => h.Get<string>(CorrelationContext.HeaderName, null))
            .Returns("corr-prod-unsampled-123");

        var consumeContextMock = new Mock<ConsumeContext<CatFedIntegrationEvent>>();
        consumeContextMock.Setup(c => c.Headers).Returns(headersMock.Object);

        string? observedAmbient = null;
        var nextMock = new Mock<IPipe<ConsumeContext<CatFedIntegrationEvent>>>();
        nextMock
            .Setup(n => n.Send(consumeContextMock.Object))
            .Callback(() => observedAmbient = CorrelationContext.Current)
            .Returns(Task.CompletedTask);

        var filter = new CorrelationIdConsumeFilter<CatFedIntegrationEvent>(loggerMock.Object);
        await filter.Send(consumeContextMock.Object, nextMock.Object);

        observedAmbient.Should().Be("corr-prod-unsampled-123");
        CorrelationContext.Current.Should().BeNull();
        capturedScope.Should().NotBeNull();
        capturedScope![CorrelationContext.LogPropertyName].Should().Be("corr-prod-unsampled-123");
    }

    [Fact]
    public async Task PublishFilter_WhenNoActiveActivity_PropagatesCorrelationIdFromAmbientContext()
    {
        Activity.Current = null;

        var sendHeaders = new DictionarySendHeaders();
        var publishContextMock = new Mock<PublishContext<CatStateUpdatedIntegrationEvent>>();
        publishContextMock.Setup(c => c.Headers).Returns(sendHeaders);

        var nextMock = new Mock<IPipe<PublishContext<CatStateUpdatedIntegrationEvent>>>();
        nextMock.Setup(n => n.Send(publishContextMock.Object)).Returns(Task.CompletedTask);

        var filter = new CorrelationIdPublishFilter<CatStateUpdatedIntegrationEvent>();

        using (CorrelationContext.Push("corr-ambient-456"))
        {
            await filter.Send(publishContextMock.Object, nextMock.Object);
        }

        sendHeaders.Get<string>(CorrelationContext.HeaderName, null).Should().Be("corr-ambient-456");
    }

    [Fact]
    public async Task PublishFilter_WhenHeaderAlreadyPresent_DoesNotOverwrite()
    {
        Activity.Current = null;

        var sendHeaders = new DictionarySendHeaders();
        sendHeaders.Set(CorrelationContext.HeaderName, "existing-corr-789");

        var publishContextMock = new Mock<PublishContext<CatStateUpdatedIntegrationEvent>>();
        publishContextMock.Setup(c => c.Headers).Returns(sendHeaders);

        var nextMock = new Mock<IPipe<PublishContext<CatStateUpdatedIntegrationEvent>>>();
        nextMock.Setup(n => n.Send(publishContextMock.Object)).Returns(Task.CompletedTask);

        var filter = new CorrelationIdPublishFilter<CatStateUpdatedIntegrationEvent>();

        using (CorrelationContext.Push("other-corr"))
        {
            await filter.Send(publishContextMock.Object, nextMock.Object);
        }

        sendHeaders.Get<string>(CorrelationContext.HeaderName, null).Should().Be("existing-corr-789");
    }
}
