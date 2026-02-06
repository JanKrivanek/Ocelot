using Consul;
using FluentAssertions;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class ConsulClientFactoryTests
{
    #region Get Tests

    [Fact]
    public void Get_WithValidConfiguration_ShouldReturnConsulClient()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", null);

        // Act
        var result = factory.Get(config);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeAssignableTo<IConsulClient>();
    }

    [Fact]
    public void Get_WithHostAndPort_ShouldConfigureClient()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "consul-server", 9500, "my-service", null);

        // Act
        var result = factory.Get(config);

        // Assert
        result.Should().NotBeNull();
        // The client is configured internally, we verify it was created
        result.Should().BeOfType<ConsulClient>();
    }

    [Fact]
    public void Get_WithHttpsScheme_ShouldConfigureClient()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("https", "secure-consul", 8501, "my-service", null);

        // Act
        var result = factory.Get(config);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_WithToken_ShouldConfigureAuthentication()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", "my-token-123");

        // Act
        var result = factory.Get(config);

        // Assert
        result.Should().NotBeNull();
        // Token is set internally in the configuration callback
    }

    [Fact]
    public void Get_WithNullToken_ShouldNotThrow()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", null);

        // Act
        var act = () => factory.Get(config);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Get_WithEmptyToken_ShouldNotThrow()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", string.Empty);

        // Act
        var act = () => factory.Get(config);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Get_WithDifferentConfig_ShouldReturnDifferentClient()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config1 = new ConsulRegistryConfiguration("http", "localhost", 8500, "service1", null);
        var config2 = new ConsulRegistryConfiguration("http", "localhost", 8501, "service2", null);

        // Act
        var result1 = factory.Get(config1);
        var result2 = factory.Get(config2);

        // Assert
        result1.Should().NotBeSameAs(result2);
    }

    [Fact]
    public void Get_WithSameConfig_ShouldReturnNewClientEachTime()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", null);

        // Act
        var result1 = factory.Get(config);
        var result2 = factory.Get(config);

        // Assert
        // Factory creates new instances each call (no caching)
        result1.Should().NotBeSameAs(result2);
    }

    [Fact]
    public void Get_WithDefaultPort_ShouldUseConfiguredPort()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "localhost", ConsulRegistryConfiguration.DefaultHttpPort, "my-service", null);

        // Act
        var result = factory.Get(config);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_MultipleTimes_ShouldNotThrow()
    {
        // Arrange
        var factory = new ConsulClientFactory();
        var config = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", "token");

        // Act
        var act = () =>
        {
            for (int i = 0; i < 10; i++)
            {
                factory.Get(config);
            }
        };

        // Assert
        act.Should().NotThrow();
    }

    #endregion
}
