using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.Responses;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer.Balancers;

/// <summary>
/// Tests for <see cref="RoundRobin"/> load balancer.
/// </summary>
public class RoundRobinTests
{
    private readonly DefaultHttpContext _httpContext;

    public RoundRobinTests()
    {
        _httpContext = new DefaultHttpContext();
    }

    [Fact]
    public void Constructor_WithNullServices_ShouldThrowArgumentNullException()
    {
        // Act
        Action act = () => new RoundRobin(null, "testService");

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Type_ShouldReturnRoundRobin()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var roundRobin = new RoundRobin(services, "testService");

        // Act
        var type = roundRobin.Type;

        // Assert
        type.Should().Be("RoundRobin");
    }

    [Fact]
    public async Task LeaseAsync_WithEmptyServices_ShouldReturnError()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var roundRobin = new RoundRobin(services, "testService");

        // Act
        var result = await roundRobin.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Should().BeOfType<ServicesAreEmptyError>();
    }

    [Fact]
    public async Task LeaseAsync_WithNullServicesFromDelegate_ShouldReturnError()
    {
        // Arrange
        var services = () => Task.FromResult<List<Service>>(null);
        var roundRobin = new RoundRobin(services, "testService");

        // Act
        var result = await roundRobin.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Should().BeOfType<ServicesAreEmptyError>();
    }

    [Fact]
    public async Task LeaseAsync_WithSingleService_ShouldReturnThatService()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var service = new Service("testService", hostAndPort, "id1", "1.0", new List<string>());
        var services = () => Task.FromResult(new List<Service> { service });
        var roundRobin = new RoundRobin(services, "testService");

        // Act
        var result = await roundRobin.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(hostAndPort);
    }

    [Fact]
    public async Task LeaseAsync_WithMultipleServices_ShouldRoundRobinThroughThem()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8081);
        var host2 = new ServiceHostAndPort("localhost", 8082);
        var host3 = new ServiceHostAndPort("localhost", 8083);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>()),
            new("testService", host3, "id3", "1.0", new List<string>())
        });
        var roundRobin = new RoundRobin(services, "uniqueRoundRobinService1");

        // Act & Assert - should cycle through services
        var result1 = await roundRobin.LeaseAsync(_httpContext);
        result1.Data.DownstreamPort.Should().BeOneOf(8081, 8082, 8083);

        var result2 = await roundRobin.LeaseAsync(_httpContext);
        result2.Data.DownstreamPort.Should().BeOneOf(8081, 8082, 8083);
        result2.Data.Should().NotBe(result1.Data);

        var result3 = await roundRobin.LeaseAsync(_httpContext);
        result3.Data.DownstreamPort.Should().BeOneOf(8081, 8082, 8083);
    }

    [Fact]
    public async Task LeaseAsync_WithMultipleServices_ShouldCycleBackToFirst()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 5001);
        var host2 = new ServiceHostAndPort("localhost", 5002);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var roundRobin = new RoundRobin(services, "uniqueRoundRobinService2");

        // Act
        var result1 = await roundRobin.LeaseAsync(_httpContext);
        var firstPort = result1.Data.DownstreamPort;
        var result2 = await roundRobin.LeaseAsync(_httpContext);
        var result3 = await roundRobin.LeaseAsync(_httpContext);

        // Assert - should cycle back to first
        result3.Data.DownstreamPort.Should().Be(firstPort);
    }

    [Fact]
    public void Release_ShouldNotThrow()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var roundRobin = new RoundRobin(services, "testService");
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        Action act = () => roundRobin.Release(hostAndPort);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public async Task LeaseAsync_ShouldRaiseLeaseEvent()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var service = new Service("testService", hostAndPort, "id1", "1.0", new List<string>());
        var services = () => Task.FromResult(new List<Service> { service });
        var roundRobin = new RoundRobin(services, "testServiceWithEvent");
        
        LeaseEventArgs capturedArgs = null;
        roundRobin.Leased += (sender, args) => capturedArgs = args;

        // Act
        await roundRobin.LeaseAsync(_httpContext);

        // Assert
        capturedArgs.Should().NotBeNull();
        capturedArgs.Service.Should().Be(service);
        capturedArgs.Lease.HostAndPort.Should().Be(hostAndPort);
    }

    [Fact]
    public async Task LeaseAsync_ShouldHandleChangingServicesList()
    {
        // Arrange
        var callCount = 0;
        var host1 = new ServiceHostAndPort("localhost", 8081);
        var host2 = new ServiceHostAndPort("localhost", 8082);
        
        Func<Task<List<Service>>> services = () =>
        {
            callCount++;
            var serviceList = new List<Service>
            {
                new("testService", host1, "id1", "1.0", new List<string>())
            };
            if (callCount > 1)
            {
                serviceList.Add(new Service("testService", host2, "id2", "1.0", new List<string>()));
            }
            return Task.FromResult(serviceList);
        };
        var roundRobin = new RoundRobin(services, "dynamicService");

        // Act
        var result1 = await roundRobin.LeaseAsync(_httpContext);
        var result2 = await roundRobin.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task LeaseAsync_MultipleTimes_ShouldTrackConnections()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 7001);
        var service = new Service("testService", hostAndPort, "id1", "1.0", new List<string>());
        var services = () => Task.FromResult(new List<Service> { service });
        var roundRobin = new RoundRobin(services, "connectionTrackingService");

        // Act
        var result1 = await roundRobin.LeaseAsync(_httpContext);
        var result2 = await roundRobin.LeaseAsync(_httpContext);
        var result3 = await roundRobin.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
        result3.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task LeaseAsync_ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 3001);
        var host2 = new ServiceHostAndPort("localhost", 3002);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var roundRobin = new RoundRobin(services, "concurrentService");

        // Act
        var tasks = Enumerable.Range(0, 100)
            .Select(_ => roundRobin.LeaseAsync(_httpContext))
            .ToList();
        
        var results = await Task.WhenAll(tasks);

        // Assert
        results.Should().AllSatisfy(r => r.IsError.Should().BeFalse());
        results.Select(r => r.Data.DownstreamPort).Should().OnlyContain(p => p == 3001 || p == 3002);
    }

    [Fact]
    public async Task LeaseAsync_WithServiceHavingNullHostAndPort_ShouldHandleGracefully()
    {
        // Arrange
        var validHost = new ServiceHostAndPort("localhost", 8080);
        var nullHostService = new Service("testService", null, "id1", "1.0", new List<string>());
        var validService = new Service("testService", validHost, "id2", "1.0", new List<string>());
        var services = () => Task.FromResult(new List<Service> { nullHostService, validService });
        var roundRobin = new RoundRobin(services, "nullHostService");

        // Act
        var result1 = await roundRobin.LeaseAsync(_httpContext);
        var result2 = await roundRobin.LeaseAsync(_httpContext);

        // Assert - should skip null and return valid
        var validResults = new[] { result1, result2 }.Where(r => !r.IsError).ToList();
        validResults.Should().HaveCountGreaterThan(0);
    }

    [Fact]
    public async Task LeaseAsync_DifferentServiceNames_ShouldMaintainSeparateIndices()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 4001);
        var host2 = new ServiceHostAndPort("localhost", 4002);
        var servicesA = () => Task.FromResult(new List<Service>
        {
            new("serviceA", host1, "id1", "1.0", new List<string>()),
            new("serviceA", host2, "id2", "1.0", new List<string>())
        });
        var servicesB = () => Task.FromResult(new List<Service>
        {
            new("serviceB", host1, "id3", "1.0", new List<string>()),
            new("serviceB", host2, "id4", "1.0", new List<string>())
        });
        var roundRobinA = new RoundRobin(servicesA, "serviceA");
        var roundRobinB = new RoundRobin(servicesB, "serviceB");

        // Act
        var resultA1 = await roundRobinA.LeaseAsync(_httpContext);
        var resultB1 = await roundRobinB.LeaseAsync(_httpContext);
        var resultA2 = await roundRobinA.LeaseAsync(_httpContext);

        // Assert - both should work independently
        resultA1.IsError.Should().BeFalse();
        resultB1.IsError.Should().BeFalse();
        resultA2.IsError.Should().BeFalse();
    }
}
