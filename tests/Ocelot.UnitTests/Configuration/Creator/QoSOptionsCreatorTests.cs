using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="QoSOptionsCreator"/> class.
/// </summary>
public class QoSOptionsCreatorTests
{
    private readonly QoSOptionsCreator _creator;

    public QoSOptionsCreatorTests()
    {
        _creator = new QoSOptionsCreator();
    }

    [Fact]
    public void Create_FromFileQoSOptions_ShouldReturnQoSOptions()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            BreakDuration = 5000,
            MinimumThroughput = 10,
            FailureRatio = 0.5,
            SamplingDuration = 10000,
            Timeout = 30000,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.BreakDuration.Should().Be(5000);
        result.MinimumThroughput.Should().Be(10);
        result.FailureRatio.Should().Be(0.5);
        result.SamplingDuration.Should().Be(10000);
        result.Timeout.Should().Be(30000);
    }

    [Fact]
    public void Create_FromFileQoSOptions_WithNullOptions_ShouldReturnDefaultQoSOptions()
    {
        // Arrange
        FileQoSOptions fileOptions = null;

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.BreakDuration.Should().BeNull();
        result.MinimumThroughput.Should().BeNull();
        result.FailureRatio.Should().BeNull();
        result.SamplingDuration.Should().BeNull();
        result.Timeout.Should().BeNull();
    }

#pragma warning disable CS0618 // Type or member is obsolete
    [Fact]
    public void Create_FromFileQoSOptions_WithDeprecatedProperties_ShouldUseDeprecatedValues()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            DurationOfBreak = 5000, // Deprecated
            ExceptionsAllowedBeforeBreaking = 10, // Deprecated
            TimeoutValue = 30000, // Deprecated
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.BreakDuration.Should().Be(5000);
        result.MinimumThroughput.Should().Be(10);
        result.Timeout.Should().Be(30000);
    }
#pragma warning restore CS0618 // Type or member is obsolete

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
            QoSOptions = new FileGlobalQoSOptions
            {
                BreakDuration = 5000,
                MinimumThroughput = 10,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(5000);
        result.MinimumThroughput.Should().Be(10);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalHasEmptyRouteKeys_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                BreakDuration = 5000,
                RouteKeys = new HashSet<string>(), // Empty means global
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(5000);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsSpecificToRoute_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                BreakDuration = 5000,
                RouteKeys = new HashSet<string> { "route1" }, // Specific to this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(5000);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsNotForThisRoute_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                BreakDuration = 5000,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().BeNull();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasOptions_AndNoGlobalOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            QoSOptions = new FileQoSOptions
            {
                BreakDuration = 3000,
                MinimumThroughput = 5,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(3000);
        result.MinimumThroughput.Should().Be(5);
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndIsGlobal_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            QoSOptions = new FileQoSOptions
            {
                BreakDuration = 3000, // Route specifies BreakDuration
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                BreakDuration = 5000,
                MinimumThroughput = 10,
                FailureRatio = 0.5,
                SamplingDuration = 10000,
                Timeout = 30000,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(3000); // Route wins
        result.MinimumThroughput.Should().Be(10); // From global
        result.FailureRatio.Should().Be(0.5); // From global
        result.SamplingDuration.Should().Be(10000); // From global
        result.Timeout.Should().Be(30000); // From global
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndNotInGroup_ShouldUseRouteOnly()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            QoSOptions = new FileQoSOptions
            {
                BreakDuration = 3000,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                BreakDuration = 5000,
                MinimumThroughput = 10,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(3000);
        result.MinimumThroughput.Should().BeNull(); // Not merged
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileDynamicRoute { Key = "dynamic1" };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                BreakDuration = 5000,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(5000);
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenBothHaveOptions_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileDynamicRoute
        {
            Key = "dynamic1",
            QoSOptions = new FileQoSOptions
            {
                BreakDuration = 3000,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                MinimumThroughput = 10,
                Timeout = 30000,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.BreakDuration.Should().Be(3000);
        result.MinimumThroughput.Should().Be(10);
        result.Timeout.Should().Be(30000);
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
        result.BreakDuration.Should().BeNull();
        result.MinimumThroughput.Should().BeNull();
        result.Timeout.Should().BeNull();
    }

    [Fact]
    public void Create_UseQos_WhenMinimumThroughputIsPositive_ShouldReturnTrue()
    {
        // Arrange
        var fileOptions = new FileQoSOptions { MinimumThroughput = 10 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeTrue();
    }

    [Fact]
    public void Create_UseQos_WhenTimeoutIsPositive_ShouldReturnTrue()
    {
        // Arrange
        var fileOptions = new FileQoSOptions { Timeout = 30000 };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeTrue();
    }

    [Fact]
    public void Create_UseQos_WhenBothAreNull_ShouldReturnFalse()
    {
        // Arrange
        var fileOptions = new FileQoSOptions();

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseQos.Should().BeFalse();
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IQoSOptionsCreator>();
    }
}
