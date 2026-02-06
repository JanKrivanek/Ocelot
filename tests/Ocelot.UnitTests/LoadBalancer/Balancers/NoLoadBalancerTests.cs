using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer.Balancers;

/// <summary>
/// Tests for <see cref="NoLoadBalancer"/>.
/// </summary>
public class NoLoadBalancerTests
{
    private readonly DefaultHttpContext _httpContext;

    public NoLoadBalancerTests()
    {
        _httpContext = new DefaultHttpContext();
    }

    [Fact]
    public void Type_ShouldReturnNoLoadBalancer()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var type = noLoadBalancer.Type;

        // Assert
        type.Should().Be("NoLoadBalancer");
    }

    [Fact]
    public async Task LeaseAsync_WithEmptyServices_ShouldReturnError()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var result = await noLoadBalancer.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Should().BeOfType<ServicesAreEmptyError>();
    }

    [Fact]
    public async Task LeaseAsync_WithNullServices_ShouldReturnError()
    {
        // Arrange
        var services = () => Task.FromResult<List<Service>>(null);
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var result = await noLoadBalancer.LeaseAsync(_httpContext);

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
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var result = await noLoadBalancer.LeaseAsync(_httpContext);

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
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var result = await noLoadBalancer.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(host1);
    }

    [Fact]
    public async Task LeaseAsync_MultipleTimes_ShouldAlwaysReturnFirstService()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8081);
        var host2 = new ServiceHostAndPort("localhost", 8082);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>()),
            new("testService", host2, "id2", "1.0", new List<string>())
        });
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var result1 = await noLoadBalancer.LeaseAsync(_httpContext);
        var result2 = await noLoadBalancer.LeaseAsync(_httpContext);
        var result3 = await noLoadBalancer.LeaseAsync(_httpContext);

        // Assert
        result1.Data.Should().Be(host1);
        result2.Data.Should().Be(host1);
        result3.Data.Should().Be(host1);
    }

    [Fact]
    public void Release_ShouldNotThrow()
    {
        // Arrange
        var services = () => Task.FromResult(new List<Service>());
        var noLoadBalancer = new NoLoadBalancer(services);
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        Action act = () => noLoadBalancer.Release(hostAndPort);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public async Task LeaseAsync_ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        var host1 = new ServiceHostAndPort("localhost", 8081);
        var services = () => Task.FromResult(new List<Service>
        {
            new("testService", host1, "id1", "1.0", new List<string>())
        });
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var tasks = Enumerable.Range(0, 100)
            .Select(_ => noLoadBalancer.LeaseAsync(_httpContext))
            .ToList();
        
        var results = await Task.WhenAll(tasks);

        // Assert
        results.Should().AllSatisfy(r =>
        {
            r.IsError.Should().BeFalse();
            r.Data.Should().Be(host1);
        });
    }

    [Fact]
    public async Task LeaseAsync_WithServiceHavingScheme_ShouldReturnWithScheme()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 443, "https");
        var service = new Service("testService", hostAndPort, "id1", "1.0", new List<string>());
        var services = () => Task.FromResult(new List<Service> { service });
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var result = await noLoadBalancer.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Scheme.Should().Be("https");
        result.Data.DownstreamPort.Should().Be(443);
    }

    [Fact]
    public async Task LeaseAsync_WithDynamicServices_ShouldAlwaysReturnFirst()
    {
        // Arrange
        var callCount = 0;
        var host1 = new ServiceHostAndPort("localhost", 8081);
        var host2 = new ServiceHostAndPort("localhost", 8082);
        
        Func<Task<List<Service>>> services = () =>
        {
            callCount++;
            return Task.FromResult(new List<Service>
            {
                new("testService", callCount == 1 ? host1 : host2, "id1", "1.0", new List<string>())
            });
        };
        var noLoadBalancer = new NoLoadBalancer(services);

        // Act
        var result1 = await noLoadBalancer.LeaseAsync(_httpContext);
        var result2 = await noLoadBalancer.LeaseAsync(_httpContext);

        // Assert
        result1.Data.Should().Be(host1);
        result2.Data.Should().Be(host2);
    }
}
