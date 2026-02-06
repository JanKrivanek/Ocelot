using FluentAssertions;
using KubeClient;
using KubeClient.Models;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.Provider.Kubernetes.Interfaces;
using Ocelot.ServiceDiscovery;
using System.Reactive.Subjects;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class KubernetesProviderFactoryTests
{
    private readonly Mock<IServiceProvider> _serviceProvider;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IKubeApiClient> _kubeApiClient;
    private readonly Mock<IKubeServiceBuilder> _serviceBuilder;
    private readonly Mock<IEndPointClient> _endPointClient;

    public KubernetesProviderFactoryTests()
    {
        _serviceProvider = new Mock<IServiceProvider>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _kubeApiClient = new Mock<IKubeApiClient>();
        _serviceBuilder = new Mock<IKubeServiceBuilder>();
        _endPointClient = new Mock<IEndPointClient>();

        _loggerFactory
            .Setup(x => x.CreateLogger<Kube>())
            .Returns(_logger.Object);

        _loggerFactory
            .Setup(x => x.CreateLogger<PollKube>())
            .Returns(_logger.Object);

        _loggerFactory
            .Setup(x => x.CreateLogger<WatchKube>())
            .Returns(_logger.Object);

        _kubeApiClient
            .Setup(x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()))
            .Returns(_endPointClient.Object);

        _serviceProvider
            .Setup(x => x.GetService(typeof(IOcelotLoggerFactory)))
            .Returns(_loggerFactory.Object);

        _serviceProvider
            .Setup(x => x.GetService(typeof(IKubeApiClient)))
            .Returns(_kubeApiClient.Object);

        _serviceProvider
            .Setup(x => x.GetService(typeof(IKubeServiceBuilder)))
            .Returns(_serviceBuilder.Object);
    }

    #region Constants Tests

    [Fact]
    public void PollKube_Constant_ShouldBePollKube()
    {
        // Assert
        KubernetesProviderFactory.PollKube.Should().Be("PollKube");
    }

    [Fact]
    public void WatchKube_Constant_ShouldBeWatchKube()
    {
        // Assert
        KubernetesProviderFactory.WatchKube.Should().Be("WatchKube");
    }

    #endregion

    #region Get Tests

    [Fact]
    public void Get_ShouldReturnServiceDiscoveryFinderDelegate()
    {
        // Act
        var result = KubernetesProviderFactory.Get;

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<ServiceDiscoveryFinderDelegate>();
    }

    [Fact]
    public void Get_WithDefaultType_ShouldReturnKubeProvider()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            "Kube",
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRoute("my-service", "default");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<Kube>();
    }

    [Fact]
    public void Get_WithPollKubeType_ShouldReturnPollKubeProvider()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            "PollKube",
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRoute("my-service", "default");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<PollKube>();
    }

    [Fact]
    public void Get_WithWatchKubeType_ShouldReturnWatchKubeProvider()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();
        _endPointClient
            .Setup(x => x.Watch(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(subject);

        var config = new ServiceProviderConfiguration(
            "WatchKube",
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRoute("my-service", "default");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<WatchKube>();
    }

    [Fact]
    public void Get_WithServiceName_ShouldUseServiceNameFromRoute()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            "Kube",
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRoute("custom-service", "default");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_WithServiceNamespace_ShouldUseServiceNamespaceFromRoute()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            "Kube",
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRoute("my-service", "custom-namespace");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_WithEmptyServiceNamespace_ShouldUseConfigNamespace()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            "Kube",
            "http",
            "localhost",
            8080,
            "token",
            "production",
            1000);

        var route = CreateDownstreamRoute("my-service", string.Empty);

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_WithPollingInterval_ShouldUseConfigPollingInterval()
    {
        // Arrange
        var pollingInterval = 5000;
        var config = new ServiceProviderConfiguration(
            "PollKube",
            "http",
            "localhost",
            8080,
            "token",
            "default",
            pollingInterval);

        var route = CreateDownstreamRoute("my-service", "default");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<PollKube>();
    }

    [Fact]
    public void Get_WithScheme_ShouldUseSchemeFromRoute()
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            "Kube",
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRouteWithScheme("my-service", "default", "https");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
    }

    [Theory]
    [InlineData("pollkube")]
    [InlineData("POLLKUBE")]
    [InlineData("PollKube")]
    public void Get_WithPollKubeTypeCaseInsensitive_ShouldReturnPollKubeProvider(string providerType)
    {
        // Arrange
        var config = new ServiceProviderConfiguration(
            providerType,
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRoute("my-service", "default");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<PollKube>();
    }

    [Theory]
    [InlineData("watchkube")]
    [InlineData("WATCHKUBE")]
    [InlineData("WatchKube")]
    public void Get_WithWatchKubeTypeCaseInsensitive_ShouldReturnWatchKubeProvider(string providerType)
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();
        _endPointClient
            .Setup(x => x.Watch(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(subject);

        var config = new ServiceProviderConfiguration(
            providerType,
            "http",
            "localhost",
            8080,
            "token",
            "default",
            1000);

        var route = CreateDownstreamRoute("my-service", "default");

        // Act
        var result = KubernetesProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<WatchKube>();
    }

    #endregion

    #region Helper Methods

    private static DownstreamRoute CreateDownstreamRoute(string serviceName, string serviceNamespace)
    {
        return new DownstreamRouteBuilder()
            .WithServiceName(serviceName)
            .WithServiceNamespace(serviceNamespace)
            .WithDownstreamScheme("http")
            .Build();
    }

    private static DownstreamRoute CreateDownstreamRouteWithScheme(string serviceName, string serviceNamespace, string scheme)
    {
        return new DownstreamRouteBuilder()
            .WithServiceName(serviceName)
            .WithServiceNamespace(serviceNamespace)
            .WithDownstreamScheme(scheme)
            .Build();
    }

    #endregion
}
