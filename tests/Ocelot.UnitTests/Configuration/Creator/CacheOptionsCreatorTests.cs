using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="CacheOptionsCreator"/> class.
/// </summary>
public class CacheOptionsCreatorTests
{
    private readonly CacheOptionsCreator _creator;

    public CacheOptionsCreatorTests()
    {
        _creator = new CacheOptionsCreator();
    }

    [Fact]
    public void Create_FromFileCacheOptions_ShouldReturnCacheOptions()
    {
        // Arrange
        var fileOptions = new FileCacheOptions
        {
            TtlSeconds = 300,
            Region = "test-region",
            Header = "X-Custom-Cache",
            EnableContentHashing = true,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.TtlSeconds.Should().Be(300);
        result.Region.Should().Be("test-region");
        result.Header.Should().Be("X-Custom-Cache");
        result.EnableContentHashing.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileCacheOptions_WithNullOptions_ShouldReturnDefaultCacheOptions()
    {
        // Arrange
        FileCacheOptions fileOptions = null;

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.TtlSeconds.Should().Be(CacheOptions.NoSeconds);
        result.Region.Should().BeNull();
        result.Header.Should().Be(CacheOptions.Oc_Cache_Control);
        result.EnableContentHashing.Should().BeFalse();
    }

    [Fact]
    public void Create_FromFileCacheOptions_WithNullValues_ShouldUseDefaults()
    {
        // Arrange
        var fileOptions = new FileCacheOptions
        {
            TtlSeconds = null,
            Region = null,
            Header = null,
            EnableContentHashing = null,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.TtlSeconds.Should().Be(CacheOptions.NoSeconds);
        result.Header.Should().Be(CacheOptions.Oc_Cache_Control);
        result.EnableContentHashing.Should().BeFalse();
    }

    [Fact]
    public void Create_FromFileRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        FileRoute route = null;
        var globalConfig = new FileGlobalConfiguration();
        var loadBalancingKey = "lb-key";

        // Act
        var act = () => _creator.Create(route, globalConfig, loadBalancingKey);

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
        var loadBalancingKey = "lb-key";

        // Act
        var act = () => _creator.Create(route, globalConfig, loadBalancingKey);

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
        var loadBalancingKey = "lb-key";

        // Act
        var act = () => _creator.Create(route, globalConfig, loadBalancingKey);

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
        var loadBalancingKey = "lb-key";

        // Act
        var act = () => _creator.Create(route, globalConfig, loadBalancingKey);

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
            CacheOptions = new FileGlobalCacheOptions
            {
                TtlSeconds = 600,
                Region = "global-region",
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(600);
        result.Region.Should().Be("global-region");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalHasEmptyRouteKeys_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                TtlSeconds = 600,
                RouteKeys = new HashSet<string>(), // Empty means global
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(600);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsSpecificToRoute_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                TtlSeconds = 600,
                RouteKeys = new HashSet<string> { "route1" }, // Specific to this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(600);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsNotForThisRoute_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                TtlSeconds = 600,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(CacheOptions.NoSeconds);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasOptions_AndNoGlobalOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            CacheOptions = new FileCacheOptions
            {
                TtlSeconds = 300,
                Region = "route-region",
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(300);
        result.Region.Should().Be("route-region");
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndIsGlobal_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            CacheOptions = new FileCacheOptions
            {
                TtlSeconds = 300, // Route specifies TTL
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                TtlSeconds = 600,
                Region = "global-region",
                Header = "X-Global-Header",
                EnableContentHashing = true,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(300); // Route wins
        result.Region.Should().Be("global-region"); // From global
        result.Header.Should().Be("X-Global-Header"); // From global
        result.EnableContentHashing.Should().BeTrue(); // From global
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndNotInGroup_ShouldUseRouteOnly()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            CacheOptions = new FileCacheOptions
            {
                TtlSeconds = 300,
                Region = "route-region",
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                TtlSeconds = 600,
                Region = "global-region",
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(300);
        result.Region.Should().Be("route-region");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileDynamicRoute { Key = "dynamic1" };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                TtlSeconds = 600,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(600);
    }

    [Fact]
    public void Create_MergeRegion_RouteEmptyGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            CacheOptions = new FileCacheOptions
            {
                TtlSeconds = 300,
                Region = string.Empty, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                Region = "global-region",
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.Region.Should().Be("global-region");
    }

    [Fact]
    public void Create_MergeRegion_RouteEmptyGlobalEmpty_ShouldUseLoadBalancingKey()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            CacheOptions = new FileCacheOptions
            {
                TtlSeconds = 300,
                Region = string.Empty,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                Region = string.Empty,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key-as-default-region");

        // Assert
        result.Region.Should().Be("lb-key-as-default-region");
    }

    [Fact]
    public void Create_MergeHeader_RouteEmptyGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            CacheOptions = new FileCacheOptions
            {
                Header = string.Empty, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                Header = "X-Global-Header",
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.Header.Should().Be("X-Global-Header");
    }

    [Fact]
    public void Create_MergeHeader_RouteEmptyGlobalEmpty_ShouldUseDefaultHeader()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            CacheOptions = new FileCacheOptions
            {
                Header = string.Empty,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            CacheOptions = new FileGlobalCacheOptions
            {
                Header = string.Empty,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.Header.Should().Be(CacheOptions.Oc_Cache_Control);
    }

    [Fact]
    public void Create_WhenBothOptionsAreNull_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.Should().NotBeNull();
        result.TtlSeconds.Should().Be(CacheOptions.NoSeconds);
    }

    [Fact]
    public void Create_UseCache_WhenTtlSeconds_IsPositive_ShouldReturnTrue()
    {
        // Arrange
        var fileOptions = new FileCacheOptions { TtlSeconds = 300 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseCache.Should().BeTrue();
    }

    [Fact]
    public void Create_UseCache_WhenTtlSeconds_IsZero_ShouldReturnFalse()
    {
        // Arrange
        var fileOptions = new FileCacheOptions { TtlSeconds = 0 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseCache.Should().BeFalse();
    }

#pragma warning disable CS0618 // Type or member is obsolete
    [Fact]
    public void Create_FromFileRoute_WithDeprecatedFileCacheOptions_ShouldWork()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            FileCacheOptions = new FileCacheOptions
            {
                TtlSeconds = 300,
                Region = "deprecated-region",
            },
            CacheOptions = null, // Route CacheOptions is null, using deprecated FileCacheOptions
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig, "lb-key");

        // Assert
        result.TtlSeconds.Should().Be(300);
        result.Region.Should().Be("deprecated-region");
    }
#pragma warning restore CS0618 // Type or member is obsolete

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<ICacheOptionsCreator>();
    }
}
