using FluentAssertions;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class ConsulRegistryConfigurationTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldInitializeAllProperties()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "https",
            "consul-server",
            9500,
            "my-service",
            "my-token");

        // Assert
        config.Scheme.Should().Be("https");
        config.Host.Should().Be("consul-server");
        config.Port.Should().Be(9500);
        config.KeyOfServiceInConsul.Should().Be("my-service");
        config.Token.Should().Be("my-token");
    }

    [Fact]
    public void Constructor_WithEmptyHost_ShouldDefaultToLocalhost()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "http",
            string.Empty,
            8500,
            "service",
            null);

        // Assert
        config.Host.Should().Be("localhost");
    }

    [Fact]
    public void Constructor_WithNullHost_ShouldDefaultToLocalhost()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "http",
            null,
            8500,
            "service",
            null);

        // Assert
        config.Host.Should().Be("localhost");
    }

    [Fact]
    public void Constructor_WithZeroPort_ShouldDefaultToDefaultHttpPort()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "http",
            "localhost",
            0,
            "service",
            null);

        // Assert
        config.Port.Should().Be(ConsulRegistryConfiguration.DefaultHttpPort);
    }

    [Fact]
    public void Constructor_WithNegativePort_ShouldDefaultToDefaultHttpPort()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "http",
            "localhost",
            -1,
            "service",
            null);

        // Assert
        config.Port.Should().Be(ConsulRegistryConfiguration.DefaultHttpPort);
    }

    [Fact]
    public void Constructor_WithEmptyScheme_ShouldDefaultToHttp()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            string.Empty,
            "localhost",
            8500,
            "service",
            null);

        // Assert
        config.Scheme.Should().Be("http");
    }

    [Fact]
    public void Constructor_WithNullScheme_ShouldDefaultToHttp()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            null,
            "localhost",
            8500,
            "service",
            null);

        // Assert
        config.Scheme.Should().Be("http");
    }

    [Fact]
    public void Constructor_WithNullToken_ShouldAllowNullToken()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "http",
            "localhost",
            8500,
            "service",
            null);

        // Assert
        config.Token.Should().BeNull();
    }

    #endregion

    #region DefaultHttpPort Constant Tests

    [Fact]
    public void DefaultHttpPort_ShouldBe8500()
    {
        // Arrange & Act & Assert
        ConsulRegistryConfiguration.DefaultHttpPort.Should().Be(8500);
    }

    #endregion

    #region Property Tests

    [Fact]
    public void KeyOfServiceInConsul_ShouldBeSetCorrectly()
    {
        // Arrange
        var config = new ConsulRegistryConfiguration(
            "http",
            "localhost",
            8500,
            "test-service-key",
            null);

        // Act & Assert
        config.KeyOfServiceInConsul.Should().Be("test-service-key");
    }

    [Fact]
    public void Properties_ShouldBeReadOnly()
    {
        // Arrange
        var config = new ConsulRegistryConfiguration(
            "https",
            "myhost",
            9000,
            "myservice",
            "mytoken");

        // Assert - Properties are set only through constructor
        config.Scheme.Should().Be("https");
        config.Host.Should().Be("myhost");
        config.Port.Should().Be(9000);
        config.KeyOfServiceInConsul.Should().Be("myservice");
        config.Token.Should().Be("mytoken");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithAllDefaults_ShouldUseDefaultValues()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            null,
            null,
            0,
            "service",
            null);

        // Assert
        config.Scheme.Should().Be("http");
        config.Host.Should().Be("localhost");
        config.Port.Should().Be(8500);
    }

    [Fact]
    public void Constructor_WithValidPort_ShouldUseProvidedPort()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "http",
            "localhost",
            9999,
            "service",
            null);

        // Assert
        config.Port.Should().Be(9999);
    }

    [Fact]
    public void Constructor_WithHttpsScheme_ShouldUseHttps()
    {
        // Arrange & Act
        var config = new ConsulRegistryConfiguration(
            "https",
            "localhost",
            8501,
            "service",
            null);

        // Assert
        config.Scheme.Should().Be("https");
    }

    #endregion
}
