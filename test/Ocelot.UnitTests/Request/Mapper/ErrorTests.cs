using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Request.Mapper;
using Xunit;

namespace Ocelot.UnitTests.Request.Mapper;

public class UnmappableRequestErrorTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithException_ShouldCreateError()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception message");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldSetMessage()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception message");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Message.Should().Contain("Test exception message");
        error.Message.Should().Contain("Error when parsing incoming request");
    }

    [Fact]
    public void Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnmappableRequestError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void Constructor_WithDifferentExceptionTypes_ShouldIncludeExceptionMessage()
    {
        // Arrange & Act
        var nullRefError = new UnmappableRequestError(new NullReferenceException("Null reference"));
        var argError = new UnmappableRequestError(new ArgumentException("Argument error"));
        var formatError = new UnmappableRequestError(new FormatException("Format error"));

        // Assert
        nullRefError.Message.Should().Contain("Null reference");
        argError.Message.Should().Contain("Argument error");
        formatError.Message.Should().Contain("Format error");
    }

    [Fact]
    public void Constructor_WithNestedExceptionMessage_ShouldIncludeMessage()
    {
        // Arrange
        var innerException = new Exception("Inner exception");
        var exception = new InvalidOperationException("Outer exception", innerException);

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Message.Should().Contain("Outer exception");
    }

    [Fact]
    public void Error_ShouldInheritFromErrorBase()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    #endregion
}

public class PayloadTooLargeErrorTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithException_ShouldCreateError()
    {
        // Arrange
        var exception = new Exception("Payload too large");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldSetMessage()
    {
        // Arrange
        var exception = new Exception("Request body exceeds maximum size");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Message.Should().Be("Request body exceeds maximum size");
    }

    [Fact]
    public void Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.PayloadTooLargeError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCode413()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(413);
    }

    [Fact]
    public void Error_ShouldInheritFromErrorBase()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    [Fact]
    public void Constructor_WithCustomExceptionMessage_ShouldUseExceptionMessage()
    {
        // Arrange
        var exception = new Exception("Custom payload error message for testing");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Message.Should().Be("Custom payload error message for testing");
    }

    #endregion
}
