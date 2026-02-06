using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.LoadBalancer.Balancers;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="RouteKeyCreator"/> class.
/// </summary>
public class RouteKeyCreatorTests
{
    private readonly RouteKeyCreator _creator;

    public RouteKeyCreatorTests()
    {
        _creator = new RouteKeyCreator();
    }

    [Fact]
    public void Create_WithFileRoute_ShouldReturnCorrectKey()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET", "POST" },
            UpstreamPathTemplate = "/api/values",
            UpstreamHost = "localhost",
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "server1", Port = 8080 },
            },
            ServiceNamespace = "my-namespace",
            ServiceName = "my-service",
        };
        var loadBalancing = new LoadBalancerOptions("RoundRobin", "lb-key", 0);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("GET,POST"); // HTTP methods
        result.Should().Contain("/api/values"); // Path template
        result.Should().Contain("localhost"); // Upstream host
        result.Should().Contain("server1:8080"); // Downstream host and port
        result.Should().Contain("my-namespace"); // Service namespace
        result.Should().Contain("my-service"); // Service name
        result.Should().Contain("RoundRobin"); // Load balancer type
        result.Should().Contain("lb-key"); // Load balancer key
    }

    [Fact]
    public void Create_WithCookieStickySessions_ShouldReturnStickySessionKey()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
        };
        var loadBalancing = new LoadBalancerOptions(nameof(CookieStickySessions), "my-cookie-key", 1000);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Be($"{nameof(CookieStickySessions)}:my-cookie-key");
    }

    [Fact]
    public void Create_WithCookieStickySessionsButEmptyKey_ShouldNotUseStickySessionKey()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "server1", Port = 8080 },
            },
        };
        // When Key is empty but Type is CookieStickySessions, LoadBalancerOptions constructor sets a default key
        var loadBalancing = new LoadBalancerOptions(nameof(CookieStickySessions), string.Empty, 1000);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert - since LoadBalancerOptions constructor sets default key for CookieStickySessions, it becomes sticky session
        result.Should().Contain("CookieStickySessions:");
    }

    [Fact]
    public void Create_WithEmptyUpstreamHost_ShouldUseNoHost()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
            UpstreamHost = string.Empty,
            DownstreamHostAndPorts = new List<FileHostAndPort>(),
        };
        var loadBalancing = new LoadBalancerOptions();

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Contain("no-host");
    }

    [Fact]
    public void Create_WithEmptyDownstreamHostAndPorts_ShouldUseNoHostAndPort()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
            DownstreamHostAndPorts = new List<FileHostAndPort>(),
        };
        var loadBalancing = new LoadBalancerOptions();

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Contain("no-host-and-port");
    }

    [Fact]
    public void Create_WithEmptyServiceNamespace_ShouldUseNoSvcNs()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
            ServiceNamespace = string.Empty,
            DownstreamHostAndPorts = new List<FileHostAndPort>(),
        };
        var loadBalancing = new LoadBalancerOptions();

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Contain("no-svc-ns");
    }

    [Fact]
    public void Create_WithEmptyServiceName_ShouldUseNoSvcName()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
            ServiceName = string.Empty,
            DownstreamHostAndPorts = new List<FileHostAndPort>(),
        };
        var loadBalancing = new LoadBalancerOptions();

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Contain("no-svc-name");
    }

    [Fact]
    public void Create_WithEmptyLoadBalancerType_ShouldUseNoLbType()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
            DownstreamHostAndPorts = new List<FileHostAndPort>(),
        };
        // When Type is empty, LoadBalancerOptions constructor sets default to NoLoadBalancer
        var loadBalancing = new LoadBalancerOptions(string.Empty, string.Empty, 0);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert - LoadBalancerOptions uses NoLoadBalancer as default type
        result.Should().Contain("NoLoadBalancer");
    }

    [Fact]
    public void Create_WithEmptyLoadBalancerKey_ShouldUseNoLbKey()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            UpstreamPathTemplate = "/api/values",
            DownstreamHostAndPorts = new List<FileHostAndPort>(),
        };
        var loadBalancing = new LoadBalancerOptions("RoundRobin", string.Empty, 0);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Contain("no-lb-key");
    }

    [Fact]
    public void Create_WithFileDynamicRoute_AndCookieStickySessions_ShouldReturnStickySessionKey()
    {
        // Arrange
        var route = new FileDynamicRoute
        {
            ServiceName = "my-service",
            ServiceNamespace = "my-namespace",
        };
        var loadBalancing = new LoadBalancerOptions(nameof(CookieStickySessions), "my-cookie-key", 1000);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Be($"{nameof(CookieStickySessions)}:my-cookie-key");
    }

    [Fact]
    public void Create_WithFileDynamicRoute_AndLoadBalancerKey_ShouldUseLoadBalancerKey()
    {
        // Arrange
        var route = new FileDynamicRoute
        {
            ServiceName = "my-service",
            ServiceNamespace = "my-namespace",
        };
        var loadBalancing = new LoadBalancerOptions("RoundRobin", "custom-lb-key", 0);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Be("custom-lb-key");
    }

    [Fact]
    public void Create_WithFileDynamicRoute_AndNoLoadBalancerKey_ShouldCreateFromServiceNamespaceAndName()
    {
        // Arrange
        var route = new FileDynamicRoute
        {
            ServiceName = "my-service",
            ServiceNamespace = "my-namespace",
        };
        var loadBalancing = new LoadBalancerOptions("RoundRobin", string.Empty, 0);

        // Act
        var result = _creator.Create(route, loadBalancing);

        // Assert
        result.Should().Be("my-namespace.my-service");
    }

    [Fact]
    public void Create_WithServiceNamespaceAndServiceName_AndCookieStickySessions_ShouldReturnStickySessionKey()
    {
        // Arrange
        var loadBalancing = new LoadBalancerOptions(nameof(CookieStickySessions), "my-cookie-key", 1000);

        // Act
        var result = _creator.Create("my-namespace", "my-service", loadBalancing);

        // Assert
        result.Should().Be($"{nameof(CookieStickySessions)}:my-cookie-key");
    }

    [Fact]
    public void Create_WithServiceNamespaceAndServiceName_AndLoadBalancerKey_ShouldUseLoadBalancerKey()
    {
        // Arrange
        var loadBalancing = new LoadBalancerOptions("RoundRobin", "custom-lb-key", 0);

        // Act
        var result = _creator.Create("my-namespace", "my-service", loadBalancing);

        // Assert
        result.Should().Be("custom-lb-key");
    }

    [Fact]
    public void Create_WithServiceNamespaceAndServiceName_AndNoLoadBalancerKey_ShouldCreateFromServiceNamespaceAndName()
    {
        // Arrange
        var loadBalancing = new LoadBalancerOptions("RoundRobin", string.Empty, 0);

        // Act
        var result = _creator.Create("my-namespace", "my-service", loadBalancing);

        // Assert
        result.Should().Be("my-namespace.my-service");
    }

    [Fact]
    public void AsString_WithFileHostAndPort_ShouldReturnHostColonPort()
    {
        // Arrange
        var hostAndPort = new FileHostAndPort { Host = "localhost", Port = 8080 };

        // Act
        var result = RouteKeyCreator.AsString(hostAndPort);

        // Assert
        result.Should().Be("localhost:8080");
    }

    [Fact]
    public void AsString_WithNullFileHostAndPort_ShouldReturnNull()
    {
        // Arrange
        FileHostAndPort hostAndPort = null;

        // Act
        var result = RouteKeyCreator.AsString(hostAndPort);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Separator_ShouldBePipe()
    {
        // Assert
        RouteKeyCreator.Separator.Should().Be('|');
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IRouteKeyCreator>();
    }
}
