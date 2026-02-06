using FluentAssertions;
using Ocelot.Errors;
using Ocelot.ServiceDiscovery;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="UnableToFindServiceDiscoveryProviderError"/> class from the ServiceDiscovery namespace.
/// </summary>
public class ServiceDiscoveryErrorsTests
{
    [Fact]
    public void UnableToFindServiceDiscoveryProviderError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnableToFindServiceDiscoveryProviderError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnableToFindServiceDiscoveryProviderError);
    }

    [Fact]
    public void UnableToFindServiceDiscoveryProviderError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new UnableToFindServiceDiscoveryProviderError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void UnableToFindServiceDiscoveryProviderError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Unable to find service discovery provider 'Consul'";

        // Act
        var error = new UnableToFindServiceDiscoveryProviderError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void UnableToFindServiceDiscoveryProviderError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new UnableToFindServiceDiscoveryProviderError("Provider not found");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.UnableToFindServiceDiscoveryProviderError}: Provider not found");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Unable to find Consul provider")]
    [InlineData("Eureka service discovery provider not configured")]
    [InlineData("Kubernetes service discovery not available")]
    public void UnableToFindServiceDiscoveryProviderError_WithVariousMessages_ShouldSetMessageCorrectly(string message)
    {
        // Act
        var error = new UnableToFindServiceDiscoveryProviderError(message);

        // Assert
        error.Message.Should().Be(message);
        error.Code.Should().Be(OcelotErrorCode.UnableToFindServiceDiscoveryProviderError);
        error.HttpStatusCode.Should().Be(404);
    }
}
