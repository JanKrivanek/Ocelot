using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="RequestTimedOutError"/> class.
/// </summary>
public class RequestTimedOutErrorTests
{
    [Fact]
    public void Constructor_WhenCalled_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new TimeoutException("Request timed out");

        // Act
        var error = new RequestTimedOutError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.RequestTimedOutError);
    }

    [Fact]
    public void Constructor_WhenCalled_ShouldSetHttpStatusCode503ServiceUnavailable()
    {
        // Arrange
        var exception = new TimeoutException("Request timed out");

        // Act
        var error = new RequestTimedOutError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    [Fact]
    public void Constructor_WhenCalled_ShouldSetMessageContainingExceptionDetails()
    {
        // Arrange
        var exception = new TimeoutException("Request timed out after 30 seconds");

        // Act
        var error = new RequestTimedOutError(exception);

        // Assert
        error.Message.Should().StartWith("Timeout making http request, exception:");
        error.Message.Should().Contain("Request timed out after 30 seconds");
    }

    [Fact]
    public void ToString_WhenCalled_ShouldReturnFormattedMessage()
    {
        // Arrange
        var exception = new TimeoutException("Test timeout");
        var error = new RequestTimedOutError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Contain(OcelotErrorCode.RequestTimedOutError.ToString());
        result.Should().Contain("Timeout making http request");
    }

    [Fact]
    public void Constructor_WithNestedExceptionMessage_ShouldCaptureFullExceptionInfo()
    {
        // Arrange
        var innerException = new InvalidOperationException("Inner error");
        var exception = new TimeoutException("Outer timeout", innerException);

        // Act
        var error = new RequestTimedOutError(exception);

        // Assert
        error.Message.Should().Contain("Outer timeout");
    }

    [Fact]
    public void Constructor_WithExceptionWithStackTrace_ShouldIncludeExceptionInMessage()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new TimeoutException("Test exception with stack trace");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var error = new RequestTimedOutError(exception);

        // Assert
        error.Message.Should().Contain("Test exception with stack trace");
    }
}
