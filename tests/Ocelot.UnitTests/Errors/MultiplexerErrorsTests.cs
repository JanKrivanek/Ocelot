using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Multiplexer;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="CouldNotFindAggregatorError"/> class from the Multiplexer namespace.
/// </summary>
public class MultiplexerErrorsTests
{
    [Fact]
    public void CouldNotFindAggregatorError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("CustomAggregator");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CouldNotFindAggregatorError);
    }

    [Fact]
    public void CouldNotFindAggregatorError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("CustomAggregator");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void CouldNotFindAggregatorError_Constructor_ShouldSetMessageWithAggregatorName()
    {
        // Arrange
        const string aggregatorName = "UserOrdersAggregator";

        // Act
        var error = new CouldNotFindAggregatorError(aggregatorName);

        // Assert
        error.Message.Should().Contain(aggregatorName);
        error.Message.Should().Be($"Could not find Aggregator: {aggregatorName}");
    }

    [Theory]
    [InlineData("SimpleAggregator")]
    [InlineData("ComplexDataAggregator")]
    [InlineData("Aggregator.With.Dots")]
    public void CouldNotFindAggregatorError_WithDifferentAggregatorNames_ShouldSetMessageCorrectly(string aggregatorName)
    {
        // Act
        var error = new CouldNotFindAggregatorError(aggregatorName);

        // Assert
        error.Message.Should().Contain(aggregatorName);
    }

    [Fact]
    public void CouldNotFindAggregatorError_WithEmptyAggregatorName_ShouldSetMessageCorrectly()
    {
        // Act
        var error = new CouldNotFindAggregatorError(string.Empty);

        // Assert
        error.Message.Should().Be("Could not find Aggregator: ");
    }

    [Fact]
    public void CouldNotFindAggregatorError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CouldNotFindAggregatorError("TestAggregator");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.CouldNotFindAggregatorError.ToString());
        result.Should().Contain("TestAggregator");
    }

    [Fact]
    public void CouldNotFindAggregatorError_MessageFormat_ShouldStartWithCouldNotFind()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("AnyAggregator");

        // Assert
        error.Message.Should().StartWith("Could not find Aggregator:");
    }
}
