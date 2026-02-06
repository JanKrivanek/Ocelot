using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Errors;
using Ocelot.QualityOfService;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="UnableToFindQoSProviderError"/> class from the QualityOfService namespace.
/// </summary>
public class QualityOfServiceErrorsTests
{
    [Fact]
    public void UnableToFindQoSProviderError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnableToFindQoSProviderError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnableToFindQoSProviderError);
    }

    [Fact]
    public void UnableToFindQoSProviderError_Constructor_ShouldSetHttpStatusCode404NotFound()
    {
        // Arrange & Act
        var error = new UnableToFindQoSProviderError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void UnableToFindQoSProviderError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Unable to find QoS provider for route '/api/products'";

        // Act
        var error = new UnableToFindQoSProviderError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void UnableToFindQoSProviderError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new UnableToFindQoSProviderError("QoS provider not found");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.UnableToFindQoSProviderError}: QoS provider not found");
    }

    [Theory]
    [InlineData("")]
    [InlineData("No Polly provider configured")]
    [InlineData("Unable to find provider for circuit breaker")]
    public void UnableToFindQoSProviderError_WithVariousMessages_ShouldSetMessageCorrectly(string message)
    {
        // Act
        var error = new UnableToFindQoSProviderError(message);

        // Assert
        error.Message.Should().Be(message);
        error.Code.Should().Be(OcelotErrorCode.UnableToFindQoSProviderError);
        error.HttpStatusCode.Should().Be(StatusCodes.Status404NotFound);
    }
}
