using Consul;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Logging;
using Ocelot.Provider.Consul.Interfaces;
using Ocelot.Values;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class DefaultConsulServiceBuilderTests
{
    private readonly Mock<IHttpContextAccessor> _contextAccessor;
    private readonly Mock<IConsulClientFactory> _clientFactory;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<HttpContext> _httpContext;
    private readonly ConsulRegistryConfiguration _configuration;
    private readonly DefaultConsulServiceBuilder _serviceBuilder;

    public DefaultConsulServiceBuilderTests()
    {
        _contextAccessor = new Mock<IHttpContextAccessor>();
        _clientFactory = new Mock<IConsulClientFactory>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _httpContext = new Mock<HttpContext>();

        _loggerFactory
            .Setup(x => x.CreateLogger<DefaultConsulServiceBuilder>())
            .Returns(_logger.Object);

        _configuration = new ConsulRegistryConfiguration("http", "localhost", 8500, "my-service", null);

        var items = new Dictionary<object, object>
        {
            { nameof(ConsulRegistryConfiguration), _configuration }
        };

        _httpContext.Setup(x => x.Items).Returns(items);
        _contextAccessor.Setup(x => x.HttpContext).Returns(_httpContext.Object);

        _serviceBuilder = new DefaultConsulServiceBuilder(
            _contextAccessor.Object,
            _clientFactory.Object,
            _loggerFactory.Object);
    }

    #region IsValid Tests

    [Fact]
    public void IsValid_WithValidEntry_ShouldReturnTrue()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "192.168.1.1", 8080);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsValid_WithEmptyAddress_ShouldReturnFalse()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", string.Empty, 8080);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WithNullAddress_ShouldReturnFalse()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", null, 8080);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WithZeroPort_ShouldReturnFalse()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "192.168.1.1", 0);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WithNegativePort_ShouldReturnFalse()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "192.168.1.1", -1);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WithHttpPrefixInAddress_ShouldReturnFalse()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "http://192.168.1.1", 8080);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WithHttpsPrefixInAddress_ShouldReturnFalse()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "https://192.168.1.1", 8080);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WithInvalidEntry_ShouldLogWarning()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", string.Empty, 8080);

        // Act
        _serviceBuilder.IsValid(entry);

        // Assert
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void IsValid_WithHostnameAddress_ShouldReturnTrue()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "my-host.local", 8080);

        // Act
        var result = _serviceBuilder.IsValid(entry);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region BuildServices Tests

    [Fact]
    public void BuildServices_WithValidEntries_ShouldReturnServices()
    {
        // Arrange
        var entries = new[]
        {
            CreateServiceEntry("my-service", "host1", 8001),
            CreateServiceEntry("my-service", "host2", 8002)
        };
        var nodes = CreateNodes(2);

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public void BuildServices_WithNullEntries_ShouldThrowArgumentNullException()
    {
        // Arrange
        var nodes = CreateNodes(1);

        // Act
        var act = () => _serviceBuilder.BuildServices(null, nodes);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void BuildServices_WithEmptyEntries_ShouldReturnEmpty()
    {
        // Arrange
        var entries = Array.Empty<ServiceEntry>();
        var nodes = CreateNodes(1);

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void BuildServices_WithNodeAddress_ShouldUseNodeAddress()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "service-address", 8080);
        entry.Node = new Node { Name = "node-name", Address = "10.0.0.1" };
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].HostAndPort.DownstreamHost.Should().Be("node-name");
    }

    [Fact]
    public void BuildServices_WithServiceAddress_ShouldUseServiceAddressWhenNoNode()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "service-address", 8080);
        entry.Node = null;
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].HostAndPort.DownstreamHost.Should().Be("service-address");
    }

    [Fact]
    public void BuildServices_ShouldIncludePortInService()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "host1", 9999);
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].HostAndPort.DownstreamPort.Should().Be(9999);
    }

    [Fact]
    public void BuildServices_ShouldIncludeServiceName()
    {
        // Arrange
        var entry = CreateServiceEntry("test-service", "host1", 8080);
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Name.Should().Be("test-service");
    }

    [Fact]
    public void BuildServices_WithMultipleEntries_ShouldReturnAll()
    {
        // Arrange
        var entries = new[]
        {
            CreateServiceEntry("service", "host1", 8001),
            CreateServiceEntry("service", "host2", 8002),
            CreateServiceEntry("service", "host3", 8003)
        };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public void BuildServices_WithInvalidEntry_ShouldSkipEntry()
    {
        // Arrange
        var entries = new[]
        {
            CreateServiceEntry("service", "host1", 8001),
            CreateServiceEntry("service", string.Empty, 0), // invalid
            CreateServiceEntry("service", "host3", 8003)
        };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public void BuildServices_WithVersionTag_ShouldExtractVersion()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "host1", 8080);
        entry.Service.Tags = new[] { "version-1.0.0", "other-tag" };
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Version.Should().Be("1.0.0");
    }

    [Fact]
    public void BuildServices_WithoutVersionTag_ShouldReturnEmptyVersion()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "host1", 8080);
        entry.Service.Tags = new[] { "other-tag" };
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Version.Should().BeEmpty();
    }

    [Fact]
    public void BuildServices_WithNullTags_ShouldReturnEmptyVersion()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "host1", 8080);
        entry.Service.Tags = null;
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Version.Should().BeEmpty();
    }

    [Fact]
    public void BuildServices_ShouldIncludeTags()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "host1", 8080);
        entry.Service.Tags = new[] { "tag1", "tag2", "tag3" };
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Tags.Should().Contain("tag1");
        result[0].Tags.Should().Contain("tag2");
        result[0].Tags.Should().Contain("tag3");
    }

    [Fact]
    public void BuildServices_ShouldIncludeServiceId()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "host1", 8080);
        entry.Service.ID = "unique-service-id";
        var entries = new[] { entry };
        var nodes = Array.Empty<Node>();

        // Act
        var result = _serviceBuilder.BuildServices(entries, nodes).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Id.Should().Be("unique-service-id");
    }

    #endregion

    #region CreateService Tests

    [Fact]
    public void CreateService_WithValidEntryAndNode_ShouldReturnService()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "host1", 8080);
        var node = new Node { Name = "node-name", Address = "10.0.0.1" };

        // Act
        var result = _serviceBuilder.CreateService(entry, node);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("my-service");
        result.HostAndPort.DownstreamHost.Should().Be("node-name");
        result.HostAndPort.DownstreamPort.Should().Be(8080);
    }

    [Fact]
    public void CreateService_WithNullNode_ShouldUseServiceAddress()
    {
        // Arrange
        var entry = CreateServiceEntry("my-service", "service-host", 8080);

        // Act
        var result = _serviceBuilder.CreateService(entry, null);

        // Assert
        result.Should().NotBeNull();
        result.HostAndPort.DownstreamHost.Should().Be("service-host");
    }

    #endregion

    #region Helper Methods

    private ServiceEntry CreateServiceEntry(string serviceName, string address, int port)
    {
        return new ServiceEntry
        {
            Service = new AgentService
            {
                Service = serviceName,
                Address = address,
                Port = port,
                ID = $"service-{Guid.NewGuid()}",
                Tags = new[] { "default-tag" }
            },
            Node = new Node
            {
                Name = address,
                Address = address
            }
        };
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

    #endregion
}
