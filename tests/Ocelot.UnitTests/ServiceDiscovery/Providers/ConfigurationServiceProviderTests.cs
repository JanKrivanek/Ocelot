using FluentAssertions;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.ServiceDiscovery.Providers;

/// <summary>
/// Tests for <see cref="ConfigurationServiceProvider"/>.
/// </summary>
public class ConfigurationServiceProviderTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithServices_ShouldStoreServices()
    {
        // Arrange
        var services = new List<Service>
        {
            CreateService("service1", "host1", 5000),
            CreateService("service2", "host2", 5001)
        };

        // Act
        var provider = new ConfigurationServiceProvider(services);

        // Assert
        provider.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithEmptyList_ShouldAcceptEmptyList()
    {
        // Arrange
        var services = new List<Service>();

        // Act
        var provider = new ConfigurationServiceProvider(services);

        // Assert
        provider.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNull_ShouldAcceptNull()
    {
        // Arrange & Act
        var provider = new ConfigurationServiceProvider(null);

        // Assert
        provider.Should().NotBeNull();
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_ShouldReturnStoredServices()
    {
        // Arrange
        var services = new List<Service>
        {
            CreateService("service1", "host1", 5000),
            CreateService("service2", "host2", 5001)
        };
        var provider = new ConfigurationServiceProvider(services);

        // Act
        var result = await provider.GetAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
        result[0].Name.Should().Be("service1");
        result[1].Name.Should().Be("service2");
    }

    [Fact]
    public async Task GetAsync_WithEmptyServices_ShouldReturnEmptyList()
    {
        // Arrange
        var provider = new ConfigurationServiceProvider(new List<Service>());

        // Act
        var result = await provider.GetAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_CalledMultipleTimes_ShouldReturnSameServices()
    {
        // Arrange
        var services = new List<Service>
        {
            CreateService("service1", "host1", 5000)
        };
        var provider = new ConfigurationServiceProvider(services);

        // Act
        var result1 = await provider.GetAsync();
        var result2 = await provider.GetAsync();
        var result3 = await provider.GetAsync();

        // Assert
        result1.Should().BeSameAs(result2);
        result2.Should().BeSameAs(result3);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnCompleteServiceInformation()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("myhost", 8080, "https");
        var tags = new List<string> { "tag1", "tag2" };
        var service = new Service("my-service", hostAndPort, "service-id", "1.0.0", tags);
        var provider = new ConfigurationServiceProvider(new List<Service> { service });

        // Act
        var result = await provider.GetAsync();

        // Assert
        result.Should().ContainSingle();
        var returnedService = result[0];
        returnedService.Name.Should().Be("my-service");
        returnedService.Id.Should().Be("service-id");
        returnedService.Version.Should().Be("1.0.0");
        returnedService.Tags.Should().BeEquivalentTo(tags);
        returnedService.HostAndPort.DownstreamHost.Should().Be("myhost");
        returnedService.HostAndPort.DownstreamPort.Should().Be(8080);
        returnedService.HostAndPort.Scheme.Should().Be("https");
    }

    [Fact]
    public async Task GetAsync_ReturnsSameReference_AsProvidedList()
    {
        // Arrange
        var services = new List<Service>
        {
            CreateService("service1", "host1", 5000)
        };
        var provider = new ConfigurationServiceProvider(services);

        // Act
        var result = await provider.GetAsync();

        // Assert
        result.Should().BeSameAs(services);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(100)]
    public async Task GetAsync_WithVariousServiceCounts_ShouldReturnCorrectCount(int serviceCount)
    {
        // Arrange
        var services = Enumerable.Range(1, serviceCount)
            .Select(i => CreateService($"service{i}", $"host{i}", 5000 + i))
            .ToList();
        var provider = new ConfigurationServiceProvider(services);

        // Act
        var result = await provider.GetAsync();

        // Assert
        result.Should().HaveCount(serviceCount);
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void Class_ShouldImplementIServiceDiscoveryProvider()
    {
        // Arrange & Act
        var provider = new ConfigurationServiceProvider(new List<Service>());

        // Assert
        provider.Should().BeAssignableTo<IServiceDiscoveryProvider>();
    }

    [Fact]
    public async Task GetAsync_ShouldReturnTask()
    {
        // Arrange
        var provider = new ConfigurationServiceProvider(new List<Service>());

        // Act
        var task = provider.GetAsync();

        // Assert
        task.Should().NotBeNull();
        task.Should().BeOfType<Task<List<Service>>>();
        await task; // Ensure it completes
    }

    #endregion

    #region Helper Methods

    private static Service CreateService(string name, string host, int port, string scheme = "http")
    {
        return new Service(
            name,
            new ServiceHostAndPort(host, port, scheme),
            $"{name}-id",
            "1.0.0",
            Enumerable.Empty<string>());
    }

    #endregion
}
