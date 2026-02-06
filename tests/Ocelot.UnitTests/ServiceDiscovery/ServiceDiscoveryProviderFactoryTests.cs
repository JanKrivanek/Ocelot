using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.ServiceDiscovery;

/// <summary>
/// Tests for <see cref="ServiceDiscoveryProviderFactory"/>.
/// </summary>
public class ServiceDiscoveryProviderFactoryTests
{
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private readonly ServiceCollection _services;

    public ServiceDiscoveryProviderFactoryTests()
    {
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _services = new ServiceCollection();
    }

    private ServiceDiscoveryProviderFactory CreateFactory(IServiceProvider serviceProvider = null)
    {
        serviceProvider ??= _services.BuildServiceProvider();
        return new ServiceDiscoveryProviderFactory(_mockLoggerFactory.Object, serviceProvider);
    }

    private static DownstreamRoute CreateDownstreamRoute(
        bool useServiceDiscovery = false,
        string serviceName = "",
        string serviceNamespace = "",
        string downstreamScheme = "http",
        List<DownstreamHostAndPort> downstreamAddresses = null)
    {
        var builder = new DownstreamRouteBuilder()
            .WithServiceName(serviceName)
            .WithServiceNamespace(serviceNamespace)
            .WithDownstreamScheme(downstreamScheme)
            .WithDownstreamPathTemplate("/api/{everything}")
            .WithUpstreamPathTemplate(new UpstreamPathTemplate("/{everything}", 1, false, "/"))
            .WithLoadBalancerKey("lb-key")
            .WithLoadBalancerOptions(new LoadBalancerOptions("RoundRobin", "lb-key", 0));

        if (downstreamAddresses != null)
        {
            builder.WithDownstreamAddresses(downstreamAddresses);
        }

        return builder.Build();
    }

    private static ServiceProviderConfiguration CreateServiceProviderConfig(
        string type = "",
        string scheme = "http",
        string host = "localhost",
        int port = 8080)
    {
        return new ServiceProviderConfiguration(
            type: type,
            scheme: scheme,
            host: host,
            port: port,
            token: string.Empty,
            configurationKey: string.Empty,
            pollingInterval: 0);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Arrange
        var serviceProvider = _services.BuildServiceProvider();

        // Act
        var factory = CreateFactory(serviceProvider);

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldCreateLogger()
    {
        // Arrange
        var serviceProvider = _services.BuildServiceProvider();

        // Act
        _ = CreateFactory(serviceProvider);

        // Assert
        _mockLoggerFactory.Verify(x => x.CreateLogger<ServiceDiscoveryProviderFactory>(), Times.Once);
    }

    [Fact]
    public void Constructor_WithNoDelegate_ShouldNotThrow()
    {
        // Arrange - no delegate registered
        var serviceProvider = _services.BuildServiceProvider();

        // Act
        var factory = CreateFactory(serviceProvider);

        // Assert
        factory.Should().NotBeNull();
    }

    #endregion

    #region Get - No Service Discovery Tests

    [Fact]
    public void Get_WhenServiceDiscoveryNotUsed_ShouldReturnConfigurationServiceProvider()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: false,
            downstreamAddresses: new List<DownstreamHostAndPort>
            {
                new DownstreamHostAndPort("localhost", 5000)
            });
        var serviceConfig = CreateServiceProviderConfig();

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<ConfigurationServiceProvider>();
    }

    [Fact]
    public void Get_WhenServiceDiscoveryNotUsed_ShouldReturnServicesFromDownstreamAddresses()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: false,
            downstreamScheme: "https",
            downstreamAddresses: new List<DownstreamHostAndPort>
            {
                new DownstreamHostAndPort("host1", 5000),
                new DownstreamHostAndPort("host2", 5001)
            });
        var serviceConfig = CreateServiceProviderConfig();

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.IsError.Should().BeFalse();
        var provider = result.Data as ConfigurationServiceProvider;
        provider.Should().NotBeNull();

        var services = provider.GetAsync().Result;
        services.Should().HaveCount(2);
        services[0].HostAndPort.DownstreamHost.Should().Be("host1");
        services[0].HostAndPort.DownstreamPort.Should().Be(5000);
        services[0].HostAndPort.Scheme.Should().Be("https");
        services[1].HostAndPort.DownstreamHost.Should().Be("host2");
        services[1].HostAndPort.DownstreamPort.Should().Be(5001);
    }

    [Fact]
    public void Get_WhenServiceDiscoveryNotUsed_WithEmptyDownstreamAddresses_ShouldReturnEmptyServicesList()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: false,
            downstreamAddresses: new List<DownstreamHostAndPort>());
        var serviceConfig = CreateServiceProviderConfig();

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.IsError.Should().BeFalse();
        var provider = result.Data as ConfigurationServiceProvider;
        var services = provider.GetAsync().Result;
        services.Should().BeEmpty();
    }

    #endregion

    #region Get - Service Fabric Provider Tests

    [Fact]
    public void Get_WithServiceFabricType_ShouldReturnServiceFabricProvider()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(
            type: "ServiceFabric",
            host: "fabric-host",
            port: 19080);

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<ServiceFabricServiceDiscoveryProvider>();
    }

    [Theory]
    [InlineData("servicefabric")]
    [InlineData("SERVICEFABRIC")]
    [InlineData("ServiceFabric")]
    [InlineData("serviceFABRIC")]
    public void Get_WithServiceFabricType_CaseInsensitive_ShouldReturnServiceFabricProvider(string type)
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: type);

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<ServiceFabricServiceDiscoveryProvider>();
    }

    [Fact]
    public void Get_WithServiceFabricType_ShouldLogInformation()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: "ServiceFabric");

        // Act
        _ = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        _mockLogger.Verify(
            x => x.LogInformation(It.IsAny<Func<string>>()),
            Times.AtLeast(1));
    }

    #endregion

    #region Get - Custom Delegate Provider Tests

    [Fact]
    public void Get_WithCustomDelegate_ShouldReturnDelegateProvider()
    {
        // Arrange
        var mockProvider = new Mock<IServiceDiscoveryProvider>();
        ServiceDiscoveryFinderDelegate customDelegate = (provider, config, route) => mockProvider.Object;

        _services.AddSingleton(customDelegate);
        var serviceProvider = _services.BuildServiceProvider();
        var factory = CreateFactory(serviceProvider);

        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: mockProvider.Object.GetType().Name);

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeSameAs(mockProvider.Object);
    }

    [Fact]
    public void Get_WithCustomDelegate_WhenTypeDoesNotMatch_ShouldReturnError()
    {
        // Arrange
        var mockProvider = new Mock<IServiceDiscoveryProvider>();
        ServiceDiscoveryFinderDelegate customDelegate = (provider, config, route) => mockProvider.Object;

        _services.AddSingleton(customDelegate);
        var serviceProvider = _services.BuildServiceProvider();
        var factory = CreateFactory(serviceProvider);

        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: "NonExistentProvider");

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle()
            .Which.Should().BeOfType<UnableToFindServiceDiscoveryProviderError>();
    }

    #endregion

    #region Get - Error Cases Tests

    [Fact]
    public void Get_WithUnknownProviderType_ShouldReturnError()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: "UnknownProvider");

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Should().BeOfType<UnableToFindServiceDiscoveryProviderError>();
    }

    [Theory]
    [InlineData("Consul")]
    [InlineData("Eureka")]
    [InlineData("Kubernetes")]
    [InlineData("CustomProvider")]
    public void Get_WithUnknownProviderTypes_ShouldReturnError(string unknownType)
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: unknownType);

        // Act
        var result = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Message.Should().Contain(unknownType);
    }

    [Fact]
    public void Get_WithUnknownProviderType_ShouldLogWarning()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: "UnknownProvider");

        // Act
        _ = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        _mockLogger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.Once);
    }

    #endregion

    #region Logging Tests

    [Fact]
    public void Get_WhenServiceDiscoveryEnabled_ShouldLogInformation()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: true,
            serviceName: "my-service");
        var serviceConfig = CreateServiceProviderConfig(type: "ServiceFabric");

        // Act
        _ = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        _mockLogger.Verify(
            x => x.LogInformation(It.IsAny<Func<string>>()),
            Times.AtLeast(2));
    }

    [Fact]
    public void Get_WhenServiceDiscoveryNotEnabled_ShouldNotLogServiceDiscoveryInfo()
    {
        // Arrange
        var factory = CreateFactory();
        var downstreamRoute = CreateDownstreamRoute(
            useServiceDiscovery: false,
            downstreamAddresses: new List<DownstreamHostAndPort>
            {
                new DownstreamHostAndPort("localhost", 5000)
            });
        var serviceConfig = CreateServiceProviderConfig();

        // Act
        _ = factory.Get(serviceConfig, downstreamRoute);

        // Assert
        // When service discovery is not used, no logging of "service discovery mode enabled" should occur
        _mockLogger.Verify(
            x => x.LogInformation(It.IsAny<Func<string>>()),
            Times.Never);
    }

    #endregion
}
