using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Multiplexer;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

public class CouldNotFindAggregatorErrorTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithAggregatorName_ShouldCreateError()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("TestAggregator");

        // Assert
        error.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("TestAggregator");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CouldNotFindAggregatorError);
    }

    [Fact]
    public void Constructor_ShouldSetCorrectHttpStatusCode()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("TestAggregator");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void Constructor_ShouldContainAggregatorNameInMessage()
    {
        // Arrange
        var aggregatorName = "MyCustomAggregator";

        // Act
        var error = new CouldNotFindAggregatorError(aggregatorName);

        // Assert
        error.Message.Should().Contain(aggregatorName);
    }

    [Fact]
    public void Constructor_MessageShouldBeDescriptive()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("TestAggregator");

        // Assert
        error.Message.Should().Contain("Could not find Aggregator");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithEmptyAggregatorName_ShouldCreateError()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError(string.Empty);

        // Assert
        error.Should().NotBeNull();
        error.Message.Should().Contain("Could not find Aggregator");
    }

    [Fact]
    public void Constructor_WithNullAggregatorName_ShouldCreateError()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError(null);

        // Assert
        error.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithSpecialCharactersInName_ShouldPreserve()
    {
        // Arrange
        var aggregatorName = "Test-Aggregator_V2.0";

        // Act
        var error = new CouldNotFindAggregatorError(aggregatorName);

        // Assert
        error.Message.Should().Contain(aggregatorName);
    }

    [Fact]
    public void Constructor_WithUnicodeCharactersInName_ShouldPreserve()
    {
        // Arrange
        var aggregatorName = "Aggregator_聚合器";

        // Act
        var error = new CouldNotFindAggregatorError(aggregatorName);

        // Assert
        error.Message.Should().Contain(aggregatorName);
    }

    [Fact]
    public void Constructor_WithWhitespaceInName_ShouldPreserve()
    {
        // Arrange
        var aggregatorName = "   SpacedAggregator   ";

        // Act
        var error = new CouldNotFindAggregatorError(aggregatorName);

        // Assert
        error.Message.Should().Contain(aggregatorName);
    }

    #endregion

    #region Inheritance Tests

    [Fact]
    public void Error_ShouldInheritFromErrorBase()
    {
        // Arrange & Act
        var error = new CouldNotFindAggregatorError("Test");

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    [Fact]
    public void Error_ShouldBeUsableInErrorCollections()
    {
        // Arrange
        var error = new CouldNotFindAggregatorError("Test");
        var errors = new List<Error>();

        // Act
        errors.Add(error);

        // Assert
        errors.Should().ContainSingle();
        errors[0].Should().BeOfType<CouldNotFindAggregatorError>();
    }

    #endregion
}
