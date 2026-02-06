using FluentAssertions;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class KubeRegistryConfigurationTests
{
    #region Property Tests

    [Fact]
    public void KubeNamespace_SetAndGet_ShouldReturnCorrectValue()
    {
        // Arrange
        var config = new KubeRegistryConfiguration();

        // Act
        config.KubeNamespace = "custom-namespace";

        // Assert
        config.KubeNamespace.Should().Be("custom-namespace");
    }

    [Fact]
    public void KeyOfServiceInK8s_SetAndGet_ShouldReturnCorrectValue()
    {
        // Arrange
        var config = new KubeRegistryConfiguration();

        // Act
        config.KeyOfServiceInK8s = "my-service";

        // Assert
        config.KeyOfServiceInK8s.Should().Be("my-service");
    }

    [Fact]
    public void Scheme_SetAndGet_ShouldReturnCorrectValue()
    {
        // Arrange
        var config = new KubeRegistryConfiguration();

        // Act
        config.Scheme = "https";

        // Assert
        config.Scheme.Should().Be("https");
    }

    [Fact]
    public void DefaultValues_ShouldBeNull()
    {
        // Arrange & Act
        var config = new KubeRegistryConfiguration();

        // Assert
        config.KubeNamespace.Should().BeNull();
        config.KeyOfServiceInK8s.Should().BeNull();
        config.Scheme.Should().BeNull();
    }

    [Theory]
    [InlineData("default")]
    [InlineData("kube-system")]
    [InlineData("production")]
    [InlineData("staging")]
    public void KubeNamespace_WithVariousValues_ShouldAcceptAll(string @namespace)
    {
        // Arrange
        var config = new KubeRegistryConfiguration();

        // Act
        config.KubeNamespace = @namespace;

        // Assert
        config.KubeNamespace.Should().Be(@namespace);
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    [InlineData("grpc")]
    [InlineData("ws")]
    [InlineData("wss")]
    public void Scheme_WithVariousValues_ShouldAcceptAll(string scheme)
    {
        // Arrange
        var config = new KubeRegistryConfiguration();

        // Act
        config.Scheme = scheme;

        // Assert
        config.Scheme.Should().Be(scheme);
    }

    [Theory]
    [InlineData("my-service")]
    [InlineData("api-gateway")]
    [InlineData("web-frontend")]
    [InlineData("backend-service")]
    public void KeyOfServiceInK8s_WithVariousValues_ShouldAcceptAll(string serviceKey)
    {
        // Arrange
        var config = new KubeRegistryConfiguration();

        // Act
        config.KeyOfServiceInK8s = serviceKey;

        // Assert
        config.KeyOfServiceInK8s.Should().Be(serviceKey);
    }

    [Fact]
    public void AllProperties_SetTogether_ShouldRetainValues()
    {
        // Arrange & Act
        var config = new KubeRegistryConfiguration
        {
            KubeNamespace = "production",
            KeyOfServiceInK8s = "api-service",
            Scheme = "https",
        };

        // Assert
        config.KubeNamespace.Should().Be("production");
        config.KeyOfServiceInK8s.Should().Be("api-service");
        config.Scheme.Should().Be("https");
    }

    #endregion
}
