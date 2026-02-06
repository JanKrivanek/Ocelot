using FluentAssertions;
using Ocelot.ServiceDiscovery.Configuration;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.ServiceDiscovery.Providers;

/// <summary>
/// Tests for <see cref="ServiceFabricServiceDiscoveryProvider"/>.
/// </summary>
public class ServiceFabricServiceDiscoveryProviderTests
{
    #region Type Constant Tests

    [Fact]
    public void Type_ShouldBeServiceFabric()
    {
        // Assert
        ServiceFabricServiceDiscoveryProvider.Type.Should().Be("ServiceFabric");
    }

    #endregion

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidConfiguration_ShouldCreateInstance()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("fabric-host", 19080, "my-service");

        // Act
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Assert
        provider.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullConfiguration_ShouldAcceptNull()
    {
        // Arrange & Act
        // Note: This is testing current behavior - might throw NullReferenceException on GetAsync
        var provider = new ServiceFabricServiceDiscoveryProvider(null);

        // Assert
        provider.Should().NotBeNull();
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_ShouldReturnSingleService()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("fabric-host", 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().ContainSingle();
    }

    [Fact]
    public async Task GetAsync_ShouldReturnServiceWithCorrectHostAndPort()
    {
        // Arrange
        const string expectedHost = "fabric-host";
        const int expectedPort = 19080;
        var config = new ServiceFabricConfiguration(expectedHost, expectedPort, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.HostAndPort.DownstreamHost.Should().Be(expectedHost);
        service.HostAndPort.DownstreamPort.Should().Be(expectedPort);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnServiceWithCorrectName()
    {
        // Arrange
        const string expectedServiceName = "my-fabric-service";
        var config = new ServiceFabricConfiguration("host", 19080, expectedServiceName);
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.Name.Should().Be(expectedServiceName);
    }

    [Theory]
    [InlineData("localhost", 8080, "service1")]
    [InlineData("fabric-cluster.azure.com", 19080, "MyApp/MyService")]
    [InlineData("192.168.1.100", 443, "namespace/app/service")]
    public async Task GetAsync_WithVariousConfigurations_ShouldReturnCorrectService(string host, int port, string serviceName)
    {
        // Arrange
        var config = new ServiceFabricConfiguration(host, port, serviceName);
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.HostAndPort.DownstreamHost.Should().Be(host);
        service.HostAndPort.DownstreamPort.Should().Be(port);
        service.Name.Should().Be(serviceName);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnServiceWithEmptyTags()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.Tags.Should().NotBeNull();
        service.Tags.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_ShouldReturnServiceWithPlaceholderIdAndVersion()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.Id.Should().Be("doesnt matter with service fabric");
        service.Version.Should().Be("doesnt matter with service fabric");
    }

    [Fact]
    public async Task GetAsync_CalledMultipleTimes_ShouldReturnConsistentResults()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result1 = await provider.GetAsync();
        var result2 = await provider.GetAsync();
        var result3 = await provider.GetAsync();

        // Assert
        result1.Should().BeEquivalentTo(result2);
        result2.Should().BeEquivalentTo(result3);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNewListEachTime()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result1 = await provider.GetAsync();
        var result2 = await provider.GetAsync();

        // Assert
        // Each call creates a new list (not the same reference)
        result1.Should().NotBeSameAs(result2);
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void Class_ShouldImplementIServiceDiscoveryProvider()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, "my-service");

        // Act
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Assert
        provider.Should().BeAssignableTo<IServiceDiscoveryProvider>();
    }

    [Fact]
    public async Task GetAsync_ShouldReturnTask()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var task = provider.GetAsync();

        // Assert
        task.Should().NotBeNull();
        task.Should().BeOfType<Task<List<Service>>>();
        await task; // Ensure it completes
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task GetAsync_WithEmptyServiceName_ShouldReturnServiceWithEmptyName()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, string.Empty);
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.Name.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_WithEmptyHostName_ShouldReturnServiceWithEmptyHost()
    {
        // Arrange
        var config = new ServiceFabricConfiguration(string.Empty, 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.HostAndPort.DownstreamHost.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_WithZeroPort_ShouldReturnServiceWithZeroPort()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 0, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.HostAndPort.DownstreamPort.Should().Be(0);
    }

    [Fact]
    public async Task GetAsync_WithNegativePort_ShouldReturnServiceWithNegativePort()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", -1, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        service.HostAndPort.DownstreamPort.Should().Be(-1);
    }

    [Fact]
    public async Task GetAsync_HostAndPort_ShouldNotHaveScheme()
    {
        // Arrange
        var config = new ServiceFabricConfiguration("host", 19080, "my-service");
        var provider = new ServiceFabricServiceDiscoveryProvider(config);

        // Act
        var result = await provider.GetAsync();

        // Assert
        var service = result.Single();
        // ServiceFabricServiceDiscoveryProvider uses the 2-arg constructor which doesn't set scheme
        service.HostAndPort.Scheme.Should().BeNull();
    }

    #endregion
}
