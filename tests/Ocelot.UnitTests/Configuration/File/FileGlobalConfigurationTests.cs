using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalConfigurationTests
{
    [Fact]
    public void Constructor_ShouldInitializeAuthenticationOptions()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.AuthenticationOptions.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldInitializeDownstreamHeaderTransform()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.DownstreamHeaderTransform.Should().NotBeNull();
        sut.DownstreamHeaderTransform.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeHttpHandlerOptions()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.HttpHandlerOptions.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldInitializeMetadataOptions()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.MetadataOptions.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldInitializeSecurityOptions()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.SecurityOptions.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldInitializeServiceDiscoveryProvider()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.ServiceDiscoveryProvider.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldInitializeUpstreamHeaderTransform()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.UpstreamHeaderTransform.Should().NotBeNull();
        sut.UpstreamHeaderTransform.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldSetBaseUrlToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.BaseUrl.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetCacheOptionsToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.CacheOptions.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetLoadBalancerOptionsToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.LoadBalancerOptions.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetQoSOptionsToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.QoSOptions.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetRateLimitOptionsToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.RateLimitOptions.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetMetadataToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.Metadata.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetTimeoutToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.Timeout.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetDownstreamHttpVersionToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.DownstreamHttpVersion.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetDownstreamHttpVersionPolicyToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.DownstreamHttpVersionPolicy.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetDownstreamSchemeToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.DownstreamScheme.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetRequestIdKeyToNull()
    {
        // Act
        var sut = new FileGlobalConfiguration();

        // Assert
        sut.RequestIdKey.Should().BeNull();
    }

    [Fact]
    public void BaseUrl_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.BaseUrl = "http://localhost:5000";

        // Assert
        sut.BaseUrl.Should().Be("http://localhost:5000");
    }

    [Fact]
    public void DownstreamScheme_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.DownstreamScheme = "https";

        // Assert
        sut.DownstreamScheme.Should().Be("https");
    }

    [Fact]
    public void DownstreamHttpVersion_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.DownstreamHttpVersion = "2.0";

        // Assert
        sut.DownstreamHttpVersion.Should().Be("2.0");
    }

    [Fact]
    public void DownstreamHttpVersionPolicy_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.DownstreamHttpVersionPolicy = "RequestVersionOrHigher";

        // Assert
        sut.DownstreamHttpVersionPolicy.Should().Be("RequestVersionOrHigher");
    }

    [Fact]
    public void RequestIdKey_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.RequestIdKey = "X-Request-Id";

        // Assert
        sut.RequestIdKey.Should().Be("X-Request-Id");
    }

    [Fact]
    public void Timeout_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.Timeout = 30;

        // Assert
        sut.Timeout.Should().Be(30);
    }

    [Fact]
    public void AuthenticationOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var authOptions = new FileGlobalAuthenticationOptions("Bearer");

        // Act
        sut.AuthenticationOptions = authOptions;

        // Assert
        sut.AuthenticationOptions.Should().BeSameAs(authOptions);
    }

    [Fact]
    public void CacheOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var cacheOptions = new FileGlobalCacheOptions(60);

        // Act
        sut.CacheOptions = cacheOptions;

        // Assert
        sut.CacheOptions.Should().BeSameAs(cacheOptions);
    }

    [Fact]
    public void HttpHandlerOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var handlerOptions = new FileGlobalHttpHandlerOptions();

        // Act
        sut.HttpHandlerOptions = handlerOptions;

        // Assert
        sut.HttpHandlerOptions.Should().BeSameAs(handlerOptions);
    }

    [Fact]
    public void LoadBalancerOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var lbOptions = new FileGlobalLoadBalancerOptions("RoundRobin");

        // Act
        sut.LoadBalancerOptions = lbOptions;

        // Assert
        sut.LoadBalancerOptions.Should().BeSameAs(lbOptions);
    }

    [Fact]
    public void QoSOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var qosOptions = new FileGlobalQoSOptions();

        // Act
        sut.QoSOptions = qosOptions;

        // Assert
        sut.QoSOptions.Should().BeSameAs(qosOptions);
    }

    [Fact]
    public void RateLimitOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var rateLimitOptions = new FileGlobalRateLimitByHeaderRule();

        // Act
        sut.RateLimitOptions = rateLimitOptions;

        // Assert
        sut.RateLimitOptions.Should().BeSameAs(rateLimitOptions);
    }

    [Fact]
    public void SecurityOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var securityOptions = new FileSecurityOptions("192.168.1.1");

        // Act
        sut.SecurityOptions = securityOptions;

        // Assert
        sut.SecurityOptions.Should().BeSameAs(securityOptions);
    }

    [Fact]
    public void ServiceDiscoveryProvider_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var sdProvider = new FileServiceDiscoveryProvider { Type = "Consul" };

        // Act
        sut.ServiceDiscoveryProvider = sdProvider;

        // Assert
        sut.ServiceDiscoveryProvider.Should().BeSameAs(sdProvider);
    }

    [Fact]
    public void MetadataOptions_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var metadataOptions = new FileMetadataOptions();

        // Act
        sut.MetadataOptions = metadataOptions;

        // Assert
        sut.MetadataOptions.Should().BeSameAs(metadataOptions);
    }

    [Fact]
    public void Metadata_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();
        var metadata = new Dictionary<string, string> { { "key", "value" } };

        // Act
        sut.Metadata = metadata;

        // Assert
        sut.Metadata.Should().ContainKey("key");
    }

    [Fact]
    public void DownstreamHeaderTransform_ShouldSupportAddingItems()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.DownstreamHeaderTransform["X-Custom-Header"] = "{BaseUrl}";

        // Assert
        sut.DownstreamHeaderTransform.Should().ContainKey("X-Custom-Header");
        sut.DownstreamHeaderTransform["X-Custom-Header"].Should().Be("{BaseUrl}");
    }

    [Fact]
    public void UpstreamHeaderTransform_ShouldSupportAddingItems()
    {
        // Arrange
        var sut = new FileGlobalConfiguration();

        // Act
        sut.UpstreamHeaderTransform["Authorization"] = "Bearer {token}";

        // Assert
        sut.UpstreamHeaderTransform.Should().ContainKey("Authorization");
        sut.UpstreamHeaderTransform["Authorization"].Should().Be("Bearer {token}");
    }
}
