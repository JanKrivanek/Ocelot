using FluentAssertions;
using KubeClient;
using KubeClient.Models;
using Moq;
using Ocelot.Logging;
using Ocelot.Provider.Kubernetes.Interfaces;
using Ocelot.Values;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class KubeTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IKubeApiClient> _kubeApiClient;
    private readonly Mock<IKubeServiceBuilder> _serviceBuilder;
    private readonly Mock<IEndPointClient> _endPointClient;
    private readonly KubeRegistryConfiguration _configuration;

    public KubeTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _kubeApiClient = new Mock<IKubeApiClient>();
        _serviceBuilder = new Mock<IKubeServiceBuilder>();
        _endPointClient = new Mock<IEndPointClient>();

        _loggerFactory
            .Setup(x => x.CreateLogger<Kube>())
            .Returns(_logger.Object);

        _kubeApiClient
            .Setup(x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()))
            .Returns(_endPointClient.Object);

        _configuration = new KubeRegistryConfiguration
        {
            KeyOfServiceInK8s = "my-service",
            KubeNamespace = "default",
            Scheme = "http",
        };
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var kube = new Kube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object);

        // Assert
        kube.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldCreateLogger()
    {
        // Arrange & Act
        var kube = new Kube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object);

        // Assert
        _loggerFactory.Verify(x => x.CreateLogger<Kube>(), Times.Once);
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_WithValidEndpoint_ShouldReturnServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 2);
        var expectedServices = CreateServices(2);

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().BeEquivalentTo(expectedServices);
    }

    [Fact]
    public async Task GetAsync_WithEmptySubsets_ShouldLogWarningAndReturnEmpty()
    {
        // Arrange
        var endpoint = CreateEmptyEndpoint("my-service");

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().BeEmpty();
        _logger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task GetAsync_WithNullEndpoint_ShouldReturnEmpty()
    {
        // Arrange
        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((EndpointsV1)null);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_WithKubeApiException_ShouldLogErrorAndRetry()
    {
        // Arrange
        var status = new StatusV1
        {
            Status = "Failure",
            Reason = "NotFound",
            Message = "Service not found",
        };

        var kubeApiException = new KubeApiException(status);
        var validEndpoint = CreateEndpoint("my-service", 1);
        var expectedServices = CreateServices(1);
        var callCount = 0;

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                {
                    throw kubeApiException;
                }

                return validEndpoint;
            });

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, validEndpoint))
            .Returns(expectedServices);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().HaveCount(1);
        _logger.Verify(
            x => x.LogError(It.IsAny<Func<string>>(), kubeApiException),
            Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithHttpRequestException_ShouldLogErrorAndRetry()
    {
        // Arrange
        var httpException = new HttpRequestException("Connection refused");
        var validEndpoint = CreateEndpoint("my-service", 1);
        var expectedServices = CreateServices(1);
        var callCount = 0;

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                {
                    throw httpException;
                }

                return validEndpoint;
            });

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, validEndpoint))
            .Returns(expectedServices);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().HaveCount(1);
        _logger.Verify(
            x => x.LogError(It.IsAny<Func<string>>(), httpException),
            Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithUnexpectedException_ShouldLogErrorAndRetry()
    {
        // Arrange
        var unexpectedException = new InvalidOperationException("Unexpected error");
        var validEndpoint = CreateEndpoint("my-service", 1);
        var expectedServices = CreateServices(1);
        var callCount = 0;

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                {
                    throw unexpectedException;
                }

                return validEndpoint;
            });

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, validEndpoint))
            .Returns(expectedServices);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().HaveCount(1);
        _logger.Verify(
            x => x.LogError(It.IsAny<Func<string>>(), unexpectedException),
            Times.Once);
    }

    [Fact]
    public async Task GetAsync_ShouldCallEndpointsV1GetAsync()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 1);
        var services = CreateServices(1);

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(services);

        var kube = CreateKube();

        // Act
        await kube.GetAsync();

        // Assert
        _endPointClient.Verify(
            x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task GetAsync_ShouldUseCorrectNamespace()
    {
        // Arrange
        var customNamespace = "custom-namespace";
        var config = new KubeRegistryConfiguration
        {
            KeyOfServiceInK8s = "my-service",
            KubeNamespace = customNamespace,
            Scheme = "http",
        };

        var endpoint = CreateEndpoint("my-service", 1);
        var services = CreateServices(1);

        _endPointClient
            .Setup(x => x.GetAsync(
                "my-service",
                customNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _serviceBuilder
            .Setup(x => x.BuildServices(config, endpoint))
            .Returns(services);

        var kube = new Kube(
            config,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object);

        // Act
        await kube.GetAsync();

        // Assert
        _endPointClient.Verify(
            x => x.GetAsync(
                "my-service",
                customNamespace,
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task GetAsync_ShouldUseCorrectServiceKey()
    {
        // Arrange
        var customServiceKey = "custom-service";
        var config = new KubeRegistryConfiguration
        {
            KeyOfServiceInK8s = customServiceKey,
            KubeNamespace = "default",
            Scheme = "http",
        };

        var endpoint = CreateEndpoint(customServiceKey, 1);
        var services = CreateServices(1);

        _endPointClient
            .Setup(x => x.GetAsync(
                customServiceKey,
                "default",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _serviceBuilder
            .Setup(x => x.BuildServices(config, endpoint))
            .Returns(services);

        var kube = new Kube(
            config,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object);

        // Act
        await kube.GetAsync();

        // Assert
        _endPointClient.Verify(
            x => x.GetAsync(
                customServiceKey,
                "default",
                It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task GetAsync_WithMultipleSubsets_ShouldReturnAllServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 3);
        var expectedServices = CreateServices(3);

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().HaveCount(3);
    }

    #endregion

    #region BuildServices Tests

    [Fact]
    public async Task BuildServices_ShouldDelegateToServiceBuilder()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 1);
        var expectedServices = CreateServices(1);

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        var kube = CreateKube();

        // Act
        await kube.GetAsync();

        // Assert
        _serviceBuilder.Verify(
            x => x.BuildServices(_configuration, endpoint),
            Times.Once);
    }

    [Fact]
    public async Task BuildServices_WithValidEndpoint_ShouldReturnServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 2);
        var expectedServices = CreateServices(2);

        _endPointClient
            .Setup(x => x.GetAsync(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(endpoint);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        var kube = CreateKube();

        // Act
        var result = await kube.GetAsync();

        // Assert
        result.Should().BeEquivalentTo(expectedServices);
    }

    #endregion

    #region Helper Methods

    private Kube CreateKube()
    {
        return new Kube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object);
    }

    private static EndpointsV1 CreateEndpoint(string serviceName, int subsetCount)
    {
        var endpoint = new EndpointsV1
        {
            Kind = "Endpoints",
            ApiVersion = "v1",
            Metadata = new ObjectMetaV1
            {
                Name = serviceName,
                Namespace = "default",
                Uid = $"uid-{serviceName}",
            },
        };

        for (int i = 0; i < subsetCount; i++)
        {
            var subset = new EndpointSubsetV1();
            subset.Addresses.Add(new EndpointAddressV1 { Ip = $"10.0.0.{i + 1}" });
            subset.Ports.Add(new EndpointPortV1 { Name = "http", Port = 80 });
            endpoint.Subsets.Add(subset);
        }

        return endpoint;
    }

    private static EndpointsV1 CreateEmptyEndpoint(string serviceName)
    {
        return new EndpointsV1
        {
            Kind = "Endpoints",
            ApiVersion = "v1",
            Metadata = new ObjectMetaV1
            {
                Name = serviceName,
                Namespace = "default",
            },
        };
    }

    private static List<Service> CreateServices(int count)
    {
        var services = new List<Service>();
        for (int i = 0; i < count; i++)
        {
            services.Add(new Service(
                $"service-{i}",
                new ServiceHostAndPort($"10.0.0.{i + 1}", 80, "http"),
                $"id-{i}",
                "v1",
                Enumerable.Empty<string>()));
        }

        return services;
    }

    #endregion
}
