using FluentAssertions;
using KubeClient.Models;
using Moq;
using Ocelot.Logging;
using Ocelot.Provider.Kubernetes.Interfaces;
using Ocelot.Values;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class KubeServiceBuilderTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IKubeServiceCreator> _serviceCreator;
    private readonly KubeRegistryConfiguration _configuration;

    public KubeServiceBuilderTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _serviceCreator = new Mock<IKubeServiceCreator>();

        _loggerFactory
            .Setup(x => x.CreateLogger<KubeServiceBuilder>())
            .Returns(_logger.Object);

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
        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Assert
        builder.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullFactory_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new KubeServiceBuilder(null, _serviceCreator.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullServiceCreator_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new KubeServiceBuilder(_loggerFactory.Object, null);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region BuildServices Tests

    [Fact]
    public void BuildServices_WithValidEndpoint_ShouldReturnServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 2);
        var expectedServices = CreateServicesForSubset(2);

        foreach (var subset in endpoint.Subsets)
        {
            _serviceCreator
                .Setup(x => x.Create(_configuration, endpoint, subset))
                .Returns(expectedServices.Take(1));
        }

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var result = builder.BuildServices(_configuration, endpoint);

        // Assert
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void BuildServices_WithMultipleSubsets_ShouldReturnAllServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 3);
        var index = 0;

        foreach (var subset in endpoint.Subsets)
        {
            var service = new Service(
                $"service-{index}",
                new ServiceHostAndPort($"10.0.0.{index + 1}", 80, "http"),
                $"id-{index}",
                "v1",
                Enumerable.Empty<string>());

            _serviceCreator
                .Setup(x => x.Create(_configuration, endpoint, subset))
                .Returns(new[] { service });
            index++;
        }

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var result = builder.BuildServices(_configuration, endpoint).ToList();

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public void BuildServices_WithMultipleAddresses_ShouldReturnAllServices()
    {
        // Arrange
        var endpoint = CreateEndpointWithMultipleAddresses("my-service", 2);

        var services = new List<Service>
        {
            new Service("svc1", new ServiceHostAndPort("10.0.0.1", 80, "http"), "id1", "v1", Enumerable.Empty<string>()),
            new Service("svc2", new ServiceHostAndPort("10.0.0.2", 80, "http"), "id2", "v1", Enumerable.Empty<string>()),
        };

        _serviceCreator
            .Setup(x => x.Create(_configuration, endpoint, endpoint.Subsets[0]))
            .Returns(services);

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var result = builder.BuildServices(_configuration, endpoint).ToList();

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public void BuildServices_WithEmptyEndpoint_ShouldReturnEmpty()
    {
        // Arrange
        var endpoint = CreateEmptyEndpoint("my-service");

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var result = builder.BuildServices(_configuration, endpoint).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void BuildServices_ShouldIncludeCorrectHostAndPort()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 1);
        var expectedService = new Service(
            "my-service",
            new ServiceHostAndPort("10.0.0.1", 80, "http"),
            "uid-my-service",
            "v1",
            Enumerable.Empty<string>());

        _serviceCreator
            .Setup(x => x.Create(_configuration, endpoint, endpoint.Subsets[0]))
            .Returns(new[] { expectedService });

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var result = builder.BuildServices(_configuration, endpoint).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].HostAndPort.DownstreamHost.Should().Be("10.0.0.1");
        result[0].HostAndPort.DownstreamPort.Should().Be(80);
    }

    [Fact]
    public void BuildServices_ShouldIncludeServiceName()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 1);
        var expectedService = new Service(
            "my-service",
            new ServiceHostAndPort("10.0.0.1", 80, "http"),
            "uid-my-service",
            "v1",
            Enumerable.Empty<string>());

        _serviceCreator
            .Setup(x => x.Create(_configuration, endpoint, endpoint.Subsets[0]))
            .Returns(new[] { expectedService });

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var result = builder.BuildServices(_configuration, endpoint).ToList();

        // Assert
        result[0].Name.Should().Be("my-service");
    }

    [Fact]
    public void BuildServices_WithNullConfiguration_ShouldThrowArgumentNullException()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 1);
        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var act = () => builder.BuildServices(null, endpoint);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void BuildServices_WithNullEndpoint_ShouldThrowArgumentNullException()
    {
        // Arrange
        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        var act = () => builder.BuildServices(_configuration, null);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void BuildServices_ShouldLogDebugInfo()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 1);
        var expectedService = new Service(
            "my-service",
            new ServiceHostAndPort("10.0.0.1", 80, "http"),
            "uid-my-service",
            "v1",
            Enumerable.Empty<string>());

        _serviceCreator
            .Setup(x => x.Create(_configuration, endpoint, endpoint.Subsets[0]))
            .Returns(new[] { expectedService });

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        builder.BuildServices(_configuration, endpoint).ToList();

        // Assert
        _logger.Verify(
            x => x.LogDebug(It.IsAny<Func<string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void BuildServices_ShouldDelegateToServiceCreator()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service", 1);
        var expectedService = new Service(
            "my-service",
            new ServiceHostAndPort("10.0.0.1", 80, "http"),
            "uid-my-service",
            "v1",
            Enumerable.Empty<string>());

        _serviceCreator
            .Setup(x => x.Create(_configuration, endpoint, endpoint.Subsets[0]))
            .Returns(new[] { expectedService });

        var builder = new KubeServiceBuilder(_loggerFactory.Object, _serviceCreator.Object);

        // Act
        builder.BuildServices(_configuration, endpoint).ToList();

        // Assert
        _serviceCreator.Verify(
            x => x.Create(_configuration, endpoint, endpoint.Subsets[0]),
            Times.Once);
    }

    #endregion

    #region Helper Methods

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

    private static EndpointsV1 CreateEndpointWithMultipleAddresses(string serviceName, int addressCount)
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

        var subset = new EndpointSubsetV1();
        for (int i = 0; i < addressCount; i++)
        {
            subset.Addresses.Add(new EndpointAddressV1 { Ip = $"10.0.0.{i + 1}" });
        }

        subset.Ports.Add(new EndpointPortV1 { Name = "http", Port = 80 });
        endpoint.Subsets.Add(subset);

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

    private static List<Service> CreateServicesForSubset(int count)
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
