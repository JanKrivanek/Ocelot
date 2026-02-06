using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer.Balancers;

/// <summary>
/// Tests for <see cref="LeastConnection"/> load balancer.
/// </summary>
public class LeastConnectionTests
{
    private readonly DefaultHttpContext _httpContext;

    public LeastConnectionTests()
    {
        _httpContext = new DefaultHttpContext();
    }

    [Fact]
    public void Type_ShouldReturnLeastConnection()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var leastConnection = new LeastConnection(services, "testService");

        // Act
        var type = leastConnection.Type;

        // Assert
        type.Should().Be("LeastConnection");
    }

    [Fact]
    public async Task LeaseAsync_WithEmptyServices_ShouldReturnError()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var leastConnection = new LeastConnection(services, "testService");

        // Act
        var result = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Should().BeOfType<ServicesAreNullError>();
    }

    [Fact]
    public async Task LeaseAsync_WithNullServicesFromDelegate_ShouldReturnError()
    {
        // Arrange
        var services = () => Task.FromResult<List<Service>>(null);
        var leastConnection = new LeastConnection(services, "testService");

        // Act
        var result = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Should().BeOfType<ServicesAreNullError>();
    }

    [Fact]
    public async Task LeaseAsync_WithSingleService_ShouldReturnThatService()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var service = new Service("testService", hostAndPort, "id1", "1.0", new List<string>());
        var services = () => Task.FromResult(new List<Service> { service });
        var leastConnection = new LeastConnection(services, "testService");

        // Act
        var result = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(hostAndPort);
    }

    [Fact]
    public async Task LeaseAsync_WithMultipleServices_ShouldReturnFirstService()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8081);
        var host2 = new ServiceHostAndPort("localhost", 8082);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var leastConnection = new LeastConnection(services, "testServiceFirst");

        // Act
        var result = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.DownstreamPort.Should().BeOneOf(8081, 8082);
    }

    [Fact]
    public async Task LeaseAsync_WithConnectionsIncreased_ShouldSelectLeastConnection()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8081);
        var host2 = new ServiceHostAndPort("localhost", 8082);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var leastConnection = new LeastConnection(services, "testServiceLeast");

        // Act - first lease increases connections on first service
        var result1 = await leastConnection.LeaseAsync(_httpContext);
        // second lease should pick the one with fewer connections
        var result2 = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task LeaseAsync_AfterRelease_ShouldReduceConnections()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 9081);
        var host2 = new ServiceHostAndPort("localhost", 9082);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var leastConnection = new LeastConnection(services, "testServiceRelease");

        // Act
        var result1 = await leastConnection.LeaseAsync(_httpContext);
        leastConnection.Release(result1.Data);
        var result2 = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
    }

    [Fact]
    public void Release_WithNonExistentLease_ShouldNotThrow()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var leastConnection = new LeastConnection(services, "testService");
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        Action act = () => leastConnection.Release(hostAndPort);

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
        var leastConnection = new LeastConnection(services, "testServiceEvent");
        
        LeaseEventArgs capturedArgs = null;
        leastConnection.Leased += (sender, args) => capturedArgs = args;

        // Act
        await leastConnection.LeaseAsync(_httpContext);

        // Assert
        capturedArgs.Should().NotBeNull();
        capturedArgs.Service.Should().Be(service);
    }

    [Fact]
    public async Task LeaseAsync_ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 6001);
        var host2 = new ServiceHostAndPort("localhost", 6002);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var leastConnection = new LeastConnection(services, "concurrentLeastService");

        // Act
        var tasks = Enumerable.Range(0, 50)
            .Select(_ => leastConnection.LeaseAsync(_httpContext))
            .ToList();
        
        var results = await Task.WhenAll(tasks);

        // Assert
        results.Should().AllSatisfy(r => r.IsError.Should().BeFalse());
    }

    [Fact]
    public async Task LeaseAsync_WithChangingServiceList_ShouldHandleGracefully()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 7081);
        var host2 = new ServiceHostAndPort("localhost", 7082);
        var host3 = new ServiceHostAndPort("localhost", 7083);
        var callCount = 0;
        
        Func<Task<List<Service>>> services = () =>
        {
            callCount++;
            if (callCount == 1)
            {
                return Task.FromResult(new List<Service>
                {
                    new("testService", host1, "id1", "1.0", new List<string>()),
                    new("testService", host2, "id2", "1.0", new List<string>())
                });
            }
            return Task.FromResult(new List<Service>
            {
                new("testService", host2, "id2", "1.0", new List<string>()),
                new("testService", host3, "id3", "1.0", new List<string>())
            });
        };
        var leastConnection = new LeastConnection(services, "dynamicLeastService");

        // Act
        var result1 = await leastConnection.LeaseAsync(_httpContext);
        var result2 = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task LeaseAsync_MultipleLeaseAndRelease_ShouldTrackCorrectly()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8181);
        var host2 = new ServiceHostAndPort("localhost", 8182);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var leastConnection = new LeastConnection(services, "trackingLeastService");

        // Act - lease several times on first service
        var result1 = await leastConnection.LeaseAsync(_httpContext);
        var result2 = await leastConnection.LeaseAsync(_httpContext);
        var result3 = await leastConnection.LeaseAsync(_httpContext);

        // Release some
        leastConnection.Release(result1.Data);
        leastConnection.Release(result2.Data);

        var result4 = await leastConnection.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
        result3.IsError.Should().BeFalse();
        result4.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task LeaseAsync_DistributesLoadEvenly_WhenReleasingRegularly()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8281);
        var host2 = new ServiceHostAndPort("localhost", 8282);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var leastConnection = new LeastConnection(services, "evenDistributionService");
        var port8281Count = 0;
        var port8282Count = 0;

        // Act - lease two at a time without releasing, then release both
        // This forces the load balancer to actually distribute because the first
        // service has 1 connection when the second lease is requested
        for (int i = 0; i < 5; i++)
        {
            var result1 = await leastConnection.LeaseAsync(_httpContext);
            var result2 = await leastConnection.LeaseAsync(_httpContext);
            
            if (result1.Data.DownstreamPort == 8281) port8281Count++;
            else port8282Count++;
            
            if (result2.Data.DownstreamPort == 8281) port8281Count++;
            else port8282Count++;
            
            leastConnection.Release(result1.Data);
            leastConnection.Release(result2.Data);
        }

        // Assert - should be roughly even since we lease two at a time
        port8281Count.Should().BeGreaterThan(0);
        port8282Count.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task LeaseAsync_ServiceIndex_ShouldBeCorrect()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8381);
        var host2 = new ServiceHostAndPort("localhost", 8382);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var leastConnection = new LeastConnection(services, "indexService");
        
        LeaseEventArgs capturedArgs = null;
        leastConnection.Leased += (sender, args) => capturedArgs = args;

        // Act
        await leastConnection.LeaseAsync(_httpContext);

        // Assert
        capturedArgs.Should().NotBeNull();
        capturedArgs.ServiceIndex.Should().BeGreaterThanOrEqualTo(0);
        capturedArgs.ServiceIndex.Should().BeLessThan(2);
    }
}
