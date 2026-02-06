using FluentAssertions;
using KubeClient.Models;
using Moq;
using Ocelot.Logging;
using Ocelot.Values;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class KubeServiceCreatorTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly KubeRegistryConfiguration _configuration;

    public KubeServiceCreatorTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();

        _loggerFactory
            .Setup(x => x.CreateLogger<KubeServiceCreator>())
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
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Assert
        creator.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullFactory_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new KubeServiceCreator(null);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region Create Tests

    [Fact]
    public void Create_WithValidParameters_ShouldReturnServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(_configuration, endpoint, subset).ToList();

        // Assert
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void Create_WithNullConfiguration_ShouldReturnEmpty()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(null, endpoint, subset).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithNullEndpoint_ShouldReturnEmpty()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(_configuration, null, subset).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithNullSubset_ShouldReturnEmpty()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(_configuration, endpoint, null).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithMultipleAddresses_ShouldReturnAllServices()
    {
        // Arrange
        var endpoint = CreateEndpointWithMultipleAddresses("my-service", 3);

        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(_configuration, endpoint, endpoint.Subsets[0]).ToList();

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public void Create_ShouldUseCorrectIpAddress()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(_configuration, endpoint, subset).ToList();

        // Assert
        result[0].HostAndPort.DownstreamHost.Should().Be("10.0.0.1");
    }

    #endregion

    #region CreateInstance Tests

    [Fact]
    public void CreateInstance_ShouldReturnServiceWithCorrectName()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var address = subset.Addresses[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.CreateInstance(_configuration, endpoint, subset, address).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("my-service");
    }

    [Fact]
    public void CreateInstance_ShouldReturnServiceWithCorrectHostAndPort()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var address = subset.Addresses[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.CreateInstance(_configuration, endpoint, subset, address).ToList();

        // Assert
        result[0].HostAndPort.DownstreamHost.Should().Be("10.0.0.1");
        result[0].HostAndPort.DownstreamPort.Should().Be(80);
    }

    [Fact]
    public void CreateInstance_ShouldReturnServiceWithCorrectId()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var address = subset.Addresses[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.CreateInstance(_configuration, endpoint, subset, address).ToList();

        // Assert
        result[0].Id.Should().Be("uid-my-service");
    }

    [Fact]
    public void CreateInstance_ShouldReturnServiceWithCorrectVersion()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var address = subset.Addresses[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.CreateInstance(_configuration, endpoint, subset, address).ToList();

        // Assert
        result[0].Version.Should().Be("v1");
    }

    [Fact]
    public void CreateInstance_ShouldReturnServiceWithEmptyTags()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var address = subset.Addresses[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.CreateInstance(_configuration, endpoint, subset, address).ToList();

        // Assert
        result[0].Tags.Should().BeEmpty();
    }

    #endregion

    #region GetServiceHostAndPort Tests (Port Selection)

    [Fact]
    public void GetServiceHostAndPort_WithMatchingScheme_ShouldUseNamedPort()
    {
        // Arrange
        var config = new KubeRegistryConfiguration
        {
            KeyOfServiceInK8s = "my-service",
            KubeNamespace = "default",
            Scheme = "https",
        };

        var endpoint = CreateEndpointWithMultiplePorts("my-service");

        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(config, endpoint, endpoint.Subsets[0]).ToList();

        // Assert
        result[0].HostAndPort.DownstreamPort.Should().Be(443);
        result[0].HostAndPort.Scheme.Should().Be("https");
    }

    [Fact]
    public void GetServiceHostAndPort_WithNoMatchingScheme_ShouldUseFirstPort()
    {
        // Arrange
        var config = new KubeRegistryConfiguration
        {
            KeyOfServiceInK8s = "my-service",
            KubeNamespace = "default",
            Scheme = "grpc",
        };

        var endpoint = CreateEndpointWithMultiplePorts("my-service");

        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(config, endpoint, endpoint.Subsets[0]).ToList();

        // Assert
        result[0].HostAndPort.DownstreamPort.Should().Be(80);
    }

    [Fact]
    public void GetServiceHostAndPort_WithEmptyScheme_ShouldUseFirstPort()
    {
        // Arrange
        var config = new KubeRegistryConfiguration
        {
            KeyOfServiceInK8s = "my-service",
            KubeNamespace = "default",
            Scheme = string.Empty,
        };

        var endpoint = CreateEndpointWithMultiplePorts("my-service");

        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(config, endpoint, endpoint.Subsets[0]).ToList();

        // Assert
        result[0].HostAndPort.DownstreamPort.Should().Be(80);
    }

    [Fact]
    public void GetServiceHostAndPort_WithNullPortValue_ShouldUseDefaultPort80()
    {
        // Arrange
        var endpoint = CreateEndpointWithNullPort("my-service");

        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        var result = creator.Create(_configuration, endpoint, endpoint.Subsets[0]).ToList();

        // Assert
        result[0].HostAndPort.DownstreamPort.Should().Be(80);
    }

    [Fact]
    public void GetServiceHostAndPort_ShouldLogDebugInfo()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var subset = endpoint.Subsets[0];
        var creator = new KubeServiceCreator(_loggerFactory.Object);

        // Act
        creator.Create(_configuration, endpoint, subset).ToList();

        // Assert
        _logger.Verify(
            x => x.LogDebug(It.IsAny<Func<string>>()),
            Times.AtLeastOnce);
    }

    #endregion

    #region Helper Methods

    private static EndpointsV1 CreateEndpoint(string serviceName)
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
        subset.Addresses.Add(new EndpointAddressV1 { Ip = "10.0.0.1" });
        subset.Ports.Add(new EndpointPortV1 { Name = "http", Port = 80 });
        endpoint.Subsets.Add(subset);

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

    private static EndpointsV1 CreateEndpointWithMultiplePorts(string serviceName)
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
        subset.Addresses.Add(new EndpointAddressV1 { Ip = "10.0.0.1" });
        subset.Ports.Add(new EndpointPortV1 { Name = "http", Port = 80 });
        subset.Ports.Add(new EndpointPortV1 { Name = "https", Port = 443 });
        endpoint.Subsets.Add(subset);

        return endpoint;
    }

    private static EndpointsV1 CreateEndpointWithNullPort(string serviceName)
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
        subset.Addresses.Add(new EndpointAddressV1 { Ip = "10.0.0.1" });
        subset.Ports.Add(new EndpointPortV1 { Name = "http", Port = null });
        endpoint.Subsets.Add(subset);

        return endpoint;
    }

    #endregion
}
