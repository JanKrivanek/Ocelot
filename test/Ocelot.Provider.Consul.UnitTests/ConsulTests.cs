using Consul;
using FluentAssertions;
using Moq;
using Ocelot.Logging;
using Ocelot.Provider.Consul.Interfaces;
using Ocelot.Values;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class ConsulTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IConsulClientFactory> _clientFactory;
    private readonly Mock<IConsulClient> _consulClient;
    private readonly Mock<IHealthEndpoint> _healthEndpoint;
    private readonly Mock<ICatalogEndpoint> _catalogEndpoint;
    private readonly Mock<IConsulServiceBuilder> _serviceBuilder;
    private readonly ConsulRegistryConfiguration _configuration;

    public ConsulTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _clientFactory = new Mock<IConsulClientFactory>();
        _consulClient = new Mock<IConsulClient>();
        _healthEndpoint = new Mock<IHealthEndpoint>();
        _catalogEndpoint = new Mock<ICatalogEndpoint>();
        _serviceBuilder = new Mock<IConsulServiceBuilder>();

        _loggerFactory
            .Setup(x => x.CreateLogger<Consul>())
            .Returns(_logger.Object);

        _consulClient.Setup(x => x.Health).Returns(_healthEndpoint.Object);
        _consulClient.Setup(x => x.Catalog).Returns(_catalogEndpoint.Object);

        _configuration = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", "token123");

        _clientFactory
            .Setup(x => x.Get(It.IsAny<ConsulRegistryConfiguration>()))
            .Returns(_consulClient.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var consul = new Consul(
            _configuration,
            _loggerFactory.Object,
            _clientFactory.Object,
            _serviceBuilder.Object);

        // Assert
        consul.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldCreateConsulClient()
    {
        // Arrange & Act
        var consul = new Consul(
            _configuration,
            _loggerFactory.Object,
            _clientFactory.Object,
            _serviceBuilder.Object);

        // Assert
        _clientFactory.Verify(x => x.Get(_configuration), Times.Once);
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_WithServiceEntries_ShouldReturnServices()
    {
        // Arrange
        var entries = CreateServiceEntries("my-service", 2);
        var nodes = CreateNodes(2);
        var expectedServices = CreateServices(2);

        SetupConsulResponses(entries, nodes);
        _serviceBuilder
            .Setup(x => x.BuildServices(entries, nodes))
            .Returns(expectedServices);

        var consul = CreateConsul();

        // Act
        var result = await consul.GetAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().BeEquivalentTo(expectedServices);
    }

    [Fact]
    public async Task GetAsync_WithNoServiceEntries_ShouldLogWarningAndReturnEmpty()
    {
        // Arrange
        var entries = Array.Empty<ServiceEntry>();
        var nodes = CreateNodes(2);

        SetupConsulResponses(entries, nodes);

        var consul = CreateConsul();

        // Act
        var result = await consul.GetAsync();

        // Assert
        result.Should().BeEmpty();
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithValidEntries_ShouldBuildServicesCorrectly()
    {
        // Arrange
        var entries = CreateServiceEntries("my-service", 3);
        var nodes = CreateNodes(3);

        SetupConsulResponses(entries, nodes);

        var consul = CreateConsul();

        // Act
        await consul.GetAsync();

        // Assert
        _serviceBuilder.Verify(x => x.BuildServices(entries, nodes), Times.Once);
    }

    [Fact]
    public async Task GetAsync_ShouldQueryHealthServiceAndCatalogNodes()
    {
        // Arrange
        var entries = CreateServiceEntries("my-service", 1);
        var nodes = CreateNodes(1);

        SetupConsulResponses(entries, nodes);
        _serviceBuilder
            .Setup(x => x.BuildServices(It.IsAny<ServiceEntry[]>(), It.IsAny<Node[]>()))
            .Returns(CreateServices(1));

        var consul = CreateConsul();

        // Act
        await consul.GetAsync();

        // Assert
        _healthEndpoint.Verify(x => x.Service(_configuration.KeyOfServiceInConsul, string.Empty, true, default), Times.Once);
        _catalogEndpoint.Verify(x => x.Nodes(default), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithNullResponse_ShouldReturnEmptyList()
    {
        // Arrange
        var healthResult = new QueryResult<ServiceEntry[]>
        {
            Response = null
        };
        var nodesResult = new QueryResult<Node[]>
        {
            Response = null
        };

        _healthEndpoint
            .Setup(x => x.Service(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), default))
            .ReturnsAsync(healthResult);
        _catalogEndpoint
            .Setup(x => x.Nodes(default))
            .ReturnsAsync(nodesResult);

        var consul = CreateConsul();

        // Act
        var result = await consul.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_ShouldLogDebugMessages()
    {
        // Arrange
        var entries = CreateServiceEntries("my-service", 2);
        var nodes = CreateNodes(2);

        SetupConsulResponses(entries, nodes);
        _serviceBuilder
            .Setup(x => x.BuildServices(It.IsAny<ServiceEntry[]>(), It.IsAny<Node[]>()))
            .Returns(CreateServices(2));

        var consul = CreateConsul();

        // Act
        await consul.GetAsync();

        // Assert
        _logger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.AtLeast(2));
    }

    [Fact]
    public async Task GetAsync_WithMultipleEntries_ShouldReturnAllServices()
    {
        // Arrange
        var entries = CreateServiceEntries("my-service", 5);
        var nodes = CreateNodes(5);
        var expectedServices = CreateServices(5);

        SetupConsulResponses(entries, nodes);
        _serviceBuilder
            .Setup(x => x.BuildServices(entries, nodes))
            .Returns(expectedServices);

        var consul = CreateConsul();

        // Act
        var result = await consul.GetAsync();

        // Assert
        result.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetAsync_WithEmptyNodes_ShouldStillBuildServices()
    {
        // Arrange
        var entries = CreateServiceEntries("my-service", 2);
        var nodes = Array.Empty<Node>();
        var expectedServices = CreateServices(2);

        SetupConsulResponses(entries, nodes);
        _serviceBuilder
            .Setup(x => x.BuildServices(entries, nodes))
            .Returns(expectedServices);

        var consul = CreateConsul();

        // Act
        var result = await consul.GetAsync();

        // Assert
        result.Should().HaveCount(2);
        _serviceBuilder.Verify(x => x.BuildServices(entries, nodes), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithServiceBuilderReturningEmpty_ShouldReturnEmptyList()
    {
        // Arrange
        var entries = CreateServiceEntries("my-service", 2);
        var nodes = CreateNodes(2);

        SetupConsulResponses(entries, nodes);
        _serviceBuilder
            .Setup(x => x.BuildServices(It.IsAny<ServiceEntry[]>(), It.IsAny<Node[]>()))
            .Returns(new List<Service>());

        var consul = CreateConsul();

        // Act
        var result = await consul.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region Helper Methods

    private Consul CreateConsul()
    {
        return new Consul(
            _configuration,
            _loggerFactory.Object,
            _clientFactory.Object,
            _serviceBuilder.Object);
    }

    private void SetupConsulResponses(ServiceEntry[] entries, Node[] nodes)
    {
        var healthResult = new QueryResult<ServiceEntry[]>
        {
            Response = entries
        };
        var nodesResult = new QueryResult<Node[]>
        {
            Response = nodes
        };

        _healthEndpoint
            .Setup(x => x.Service(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), default))
            .ReturnsAsync(healthResult);
        _catalogEndpoint
            .Setup(x => x.Nodes(default))
            .ReturnsAsync(nodesResult);
    }

    private ServiceEntry[] CreateServiceEntries(string serviceName, int count)
    {
        var entries = new ServiceEntry[count];
        for (int i = 0; i < count; i++)
        {
            entries[i] = new ServiceEntry
            {
                Service = new AgentService
                {
                    Service = serviceName,
                    Address = $"host{i}",
                    Port = 8000 + i,
                    ID = $"service-{i}",
                    Tags = new[] { $"tag{i}" }
                },
                Node = new Node
                {
                    Name = $"node{i}",
                    Address = $"10.0.0.{i}"
                }
            };
        }
        return entries;
    }

    private Node[] CreateNodes(int count)
    {
        var nodes = new Node[count];
        for (int i = 0; i < count; i++)
        {
            nodes[i] = new Node
            {
                Name = $"node{i}",
                Address = $"10.0.0.{i}"
            };
        }
        return nodes;
    }

    private List<Service> CreateServices(int count)
    {
        var services = new List<Service>();
        for (int i = 0; i < count; i++)
        {
            services.Add(new Service(
                $"my-service",
                new ServiceHostAndPort($"host{i}", 8000 + i),
                $"service-{i}",
                string.Empty,
                new[] { $"tag{i}" }));
        }
        return services;
    }

    #endregion
}
