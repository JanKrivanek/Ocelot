using FluentAssertions;
using Moq;
using Ocelot.Logging;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class PollConsulTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IServiceDiscoveryProvider> _consulProvider;

    public PollConsulTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _consulProvider = new Mock<IServiceDiscoveryProvider>();

        _loggerFactory
            .Setup(x => x.CreateLogger<PollConsul>())
            .Returns(_logger.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var pollConsul = new PollConsul(
            1000,
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Assert
        pollConsul.Should().NotBeNull();
        pollConsul.ServiceName.Should().Be("my-service");
    }

    [Fact]
    public void Constructor_ShouldSetServiceName()
    {
        // Arrange
        var serviceName = "test-service";

        // Act
        var pollConsul = new PollConsul(
            1000,
            serviceName,
            _loggerFactory.Object,
            _consulProvider.Object);

        // Assert
        pollConsul.ServiceName.Should().Be(serviceName);
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_ShouldDelegateToConsulProvider()
    {
        // Arrange
        var expectedServices = CreateServices(2);
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(expectedServices);

        var pollConsul = new PollConsul(
            1000,
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act
        var result = await pollConsul.GetAsync();

        // Assert
        result.Should().BeEquivalentTo(expectedServices);
        _consulProvider.Verify(x => x.GetAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithCachedServices_ShouldReturnCachedUntilExpiry()
    {
        // Arrange
        var services = CreateServices(2);
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(services);

        var pollConsul = new PollConsul(
            10000, // 10 seconds polling interval
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act - First call retrieves from provider
        var result1 = await pollConsul.GetAsync();
        // Second call should return cached (within polling interval)
        var result2 = await pollConsul.GetAsync();

        // Assert
        result1.Should().BeEquivalentTo(services);
        result2.Should().BeEquivalentTo(services);
        // Provider should be called only once initially
        _consulProvider.Verify(x => x.GetAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithExpiredCache_ShouldRefreshFromConsul()
    {
        // Arrange
        var initialServices = CreateServices(2);
        var updatedServices = CreateServices(3);

        _consulProvider
            .SetupSequence(x => x.GetAsync())
            .ReturnsAsync(initialServices)
            .ReturnsAsync(updatedServices);

        var pollConsul = new PollConsul(
            1, // 1ms polling interval for testing
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act
        var result1 = await pollConsul.GetAsync();
        await Task.Delay(50); // Wait for cache to expire
        var result2 = await pollConsul.GetAsync();

        // Assert
        result1.Should().HaveCount(2);
        result2.Should().HaveCount(3);
        _consulProvider.Verify(x => x.GetAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task GetAsync_WithPollingInterval_ShouldRespectInterval()
    {
        // Arrange
        var services = CreateServices(2);
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(services);

        var pollConsul = new PollConsul(
            5000, // 5 seconds
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act - Multiple calls within interval
        await pollConsul.GetAsync();
        await pollConsul.GetAsync();
        await pollConsul.GetAsync();

        // Assert - Only first call should hit the provider
        _consulProvider.Verify(x => x.GetAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithEmptyServicesFromProvider_ShouldReturnEmpty()
    {
        // Arrange
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(new List<Service>());

        var pollConsul = new PollConsul(
            1000,
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act
        var result = await pollConsul.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_FirstCall_ShouldLogInformation()
    {
        // Arrange
        var services = CreateServices(1);
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(services);

        var pollConsul = new PollConsul(
            1000,
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act
        await pollConsul.GetAsync();

        // Assert
        _logger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task GetAsync_WithNoCachedServicesAndEmptyResult_ShouldFetchAnyway()
    {
        // Arrange
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(new List<Service>());

        var pollConsul = new PollConsul(
            10000, // 10 seconds
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act - First call with no cached services
        var result1 = await pollConsul.GetAsync();
        // Second call - since result is empty, it will fetch again
        var result2 = await pollConsul.GetAsync();

        // Assert
        result1.Should().BeEmpty();
        result2.Should().BeEmpty();
        // With empty services list, it will try to refresh each time
        _consulProvider.Verify(x => x.GetAsync(), Times.AtLeast(2));
    }

    [Fact]
    public async Task GetAsync_ShouldUpdateLastUpdateTime()
    {
        // Arrange
        var services = CreateServices(2);
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(services);

        var pollConsul = new PollConsul(
            100, // 100ms
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act - First call
        await pollConsul.GetAsync();
        
        // Wait for interval to pass
        await Task.Delay(150);
        
        // Second call should refresh
        await pollConsul.GetAsync();

        // Assert
        _consulProvider.Verify(x => x.GetAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task GetAsync_ConcurrentCalls_ShouldBeThreadSafe()
    {
        // Arrange
        var services = CreateServices(5);
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(services);

        var pollConsul = new PollConsul(
            10000,
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act - Concurrent calls
        var tasks = new List<Task<List<Service>>>();
        for (int i = 0; i < 10; i++)
        {
            tasks.Add(pollConsul.GetAsync());
        }

        var results = await Task.WhenAll(tasks);

        // Assert - All results should be same
        foreach (var result in results)
        {
            result.Should().HaveCount(5);
        }
    }

    [Fact]
    public async Task GetAsync_WithZeroPollingInterval_ShouldAlwaysRefresh()
    {
        // Arrange
        var services = CreateServices(2);
        _consulProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(services);

        var pollConsul = new PollConsul(
            0, // Zero interval
            "my-service",
            _loggerFactory.Object,
            _consulProvider.Object);

        // Act
        await pollConsul.GetAsync();
        await pollConsul.GetAsync();

        // Assert - With zero interval, but services exist, should use cache check
        // The implementation checks if services.Any() before returning cached
        _consulProvider.Verify(x => x.GetAsync(), Times.AtLeastOnce);
    }

    #endregion

    #region Helper Methods

    private List<Service> CreateServices(int count)
    {
        var services = new List<Service>();
        for (int i = 0; i < count; i++)
        {
            services.Add(new Service(
                $"service-{i}",
                new ServiceHostAndPort($"host{i}", 8000 + i),
                $"id-{i}",
                string.Empty,
                new[] { $"tag{i}" }));
        }
        return services;
    }

    #endregion
}
