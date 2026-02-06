using FluentAssertions;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="ServiceProviderConfigurationCreator"/> class.
/// </summary>
public class ServiceProviderConfigurationCreatorTests
{
    private readonly ServiceProviderConfigurationCreator _creator;

    public ServiceProviderConfigurationCreatorTests()
    {
        _creator = new ServiceProviderConfigurationCreator();
    }

    [Fact]
    public void Create_WithFullConfiguration_ShouldReturnCorrectConfiguration()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Scheme = "https",
                Host = "consul.example.com",
                Port = 8500,
                Type = "Consul",
                Token = "my-token",
                ConfigurationKey = "my-config-key",
                PollingInterval = 5000,
                Namespace = "my-namespace",
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Scheme.Should().Be("https");
        result.Host.Should().Be("consul.example.com");
        result.Port.Should().Be(8500);
        result.Type.Should().Be("Consul");
        result.Token.Should().Be("my-token");
        result.ConfigurationKey.Should().Be("my-config-key");
        result.PollingInterval.Should().Be(5000);
        result.Namespace.Should().Be("my-namespace");
    }

    [Fact]
    public void Create_WithNullConfiguration_ShouldReturnDefaultValues()
    {
        // Arrange
        FileGlobalConfiguration globalConfig = null;

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Scheme.Should().Be("http");
        result.Host.Should().Be("localhost");
        result.Port.Should().Be(0);
        result.Type.Should().Be("consul"); // Default type
        result.PollingInterval.Should().Be(0);
        result.Namespace.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithNullServiceDiscoveryProvider_ShouldReturnDefaultValues()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = null,
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Scheme.Should().Be("http");
        result.Host.Should().Be("localhost");
        result.Port.Should().Be(0);
        result.Type.Should().Be("consul"); // Default type
    }

    [Fact]
    public void Create_WithEmptyType_ShouldUseConsulAsDefault()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Type = string.Empty,
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Type.Should().Be("consul");
    }

    [Fact]
    public void Create_WithNullType_ShouldUseConsulAsDefault()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Type = null,
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Type.Should().Be("consul");
    }

    [Fact]
    public void Create_WithEmptyScheme_ShouldUseHttpAsDefault()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Scheme = null,
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Scheme.Should().Be("http");
    }

    [Fact]
    public void Create_WithEmptyHost_ShouldUseLocalhostAsDefault()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Host = null,
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Host.Should().Be("localhost");
    }

    [Fact]
    public void Create_WithNullNamespace_ShouldUseEmptyString()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Namespace = null,
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Namespace.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithKubernetesType_ShouldReturnKubernetesConfiguration()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Type = "Kubernetes",
                Namespace = "kube-system",
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Type.Should().Be("Kubernetes");
        result.Namespace.Should().Be("kube-system");
    }

    [Fact]
    public void Create_WithEurekaType_ShouldReturnEurekaConfiguration()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
            {
                Type = "Eureka",
                Host = "eureka.example.com",
                Port = 8761,
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Type.Should().Be("Eureka");
        result.Host.Should().Be("eureka.example.com");
        result.Port.Should().Be(8761);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IServiceProviderConfigurationCreator>();
    }
}
