using FluentAssertions;
using Moq;
using Ocelot.Values;
using Steeltoe.Common.Discovery;
using Steeltoe.Discovery;
using Xunit;

namespace Ocelot.Provider.Eureka.UnitTests;

public class EurekaTests
{
    private readonly Mock<IDiscoveryClient> _discoveryClient;

    public EurekaTests()
    {
        _discoveryClient = new Mock<IDiscoveryClient>();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange
        var serviceName = "test-service";

        // Act
        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Assert
        eureka.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullServiceName_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new Eureka(null, _discoveryClient.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("serviceName");
    }

    [Fact]
    public void Constructor_WithNullClient_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => new Eureka("test-service", null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("client");
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_WithRegisteredServices_ShouldReturnServices()
    {
        // Arrange
        var serviceName = "test-service";
        var instances = CreateServiceInstances(serviceName, 2);
        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(instances);

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAsync_WithNoServices_ShouldReturnEmptyList()
    {
        // Arrange
        var serviceName = "test-service";
        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(new List<IServiceInstance>());

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_WithNullInstances_ShouldReturnEmptyList()
    {
        // Arrange
        var serviceName = "test-service";
        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns((IList<IServiceInstance>)null);

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_WithMultipleInstances_ShouldReturnAll()
    {
        // Arrange
        var serviceName = "test-service";
        var instances = CreateServiceInstances(serviceName, 5);
        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(instances);

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetAsync_ShouldUseCorrectServiceName()
    {
        // Arrange
        var serviceName = "my-specific-service";
        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(new List<IServiceInstance>());

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        await eureka.GetAsync();

        // Assert
        _discoveryClient.Verify(x => x.GetInstances(serviceName), Times.Once);
    }

    [Fact]
    public async Task GetAsync_ShouldBuildServicesCorrectly()
    {
        // Arrange
        var serviceName = "test-service";
        var mockInstance = new Mock<IServiceInstance>();
        mockInstance.Setup(x => x.ServiceId).Returns("service-id");
        mockInstance.Setup(x => x.Host).Returns("localhost");
        mockInstance.Setup(x => x.Port).Returns(8080);
        mockInstance.Setup(x => x.Uri).Returns(new Uri("http://localhost:8080"));

        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(new List<IServiceInstance> { mockInstance.Object });

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.Should().HaveCount(1);
        var service = result.First();
        service.Name.Should().Be("service-id");
        service.HostAndPort.DownstreamHost.Should().Be("localhost");
        service.HostAndPort.DownstreamPort.Should().Be(8080);
        service.HostAndPort.Scheme.Should().Be("http");
    }

    [Fact]
    public async Task GetAsync_ShouldIncludeHostInService()
    {
        // Arrange
        var serviceName = "test-service";
        var mockInstance = new Mock<IServiceInstance>();
        mockInstance.Setup(x => x.ServiceId).Returns("service-id");
        mockInstance.Setup(x => x.Host).Returns("api.example.com");
        mockInstance.Setup(x => x.Port).Returns(443);
        mockInstance.Setup(x => x.Uri).Returns(new Uri("https://api.example.com:443"));

        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(new List<IServiceInstance> { mockInstance.Object });

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.First().HostAndPort.DownstreamHost.Should().Be("api.example.com");
    }

    [Fact]
    public async Task GetAsync_ShouldIncludePortInService()
    {
        // Arrange
        var serviceName = "test-service";
        var mockInstance = new Mock<IServiceInstance>();
        mockInstance.Setup(x => x.ServiceId).Returns("service-id");
        mockInstance.Setup(x => x.Host).Returns("localhost");
        mockInstance.Setup(x => x.Port).Returns(9090);
        mockInstance.Setup(x => x.Uri).Returns(new Uri("http://localhost:9090"));

        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(new List<IServiceInstance> { mockInstance.Object });

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.First().HostAndPort.DownstreamPort.Should().Be(9090);
    }

    [Fact]
    public async Task GetAsync_WithHttpsScheme_ShouldIncludeSchemeInService()
    {
        // Arrange
        var serviceName = "test-service";
        var mockInstance = new Mock<IServiceInstance>();
        mockInstance.Setup(x => x.ServiceId).Returns("service-id");
        mockInstance.Setup(x => x.Host).Returns("localhost");
        mockInstance.Setup(x => x.Port).Returns(443);
        mockInstance.Setup(x => x.Uri).Returns(new Uri("https://localhost:443"));

        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(new List<IServiceInstance> { mockInstance.Object });

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.First().HostAndPort.Scheme.Should().Be("https");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(10)]
    public async Task GetAsync_WithVariousInstanceCounts_ShouldReturnCorrectCount(int count)
    {
        // Arrange
        var serviceName = "test-service";
        var instances = CreateServiceInstances(serviceName, count);
        _discoveryClient
            .Setup(x => x.GetInstances(serviceName))
            .Returns(instances);

        var eureka = new Eureka(serviceName, _discoveryClient.Object);

        // Act
        var result = await eureka.GetAsync();

        // Assert
        result.Should().HaveCount(count);
    }

    #endregion

    #region Helper Methods

    private static IList<IServiceInstance> CreateServiceInstances(string serviceName, int count)
    {
        var instances = new List<IServiceInstance>();
        for (var i = 0; i < count; i++)
        {
            var mockInstance = new Mock<IServiceInstance>();
            mockInstance.Setup(x => x.ServiceId).Returns($"{serviceName}-{i}");
            mockInstance.Setup(x => x.Host).Returns($"host{i}.example.com");
            mockInstance.Setup(x => x.Port).Returns(8080 + i);
            mockInstance.Setup(x => x.Uri).Returns(new Uri($"http://host{i}.example.com:{8080 + i}"));
            instances.Add(mockInstance.Object);
        }
        return instances;
    }

    #endregion
}
