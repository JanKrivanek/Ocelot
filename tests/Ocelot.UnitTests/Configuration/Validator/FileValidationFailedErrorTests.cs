using FluentAssertions;
using Ocelot.Configuration.Validator;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class FileValidationFailedErrorTests
{
    [Fact]
    public void Constructor_ShouldSetMessage()
    {
        // Arrange
        var expectedMessage = "Test validation error message";

        // Act
        var error = new FileValidationFailedError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void Constructor_ShouldSetErrorCode()
    {
        // Arrange
        var message = "Test message";

        // Act
        var error = new FileValidationFailedError(message);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.FileValidationFailedError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCode()
    {
        // Arrange
        var message = "Test message";

        // Act
        var error = new FileValidationFailedError(message);

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void Constructor_WithEmptyMessage_ShouldAllowEmptyMessage()
    {
        // Arrange & Act
        var error = new FileValidationFailedError(string.Empty);

        // Assert
        error.Message.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithNullMessage_ShouldAllowNullMessage()
    {
        // Arrange & Act
        var error = new FileValidationFailedError(null);

        // Assert
        error.Message.Should().BeNull();
    }

    [Fact]
    public void ToString_ShouldIncludeCodeAndMessage()
    {
        // Arrange
        var message = "Configuration validation failed";
        var error = new FileValidationFailedError(message);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Contain(message);
        result.Should().Contain(OcelotErrorCode.FileValidationFailedError.ToString());
    }

    [Fact]
    public void ShouldBeError()
    {
        // Arrange & Act
        var error = new FileValidationFailedError("Test");

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    [Theory]
    [InlineData("DownstreamPathTemplate cannot be empty")]
    [InlineData("Route /api/values has duplicate")]
    [InlineData("Unable to start Ocelot because either a Route or GlobalConfiguration are using ServiceDiscoveryOptions")]
    public void Constructor_WithVariousValidationMessages_ShouldSetMessageCorrectly(string validationMessage)
    {
        // Arrange & Act
        var error = new FileValidationFailedError(validationMessage);

        // Assert
        error.Message.Should().Be(validationMessage);
        error.Code.Should().Be(OcelotErrorCode.FileValidationFailedError);
    }
}
