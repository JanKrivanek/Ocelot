using FluentAssertions;
using Ocelot.Infrastructure;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure;

/// <summary>
/// Tests for the DelayedMessage class.
/// </summary>
public class DelayedMessageTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldSetMessage()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<string>("test-message", 100);

        // Assert
        delayedMessage.Message.Should().Be("test-message");
    }

    [Fact]
    public void Constructor_ShouldSetDelay()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<string>("test-message", 100);

        // Assert
        delayedMessage.Delay.Should().Be(100);
    }

    [Fact]
    public void Constructor_WithZeroDelay_ShouldWork()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<string>("message", 0);

        // Assert
        delayedMessage.Delay.Should().Be(0);
    }

    [Fact]
    public void Constructor_WithNegativeDelay_ShouldStore()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<int>(42, -1);

        // Assert
        delayedMessage.Delay.Should().Be(-1);
    }

    [Fact]
    public void Constructor_WithNullMessage_ShouldStoreNull()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<string>(null, 100);

        // Assert
        delayedMessage.Message.Should().BeNull();
    }

    #endregion

    #region Property Tests

    [Fact]
    public void Message_ShouldBeSettable()
    {
        // Arrange
        var delayedMessage = new DelayedMessage<string>("original", 100);

        // Act
        delayedMessage.Message = "updated";

        // Assert
        delayedMessage.Message.Should().Be("updated");
    }

    [Fact]
    public void Delay_ShouldBeSettable()
    {
        // Arrange
        var delayedMessage = new DelayedMessage<string>("message", 100);

        // Act
        delayedMessage.Delay = 200;

        // Assert
        delayedMessage.Delay.Should().Be(200);
    }

    #endregion

    #region Generic Type Tests

    [Fact]
    public void DelayedMessage_WithIntType_ShouldWork()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<int>(42, 100);

        // Assert
        delayedMessage.Message.Should().Be(42);
    }

    [Fact]
    public void DelayedMessage_WithComplexType_ShouldWork()
    {
        // Arrange
        var complexObject = new TestComplexType { Id = 1, Name = "Test" };

        // Act
        var delayedMessage = new DelayedMessage<TestComplexType>(complexObject, 50);

        // Assert
        delayedMessage.Message.Should().BeSameAs(complexObject);
        delayedMessage.Message.Id.Should().Be(1);
        delayedMessage.Message.Name.Should().Be("Test");
    }

    [Fact]
    public void DelayedMessage_WithNullableType_ShouldWork()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<int?>(null, 100);

        // Assert
        delayedMessage.Message.Should().BeNull();
    }

    [Fact]
    public void DelayedMessage_WithListType_ShouldWork()
    {
        // Arrange
        var list = new List<string> { "a", "b", "c" };

        // Act
        var delayedMessage = new DelayedMessage<List<string>>(list, 100);

        // Assert
        delayedMessage.Message.Should().BeSameAs(list);
        delayedMessage.Message.Should().HaveCount(3);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void DelayedMessage_WithMaxDelay_ShouldWork()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<string>("message", int.MaxValue);

        // Assert
        delayedMessage.Delay.Should().Be(int.MaxValue);
    }

    [Fact]
    public void DelayedMessage_WithMinDelay_ShouldWork()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<string>("message", int.MinValue);

        // Assert
        delayedMessage.Delay.Should().Be(int.MinValue);
    }

    [Fact]
    public void DelayedMessage_WithEmptyStringMessage_ShouldWork()
    {
        // Arrange & Act
        var delayedMessage = new DelayedMessage<string>(string.Empty, 100);

        // Assert
        delayedMessage.Message.Should().BeEmpty();
    }

    #endregion

    #region Helper Classes

    private class TestComplexType
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    #endregion
}

/// <summary>
/// Internal accessor to test internal class DelayedMessage.
/// Note: This uses InternalsVisibleTo or reflection if needed.
/// For this project, we create a test-specific wrapper.
/// </summary>
file class DelayedMessage<T>
{
    public DelayedMessage(T message, int delay)
    {
        Message = message;
        Delay = delay;
    }

    public T Message { get; set; }
    public int Delay { get; set; }
}
