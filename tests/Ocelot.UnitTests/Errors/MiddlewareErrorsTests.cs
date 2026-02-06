using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Middleware;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="UnauthenticatedError"/> class from the Middleware namespace.
/// </summary>
public class MiddlewareErrorsTests
{
    [Fact]
    public void UnauthenticatedError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnauthenticatedError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnauthenticatedError);
    }

    [Fact]
    public void UnauthenticatedError_Constructor_ShouldSetHttpStatusCode401()
    {
        // Arrange & Act
        var error = new UnauthenticatedError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(401);
    }

    [Fact]
    public void UnauthenticatedError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "User is not authenticated";

        // Act
        var error = new UnauthenticatedError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void UnauthenticatedError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new UnauthenticatedError("Authentication failed");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.UnauthenticatedError}: Authentication failed");
    }

    [Theory]
    [InlineData("")]
    [InlineData("No authentication header")]
    [InlineData("Invalid bearer token")]
    [InlineData("Token has expired")]
    public void UnauthenticatedError_WithVariousMessages_ShouldSetMessageCorrectly(string message)
    {
        // Act
        var error = new UnauthenticatedError(message);

        // Assert
        error.Message.Should().Be(message);
        error.Code.Should().Be(OcelotErrorCode.UnauthenticatedError);
        error.HttpStatusCode.Should().Be(401);
    }
}
