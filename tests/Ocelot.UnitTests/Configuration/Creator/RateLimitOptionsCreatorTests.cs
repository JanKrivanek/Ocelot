using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="RateLimitOptionsCreator"/> class.
/// </summary>
public class RateLimitOptionsCreatorTests
{
    private readonly RateLimitOptionsCreator _creator;

    public RateLimitOptionsCreatorTests()
    {
        _creator = new RateLimitOptionsCreator();
    }

    [Fact]
    public void Create_FromFileGlobalConfiguration_WithRateLimitOptions_ShouldReturnRateLimitOptions()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = "X-Client-Id",
                Period = "1s",
                Limit = 100,
            },
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.EnableRateLimiting.Should().BeTrue();
        result.ClientIdHeader.Should().Be("X-Client-Id");
        result.Rule.Period.Should().Be("1s");
        result.Rule.Limit.Should().Be(100);
    }

    [Fact]
    public void Create_FromFileGlobalConfiguration_WithNullRateLimitOptions_ShouldReturnDisabledRateLimitOptions()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = null,
        };

        // Act
        var result = _creator.Create(globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.EnableRateLimiting.Should().BeFalse();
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
    public void Create_FromFileRoute_WhenRouteRateLimitingIsDisabled_ShouldReturnDisabledOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = false,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeFalse();
    }

    [Fact]
    public void Create_FromFileRoute_WhenGlobalRateLimitingIsDisabled_AndIsGlobal_ShouldReturnDisabledOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = false,
                RouteKeys = null, // Is global
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeFalse();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = "X-Global-Client",
                Period = "1m",
                Limit = 50,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeTrue();
        result.ClientIdHeader.Should().Be("X-Global-Client");
        result.Rule.Period.Should().Be("1m");
        result.Rule.Limit.Should().Be(50);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalHasEmptyRouteKeys_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                Period = "1m",
                Limit = 50,
                RouteKeys = new HashSet<string>(), // Empty means global
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsSpecificToRoute_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                Period = "1m",
                Limit = 50,
                RouteKeys = new HashSet<string> { "route1" }, // Specific to this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsNotForThisRoute_ShouldReturnDisabledOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                Period = "1m",
                Limit = 50,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeFalse();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasOptions_AndNoGlobalOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = "X-Route-Client",
                Period = "1h",
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeTrue();
        result.ClientIdHeader.Should().Be("X-Route-Client");
        result.Rule.Period.Should().Be("1h");
        result.Rule.Limit.Should().Be(1000);
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndIsGlobal_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                Period = "1h", // Route specifies period
                Limit = 1000, // Route specifies limit
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = "X-Global-Client",
                Period = "1m",
                Limit = 50,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeTrue();
        result.ClientIdHeader.Should().Be("X-Global-Client"); // From global (route empty)
        result.Rule.Period.Should().Be("1h"); // Route wins
        result.Rule.Limit.Should().Be(1000); // Route wins
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndNotInGroup_ShouldUseRouteOnly()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = "X-Route-Client",
                Period = "1h",
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = "X-Global-Client",
                Period = "1m",
                Limit = 50,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.ClientIdHeader.Should().Be("X-Route-Client");
        result.Rule.Period.Should().Be("1h");
        result.Rule.Limit.Should().Be(1000);
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileDynamicRoute { Key = "dynamic1" };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                Period = "1m",
                Limit = 50,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeTrue();
        result.Rule.Limit.Should().Be(50);
    }

    [Fact]
    public void Create_WhenBothOptionsAreNull_ShouldReturnDisabledOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeFalse();
    }

    [Fact]
    public void Create_MergeClientIdHeader_RouteEmptyGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = string.Empty, // Route doesn't specify
                Period = "1h",
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                ClientIdHeader = "X-Global-Client",
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.ClientIdHeader.Should().Be("X-Global-Client");
    }

    [Fact]
    public void Create_MergeClientIdHeader_BothEmpty_ShouldUseDefaultValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientIdHeader = string.Empty,
                Period = "1h",
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                ClientIdHeader = string.Empty,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.ClientIdHeader.Should().Be(RateLimitOptions.DefaultClientHeader);
    }

    [Fact]
    public void Create_MergeClientWhitelist_RouteNullGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                ClientWhitelist = null, // Route doesn't specify
                Period = "1h",
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                ClientWhitelist = new List<string> { "client1", "client2" },
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.ClientWhitelist.Should().Contain("client1");
        result.ClientWhitelist.Should().Contain("client2");
    }

    [Fact]
    public void Create_MergePeriod_RouteEmptyGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                Period = string.Empty, // Route doesn't specify
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                Period = "1m",
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Rule.Period.Should().Be("1m");
    }

    [Fact]
    public void Create_MergeLimit_RouteNullGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                Limit = null, // Route doesn't specify
                Period = "1h",
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RateLimitOptions = new FileGlobalRateLimitByHeaderRule
            {
                Limit = 50,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Rule.Limit.Should().Be(50);
    }

    [Fact]
    public void Create_DefaultValues_ShouldBeApplied()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableRateLimiting.Should().BeTrue();
        result.ClientIdHeader.Should().Be(RateLimitOptions.DefaultClientHeader);
        result.KeyPrefix.Should().Be(RateLimitOptions.DefaultCounterPrefix);
        result.StatusCode.Should().Be(RateLimitOptions.DefaultStatus429);
    }

#pragma warning disable CS0618 // Type or member is obsolete
    [Fact]
    public void Create_MergeDeprecatedDisableRateLimitHeaders_ShouldWork()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                DisableRateLimitHeaders = true, // Deprecated
                Period = "1h",
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.EnableHeaders.Should().BeFalse();
    }

    [Fact]
    public void Create_MergeDeprecatedHttpStatusCode_ShouldWork()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            RateLimitOptions = new FileRateLimitByHeaderRule
            {
                EnableRateLimiting = true,
                HttpStatusCode = 503, // Deprecated
                Period = "1h",
                Limit = 1000,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.StatusCode.Should().Be(503);
    }
#pragma warning restore CS0618 // Type or member is obsolete

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IRateLimitOptionsCreator>();
    }
}
