using Consul;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.Provider.Consul.Interfaces;
using Ocelot.ServiceDiscovery.Providers;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class ConsulProviderFactoryTests
{
    private readonly Mock<IServiceProvider> _serviceProvider;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IConsulClientFactory> _clientFactory;
    private readonly Mock<IConsulClient> _consulClient;
    private readonly Mock<IHttpContextAccessor> _contextAccessor;
    private readonly Mock<HttpContext> _httpContext;
    private readonly Mock<IServiceProvider> _requestServices;
    private readonly Mock<IConsulServiceBuilder> _serviceBuilder;

    public ConsulProviderFactoryTests()
    {
        _serviceProvider = new Mock<IServiceProvider>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _clientFactory = new Mock<IConsulClientFactory>();
        _consulClient = new Mock<IConsulClient>();
        _contextAccessor = new Mock<IHttpContextAccessor>();
        _httpContext = new Mock<HttpContext>();
        _requestServices = new Mock<IServiceProvider>();
        _serviceBuilder = new Mock<IConsulServiceBuilder>();

        _loggerFactory
            .Setup(x => x.CreateLogger<Consul>())
            .Returns(_logger.Object);
        _loggerFactory
            .Setup(x => x.CreateLogger<PollConsul>())
            .Returns(_logger.Object);

        _clientFactory
            .Setup(x => x.Get(It.IsAny<ConsulRegistryConfiguration>()))
            .Returns(_consulClient.Object);

        var items = new Dictionary<object, object>();
        _httpContext.Setup(x => x.Items).Returns(items);
        _httpContext.Setup(x => x.RequestServices).Returns(_requestServices.Object);
        _contextAccessor.Setup(x => x.HttpContext).Returns(_httpContext.Object);

        _requestServices
            .Setup(x => x.GetService(typeof(IConsulServiceBuilder)))
            .Returns(_serviceBuilder.Object);

        _serviceProvider
            .Setup(x => x.GetService(typeof(IOcelotLoggerFactory)))
            .Returns(_loggerFactory.Object);
        _serviceProvider
            .Setup(x => x.GetService(typeof(IConsulClientFactory)))
            .Returns(_clientFactory.Object);
        _serviceProvider
            .Setup(x => x.GetService(typeof(IHttpContextAccessor)))
            .Returns(_contextAccessor.Object);
    }

    #region Get Delegate Tests

    [Fact]
    public void Get_ShouldReturnDelegate()
    {
        // Arrange & Act
        var getDelegate = ConsulProviderFactory.Get;

        // Assert
        getDelegate.Should().NotBeNull();
    }

    [Fact]
    public void Get_WithValidConfig_ShouldReturnConsulProvider()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 0);

        var route = new DownstreamRouteBuilder()
            .WithServiceName("my-service")
            .Build();

        // Act
        var result = ConsulProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<Consul>();
    }

    [Fact]
    public void Get_WithPollConsulType_ShouldReturnPollConsulProvider()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            type: "PollConsul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 1000);

        var route = new DownstreamRouteBuilder()
            .WithServiceName("poll-service")
            .Build();

        // Act
        var result = ConsulProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<PollConsul>();
    }

    [Fact]
    public void Get_WithPollConsulType_CaseInsensitive_ShouldReturnPollConsulProvider()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            type: "pollconsul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 1000);

        var route = new DownstreamRouteBuilder()
            .WithServiceName("poll-service-lowercase")
            .Build();

        // Act
        var result = ConsulProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<PollConsul>();
    }

    [Fact]
    public void Get_ShouldSetConfigurationInHttpContextItems()
    {
        // Arrange
        var items = new Dictionary<object, object>();
        _httpContext.Setup(x => x.Items).Returns(items);

        var config = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: "my-token",
            configurationKey: null,
            pollingInterval: 0);

        var route = new DownstreamRouteBuilder()
            .WithServiceName("my-service")
            .Build();

        // Act
        ConsulProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        items.Should().ContainKey(nameof(ConsulRegistryConfiguration));
        var storedConfig = items[nameof(ConsulRegistryConfiguration)] as ConsulRegistryConfiguration;
        storedConfig.Should().NotBeNull();
        storedConfig.KeyOfServiceInConsul.Should().Be("my-service");
    }

    [Fact]
    public void Get_ShouldGetServiceBuilderFromRequestServices()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 0);

        var route = new DownstreamRouteBuilder()
            .WithServiceName("my-service")
            .Build();

        // Act
        ConsulProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        _requestServices.Verify(x => x.GetService(typeof(IConsulServiceBuilder)), Times.Once);
    }

    [Fact]
    public void Get_WithSameServiceName_ForPollConsul_ShouldReturnCachedProvider()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            type: "PollConsul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 1000);

        var route = new DownstreamRouteBuilder()
            .WithServiceName("cached-service")
            .Build();

        // Act
        var result1 = ConsulProviderFactory.Get(_serviceProvider.Object, config, route);
        var result2 = ConsulProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result1.Should().BeSameAs(result2);
    }

    [Fact]
    public void Get_WithDifferentServiceNames_ForPollConsul_ShouldReturnDifferentProviders()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            type: "PollConsul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 1000);

        var route1 = new DownstreamRouteBuilder()
            .WithServiceName("service-a-unique")
            .Build();

        var route2 = new DownstreamRouteBuilder()
            .WithServiceName("service-b-unique")
            .Build();

        // Act
        var result1 = ConsulProviderFactory.Get(_serviceProvider.Object, config, route1);
        var result2 = ConsulProviderFactory.Get(_serviceProvider.Object, config, route2);

        // Assert
        result1.Should().NotBeSameAs(result2);
    }

    [Fact]
    public void Get_ShouldCreateConsulClientFactory()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 0);

        var route = new DownstreamRouteBuilder()
            .WithServiceName("factory-test-service")
            .Build();

        // Act
        ConsulProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        _serviceProvider.Verify(x => x.GetService(typeof(IConsulClientFactory)), Times.Once);
    }

    #endregion

    #region PollConsul Constant Test

    [Fact]
    public void PollConsul_Constant_ShouldBeCorrectValue()
    {
        // Arrange & Act
        var value = ConsulProviderFactory.PollConsul;

        // Assert
        value.Should().Be("PollConsul");
    }

    #endregion
}
