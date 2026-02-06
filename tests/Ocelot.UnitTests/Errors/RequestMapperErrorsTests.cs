using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Request.Mapper;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for Request Mapper error classes: PayloadTooLargeError and UnmappableRequestError.
/// </summary>
public class RequestMapperErrorsTests
{
    #region PayloadTooLargeError Tests

    [Fact]
    public void PayloadTooLargeError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new InvalidOperationException("Payload too large");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.PayloadTooLargeError);
    }

    [Fact]
    public void PayloadTooLargeError_Constructor_ShouldSetHttpStatusCode413RequestEntityTooLarge()
    {
        // Arrange
        var exception = new InvalidOperationException("Payload too large");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.HttpStatusCode.Should().Be((int)HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public void PayloadTooLargeError_Constructor_ShouldSetMessageFromExceptionMessage()
    {
        // Arrange
        const string expectedMessage = "Request body too large. Maximum allowed is 10MB.";
        var exception = new InvalidOperationException(expectedMessage);

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void PayloadTooLargeError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var exception = new InvalidOperationException("Body exceeds limit");
        var error = new PayloadTooLargeError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.PayloadTooLargeError}: Body exceeds limit");
    }

    [Fact]
    public void PayloadTooLargeError_HttpStatusCode_ShouldBe413()
    {
        // Arrange
        var exception = new InvalidOperationException("Too large");

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(413);
    }

    [Theory]
    [InlineData("Request entity too large")]
    [InlineData("Content length exceeded")]
    [InlineData("")]
    public void PayloadTooLargeError_WithVariousExceptionMessages_ShouldSetMessageCorrectly(string exceptionMessage)
    {
        // Arrange
        var exception = new InvalidOperationException(exceptionMessage);

        // Act
        var error = new PayloadTooLargeError(exception);

        // Assert
        error.Message.Should().Be(exceptionMessage);
    }

    #endregion

    #region UnmappableRequestError Tests

    [Fact]
    public void UnmappableRequestError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnmappableRequestError);
    }

    [Fact]
    public void UnmappableRequestError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void UnmappableRequestError_Constructor_ShouldSetMessageContainingExceptionDetails()
    {
        // Arrange
        var exception = new InvalidOperationException("Invalid request format");

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Message.Should().StartWith("Error when parsing incoming request, exception:");
        error.Message.Should().Contain("Invalid request format");
    }

    [Fact]
    public void UnmappableRequestError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var exception = new ArgumentException("Bad argument");
        var error = new UnmappableRequestError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.UnmappableRequestError.ToString());
        result.Should().Contain("Error when parsing incoming request");
    }

    [Fact]
    public void UnmappableRequestError_WithExceptionWithStackTrace_ShouldIncludeExceptionInMessage()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new InvalidOperationException("Test with stack trace");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var error = new UnmappableRequestError(exception);

        // Assert
        error.Message.Should().Contain("Test with stack trace");
    }

    #endregion
}
