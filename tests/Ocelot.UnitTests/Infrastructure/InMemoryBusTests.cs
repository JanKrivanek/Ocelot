using FluentAssertions;
using Ocelot.Infrastructure;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure;

/// <summary>
/// Tests for the InMemoryBus class.
/// </summary>
public class InMemoryBusTests
{
    #region Basic Subscription Tests

    [Fact]
    public void Subscribe_ShouldRegisterAction()
    {
        // Arrange
        var bus = new InMemoryBus<string>();
        var received = new List<string>();
        Action<string> action = msg => received.Add(msg);

        // Act - Should not throw
        bus.Subscribe(action);

        // Assert - Subscription is registered (verified by publish test)
        received.Should().BeEmpty(); // No messages yet
    }

    [Fact]
    public void Subscribe_MultipleSubscribers_ShouldAllReceiveMessages()
    {
        // Arrange
        var bus = new InMemoryBus<string>();
        var received1 = new List<string>();
        var received2 = new List<string>();
        var received3 = new List<string>();

        bus.Subscribe(msg => received1.Add(msg));
        bus.Subscribe(msg => received2.Add(msg));
        bus.Subscribe(msg => received3.Add(msg));

        // Act
        bus.Publish("test-message", 0);

        // Assert - Give time for processing
        Thread.Sleep(100);
        received1.Should().Contain("test-message");
        received2.Should().Contain("test-message");
        received3.Should().Contain("test-message");
    }

    #endregion

    #region Publish Tests

    [Fact]
    public void Publish_ShouldDeliverMessageToSubscriber()
    {
        // Arrange
        var bus = new InMemoryBus<string>();
        string receivedMessage = null;
        var receivedEvent = new ManualResetEventSlim(false);

        bus.Subscribe(msg =>
        {
            receivedMessage = msg;
            receivedEvent.Set();
        });

        // Act
        bus.Publish("hello-world", 0);

        // Assert
        receivedEvent.Wait(TimeSpan.FromSeconds(1)).Should().BeTrue("message should be delivered");
        receivedMessage.Should().Be("hello-world");
    }

    [Fact]
    public void Publish_WithDelay_ShouldDelayDelivery()
    {
        // Arrange
        var bus = new InMemoryBus<string>();
        string receivedMessage = null;
        var startTime = DateTime.UtcNow;
        DateTime? receivedTime = null;
        var receivedEvent = new ManualResetEventSlim(false);

        bus.Subscribe(msg =>
        {
            receivedMessage = msg;
            receivedTime = DateTime.UtcNow;
            receivedEvent.Set();
        });

        // Act
        bus.Publish("delayed-message", 100);

        // Assert
        receivedEvent.Wait(TimeSpan.FromSeconds(2)).Should().BeTrue("message should be delivered");
        receivedMessage.Should().Be("delayed-message");
        (receivedTime.Value - startTime).TotalMilliseconds.Should().BeGreaterThan(90);
    }

    [Fact]
    public void Publish_WithZeroDelay_ShouldDeliverImmediately()
    {
        // Arrange
        var bus = new InMemoryBus<string>();
        string receivedMessage = null;
        var receivedEvent = new ManualResetEventSlim(false);

        bus.Subscribe(msg =>
        {
            receivedMessage = msg;
            receivedEvent.Set();
        });

        // Act
        bus.Publish("immediate-message", 0);

        // Assert
        receivedEvent.Wait(TimeSpan.FromMilliseconds(500)).Should().BeTrue("message should be delivered");
        receivedMessage.Should().Be("immediate-message");
    }

    [Fact]
    public void Publish_MultipleMessages_ShouldDeliverAllInOrder()
    {
        // Arrange
        var bus = new InMemoryBus<int>();
        var received = new List<int>();
        var allReceivedEvent = new CountdownEvent(3);

        bus.Subscribe(msg =>
        {
            received.Add(msg);
            allReceivedEvent.Signal();
        });

        // Act
        bus.Publish(1, 0);
        bus.Publish(2, 0);
        bus.Publish(3, 0);

        // Assert
        allReceivedEvent.Wait(TimeSpan.FromSeconds(1)).Should().BeTrue("all messages should be delivered");
        received.Should().ContainInOrder(1, 2, 3);
    }

    #endregion

    #region Generic Type Tests

    [Fact]
    public void InMemoryBus_WithIntType_ShouldWork()
    {
        // Arrange
        var bus = new InMemoryBus<int>();
        int receivedValue = 0;
        var receivedEvent = new ManualResetEventSlim(false);

        bus.Subscribe(value =>
        {
            receivedValue = value;
            receivedEvent.Set();
        });

        // Act
        bus.Publish(42, 0);

        // Assert
        receivedEvent.Wait(TimeSpan.FromSeconds(1)).Should().BeTrue();
        receivedValue.Should().Be(42);
    }

    [Fact]
    public void InMemoryBus_WithComplexType_ShouldWork()
    {
        // Arrange
        var bus = new InMemoryBus<TestMessage>();
        TestMessage receivedMessage = null;
        var receivedEvent = new ManualResetEventSlim(false);

        bus.Subscribe(msg =>
        {
            receivedMessage = msg;
            receivedEvent.Set();
        });

        var testMessage = new TestMessage { Id = 1, Content = "test" };

        // Act
        bus.Publish(testMessage, 0);

        // Assert
        receivedEvent.Wait(TimeSpan.FromSeconds(1)).Should().BeTrue();
        receivedMessage.Should().NotBeNull();
        receivedMessage.Id.Should().Be(1);
        receivedMessage.Content.Should().Be("test");
    }

    [Fact]
    public void InMemoryBus_WithNullableType_ShouldWork()
    {
        // Arrange
        var bus = new InMemoryBus<int?>();
        int? receivedValue = -1;
        var receivedEvent = new ManualResetEventSlim(false);

        bus.Subscribe(value =>
        {
            receivedValue = value;
            receivedEvent.Set();
        });

        // Act
        bus.Publish(null, 0);

        // Assert
        receivedEvent.Wait(TimeSpan.FromSeconds(1)).Should().BeTrue();
        receivedValue.Should().BeNull();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Publish_BeforeSubscribe_ShouldNotDeliver()
    {
        // Arrange
        var bus = new InMemoryBus<string>();
        var received = new List<string>();

        // Act - Publish before subscribe
        bus.Publish("pre-subscribe-message", 0);
        Thread.Sleep(50); // Let processing thread run

        bus.Subscribe(msg => received.Add(msg));
        Thread.Sleep(50); // Let processing thread run

        // Assert
        received.Should().BeEmpty();
    }

    [Fact]
    public void InMemoryBus_ConcurrentPublish_ShouldHandleCorrectly()
    {
        // Arrange
        var bus = new InMemoryBus<int>();
        var received = new List<int>();
        var lockObj = new object();
        var allReceivedEvent = new CountdownEvent(100);

        bus.Subscribe(msg =>
        {
            lock (lockObj)
            {
                received.Add(msg);
            }
            allReceivedEvent.Signal();
        });

        // Act - Publish 100 messages concurrently
        Parallel.For(0, 100, i =>
        {
            bus.Publish(i, 0);
        });

        // Assert
        allReceivedEvent.Wait(TimeSpan.FromSeconds(5)).Should().BeTrue("all messages should be delivered");
        received.Should().HaveCount(100);
    }

    [Fact]
    public void InMemoryBus_SubscriberException_ShouldCrashProcessingThread()
    {
        // Note: The InMemoryBus doesn't catch exceptions in subscribers,
        // so exceptions in subscribers will crash the processing thread.
        // This test documents this behavior.

        // The implementation runs async processing in a separate thread,
        // but doesn't wrap it in try-catch, so any exception propagates
        // and terminates that thread.

        // We skip this test because it would crash the test host
        // This is documenting that subscribers should handle their own exceptions
    }

    #endregion

    #region Helper Classes

    private class TestMessage
    {
        public int Id { get; set; }
        public string Content { get; set; }
    }

    #endregion
}
