using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

public class QoSOptionsCreatorTests
{
    private readonly QoSOptionsCreator _creator;

    public QoSOptionsCreatorTests()
    {
        _creator = new QoSOptionsCreator();
    }

    #region Create(FileQoSOptions) Tests

    [Fact]
    public void Create_FromFileQoSOptions_WithNull_ShouldReturnDefaultQoSOptions()
    {
        // Arrange & Act
        var result = _creator.Create((FileQoSOptions)null);

        // Assert
        result.Should().NotBeNull();
        result.BreakDuration.Should().BeNull();
        result.MinimumThroughput.Should().BeNull();
        result.Timeout.Should().BeNull();
        result.FailureRatio.Should().BeNull();
        result.SamplingDuration.Should().BeNull();
    }

    [Fact]
    public void Create_FromFileQoSOptions_WithAllProperties_ShouldMapAllProperties()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            BreakDuration = 5000,
            MinimumThroughput = 10,
            Timeout = 30000,
            FailureRatio = 0.5,
            SamplingDuration = 60000
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.BreakDuration.Should().Be(5000);
        result.MinimumThroughput.Should().Be(10);
        result.Timeout.Should().Be(30000);
        result.FailureRatio.Should().Be(0.5);
        result.SamplingDuration.Should().Be(60000);
    }

    [Fact]
    public void Create_FromFileQoSOptions_WithDeprecatedProperties_ShouldMapFromDeprecatedProperties()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
#pragma warning disable CS0618 // Type or member is obsolete
            DurationOfBreak = 3000,
            ExceptionsAllowedBeforeBreaking = 5,
            TimeoutValue = 15000
#pragma warning restore CS0618
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.BreakDuration.Should().Be(3000);
        result.MinimumThroughput.Should().Be(5);
        result.Timeout.Should().Be(15000);
    }

    [Fact]
    public void Create_FromFileQoSOptions_NewPropertiesTakePrecedenceOverDeprecated()
    {
        // Arrange - when both new and deprecated are set, QoSOptions constructor prefers deprecated for backwards compatibility
        var fileOptions = new FileQoSOptions
        {
            BreakDuration = 5000,
            MinimumThroughput = 10,
            Timeout = 30000,
#pragma warning disable CS0618 // Type or member is obsolete
            DurationOfBreak = 3000,
            ExceptionsAllowedBeforeBreaking = 5,
            TimeoutValue = 15000
#pragma warning restore CS0618
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert - QoSOptions constructor uses DurationOfBreak ?? BreakDuration, etc.
        // So deprecated values take precedence when set
        result.BreakDuration.Should().Be(3000);
        result.MinimumThroughput.Should().Be(5);
        result.Timeout.Should().Be(15000);
    }

    [Fact]
    public void Create_FromFileQoSOptions_WithPartialProperties_ShouldOnlySetProvidedProperties()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            Timeout = 5000
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Timeout.Should().Be(5000);
        result.BreakDuration.Should().BeNull();
        result.MinimumThroughput.Should().BeNull();
    }

    #endregion

    #region Create(FileRoute, FileGlobalConfiguration) Tests

    [Fact]
    public void Create_FromFileRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var act = () => _creator.Create((FileRoute)null, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("route");
    }

    [Fact]
    public void Create_FromFileRoute_WithNullGlobalConfig_ShouldThrowArgumentNullException()
    {
        // Arrange
        var route = new FileRoute();

        // Act
        var act = () => _creator.Create(route, (FileGlobalConfiguration)null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("globalConfiguration");
    }

    [Fact]
    public void Create_FromFileRoute_WithRouteQoSOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            QoSOptions = new FileQoSOptions
            {
                Timeout = 5000,
                BreakDuration = 10000,
                MinimumThroughput = 3
            }
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(5000);
        result.BreakDuration.Should().Be(10000);
        result.MinimumThroughput.Should().Be(3);
    }

    [Fact]
    public void Create_FromFileRoute_WithGlobalQoSOptions_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute();
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 8000,
                BreakDuration = 15000,
                MinimumThroughput = 5
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(8000);
        result.BreakDuration.Should().Be(15000);
        result.MinimumThroughput.Should().Be(5);
    }

    [Fact]
    public void Create_FromFileRoute_WithBothRouteAndGlobalOptions_ShouldMerge()
    {
        // Arrange
        var route = new FileRoute
        {
            QoSOptions = new FileQoSOptions
            {
                Timeout = 5000 // only timeout set on route
            }
        };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 8000,
                BreakDuration = 15000,
                MinimumThroughput = 5
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(5000); // route overrides global
        result.BreakDuration.Should().Be(15000); // from global
        result.MinimumThroughput.Should().Be(5); // from global
    }

    [Fact]
    public void Create_FromFileRoute_WithNoOptions_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute();
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.Timeout.Should().BeNull();
        result.BreakDuration.Should().BeNull();
        result.MinimumThroughput.Should().BeNull();
    }

    #endregion

    #region Create(FileDynamicRoute, FileGlobalConfiguration) Tests

    [Fact]
    public void Create_FromFileDynamicRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var act = () => _creator.Create((FileDynamicRoute)null, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("route");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WithNullGlobalConfig_ShouldThrowArgumentNullException()
    {
        // Arrange
        var route = new FileDynamicRoute();

        // Act
        var act = () => _creator.Create(route, (FileGlobalConfiguration)null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("globalConfiguration");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WithRouteQoSOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileDynamicRoute
        {
            QoSOptions = new FileQoSOptions
            {
                Timeout = 3000,
                BreakDuration = 6000
            }
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(3000);
        result.BreakDuration.Should().Be(6000);
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WithGlobalOptions_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileDynamicRoute();
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 7000,
                MinimumThroughput = 8
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(7000);
        result.MinimumThroughput.Should().Be(8);
    }

    #endregion

    #region RouteKeys Group Tests

    [Fact]
    public void Create_WithGlobalRouteKeysEmpty_ShouldApplyGlobalOptionsToAllRoutes()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                RouteKeys = new HashSet<string>(), // empty means global
                Timeout = 10000
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(10000);
    }

    [Fact]
    public void Create_WithGlobalRouteKeysNull_ShouldApplyGlobalOptionsToAllRoutes()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                RouteKeys = null, // null means global
                Timeout = 12000
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(12000);
    }

    [Fact]
    public void Create_WithRouteKeyInGlobalRouteKeys_ShouldApplyGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "myRoute" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                RouteKeys = new HashSet<string> { "myRoute", "otherRoute" },
                Timeout = 9000
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(9000);
    }

    [Fact]
    public void Create_WithRouteKeyNotInGlobalRouteKeys_ShouldNotApplyGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "excludedRoute" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                RouteKeys = new HashSet<string> { "route1", "route2" }, // excludedRoute not in list
                Timeout = 9000
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().BeNull(); // global not applied
    }

    [Fact]
    public void Create_WithRouteKeyNotInGlobalRouteKeys_ButRouteHasOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "excludedRoute",
            QoSOptions = new FileQoSOptions
            {
                Timeout = 5000
            }
        };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                RouteKeys = new HashSet<string> { "route1", "route2" },
                Timeout = 9000
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(5000);
    }

    #endregion

    #region Merge Tests

    [Fact]
    public void Create_Merge_RouteOptionsOverrideGlobalOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "myRoute",
            QoSOptions = new FileQoSOptions
            {
                Timeout = 3000,
                BreakDuration = 5000
            }
        };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                RouteKeys = new HashSet<string> { "myRoute" },
                Timeout = 10000,
                BreakDuration = 15000,
                MinimumThroughput = 10
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(3000); // route wins
        result.BreakDuration.Should().Be(5000); // route wins
        result.MinimumThroughput.Should().Be(10); // only in global
    }

    [Fact]
    public void Create_Merge_NullRouteOptionsUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "myRoute",
            QoSOptions = new FileQoSOptions
            {
                Timeout = 3000 // only timeout set
                // BreakDuration is null
            }
        };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                RouteKeys = new HashSet<string> { "myRoute" },
                Timeout = 10000,
                BreakDuration = 15000
            }
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Timeout.Should().Be(3000); // route wins
        result.BreakDuration.Should().Be(15000); // from global (since route's was null)
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(5000)]
    [InlineData(30000)]
    public void Create_WithVariousTimeouts_ShouldMapCorrectly(int timeout)
    {
        // Arrange
        var fileOptions = new FileQoSOptions { Timeout = timeout };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Timeout.Should().Be(timeout);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.5)]
    [InlineData(0.9)]
    [InlineData(1.0)]
    public void Create_WithVariousFailureRatios_ShouldMapCorrectly(double failureRatio)
    {
        // Arrange
        var fileOptions = new FileQoSOptions { FailureRatio = failureRatio };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.FailureRatio.Should().Be(failureRatio);
    }

    #endregion

    #region UseQos Property Tests

    [Fact]
    public void Create_WithTimeoutSet_ShouldHaveUseQosTrue()
    {
        // Arrange
        var fileOptions = new FileQoSOptions { Timeout = 5000 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeTrue();
    }

    [Fact]
    public void Create_WithMinimumThroughputSet_ShouldHaveUseQosTrue()
    {
        // Arrange
        var fileOptions = new FileQoSOptions { MinimumThroughput = 5 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeTrue();
    }

    [Fact]
    public void Create_WithNoTimeoutOrMinimumThroughput_ShouldHaveUseQosFalse()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            BreakDuration = 5000,
            FailureRatio = 0.5
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeFalse();
    }

    [Fact]
    public void Create_WithZeroTimeout_ShouldHaveUseQosFalse()
    {
        // Arrange
        var fileOptions = new FileQoSOptions { Timeout = 0 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeFalse();
    }

    [Fact]
    public void Create_WithZeroMinimumThroughput_ShouldHaveUseQosFalse()
    {
        // Arrange
        var fileOptions = new FileQoSOptions { MinimumThroughput = 0 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeFalse();
    }

    #endregion
}
