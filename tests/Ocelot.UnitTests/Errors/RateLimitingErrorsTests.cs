using FluentAssertions;
using Ocelot.Errors;
using Ocelot.RateLimiting;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="QuotaExceededError"/> class from the RateLimiting namespace.
/// </summary>
public class RateLimitingErrorsTests
{
    [Fact]
    public void QuotaExceededError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new QuotaExceededError("test message", 429);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.QuotaExceededError);
    }

    [Fact]
    public void QuotaExceededError_Constructor_ShouldSetCustomHttpStatusCode()
    {
        // Arrange
        const int expectedStatusCode = 429; // Too Many Requests

        // Act
        var error = new QuotaExceededError("test message", expectedStatusCode);

        // Assert
        error.HttpStatusCode.Should().Be(expectedStatusCode);
    }

    [Fact]
    public void QuotaExceededError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "API quota exceeded for client 'user-123'";

        // Act
        var error = new QuotaExceededError(expectedMessage, 429);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void QuotaExceededError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new QuotaExceededError("Rate limit exceeded", 429);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.QuotaExceededError}: Rate limit exceeded");
    }

    [Theory]
    [InlineData(429)] // Too Many Requests (standard)
    [InlineData(503)] // Service Unavailable
    [InlineData(403)] // Forbidden
    [InlineData(509)] // Bandwidth Limit Exceeded (non-standard)
    public void QuotaExceededError_WithDifferentStatusCodes_ShouldSetStatusCodeCorrectly(int statusCode)
    {
        // Act
        var error = new QuotaExceededError("Quota exceeded", statusCode);

        // Assert
        error.HttpStatusCode.Should().Be(statusCode);
        error.Code.Should().Be(OcelotErrorCode.QuotaExceededError);
    }

    [Theory]
    [InlineData("Rate limit exceeded")]
    [InlineData("Request quota exhausted, retry after 60 seconds")]
    [InlineData("")]
    [InlineData("Too many requests from IP 192.168.1.1")]
    public void QuotaExceededError_WithVariousMessages_ShouldSetMessageCorrectly(string message)
    {
        // Act
        var error = new QuotaExceededError(message, 429);

        // Assert
        error.Message.Should().Be(message);
    }

    [Fact]
    public void QuotaExceededError_WithZeroStatusCode_ShouldSetStatusCodeToZero()
    {
        // Act
        var error = new QuotaExceededError("test", 0);

        // Assert
        error.HttpStatusCode.Should().Be(0);
    }

    [Fact]
    public void QuotaExceededError_WithNegativeStatusCode_ShouldSetStatusCodeToNegative()
    {
        // Act
        var error = new QuotaExceededError("test", -1);

        // Assert
        error.HttpStatusCode.Should().Be(-1);
    }
}
