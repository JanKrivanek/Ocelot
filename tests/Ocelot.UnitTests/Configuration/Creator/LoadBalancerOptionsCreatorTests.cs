using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.LoadBalancer.Balancers;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="LoadBalancerOptionsCreator"/> class.
/// </summary>
public class LoadBalancerOptionsCreatorTests
{
    private readonly LoadBalancerOptionsCreator _creator;

    public LoadBalancerOptionsCreatorTests()
    {
        _creator = new LoadBalancerOptionsCreator();
    }

    [Fact]
    public void Create_FromFileLoadBalancerOptions_ShouldReturnLoadBalancerOptions()
    {
        // Arrange
        var fileOptions = new FileLoadBalancerOptions
        {
            Type = "LeastConnection",
            Key = "my-key",
            Expiry = 5000,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.Type.Should().Be("LeastConnection");
        result.Key.Should().Be("my-key");
        result.ExpiryInMs.Should().Be(5000);
    }

    [Fact]
    public void Create_FromFileLoadBalancerOptions_WithNullOptions_ShouldReturnDefaultLoadBalancerOptions()
    {
        // Arrange
        FileLoadBalancerOptions fileOptions = null;

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.Type.Should().Be(nameof(NoLoadBalancer));
    }

    [Fact]
    public void Create_FromFileLoadBalancerOptions_WithEmptyType_ShouldUseNoLoadBalancer()
    {
        // Arrange
        var fileOptions = new FileLoadBalancerOptions
        {
            Type = string.Empty,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Type.Should().Be(nameof(NoLoadBalancer));
    }

    [Fact]
    public void Create_FromFileLoadBalancerOptions_WithCookieStickySessions_ShouldUseDefaultKey()
    {
        // Arrange
        var fileOptions = new FileLoadBalancerOptions
        {
            Type = nameof(CookieStickySessions),
            Key = string.Empty, // Empty key
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Type.Should().Be(nameof(CookieStickySessions));
        result.Key.Should().Be(CookieStickySessions.DefSessionCookieName);
        result.ExpiryInMs.Should().Be(CookieStickySessions.DefSessionExpiryMilliseconds);
    }

    [Fact]
    public void Create_FromFileRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        FileRoute route = null;
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("route");
    }

    [Fact]
    public void Create_FromFileRoute_WithNullGlobalConfiguration_ShouldThrowArgumentNullException()
    {
        // Arrange
        var route = new FileRoute();
        FileGlobalConfiguration globalConfig = null;

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("globalConfiguration");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        FileDynamicRoute route = null;
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("route");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WithNullGlobalConfiguration_ShouldThrowArgumentNullException()
    {
        // Arrange
        var route = new FileDynamicRoute();
        FileGlobalConfiguration globalConfig = null;

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("globalConfiguration");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
                Key = "global-key",
                Expiry = 10000,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("RoundRobin");
        result.Key.Should().Be("global-key");
        result.ExpiryInMs.Should().Be(10000);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalHasEmptyRouteKeys_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
                RouteKeys = new HashSet<string>(), // Empty means global
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsSpecificToRoute_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
                RouteKeys = new HashSet<string> { "route1" }, // Specific to this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsNotForThisRoute_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be(nameof(NoLoadBalancer));
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasOptions_AndNoGlobalOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Type = "LeastConnection",
                Key = "route-key",
                Expiry = 5000,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("LeastConnection");
        result.Key.Should().Be("route-key");
        result.ExpiryInMs.Should().Be(5000);
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndIsGlobal_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Type = "LeastConnection", // Route specifies type
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
                Key = "global-key",
                Expiry = 10000,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("LeastConnection"); // Route wins
        result.Key.Should().Be("global-key"); // From global
        result.ExpiryInMs.Should().Be(10000); // From global
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndNotInGroup_ShouldUseRouteOnly()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Type = "LeastConnection",
                Key = "route-key",
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
                Key = "global-key",
                Expiry = 10000,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("LeastConnection");
        result.Key.Should().Be("route-key");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileDynamicRoute { Key = "dynamic1" };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenBothHaveOptions_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileDynamicRoute
        {
            Key = "dynamic1",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Type = "LeastConnection",
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Key = "global-key",
                Expiry = 10000,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("LeastConnection");
        result.Key.Should().Be("global-key");
        result.ExpiryInMs.Should().Be(10000);
    }

    [Fact]
    public void Create_WhenBothOptionsAreNull_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.Type.Should().Be(nameof(NoLoadBalancer));
    }

    [Fact]
    public void Create_MergeType_RouteEmptyGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Type = string.Empty, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Type = "RoundRobin",
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void Create_MergeKey_RouteEmptyGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Key = string.Empty, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Key = "global-key",
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Key.Should().Be("global-key");
    }

    [Fact]
    public void Create_MergeExpiry_RouteNullGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            LoadBalancerOptions = new FileLoadBalancerOptions
            {
                Type = "LeastConnection",
                Expiry = null, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            LoadBalancerOptions = new FileGlobalLoadBalancerOptions
            {
                Expiry = 10000,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.ExpiryInMs.Should().Be(10000);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<ILoadBalancerOptionsCreator>();
    }
}
