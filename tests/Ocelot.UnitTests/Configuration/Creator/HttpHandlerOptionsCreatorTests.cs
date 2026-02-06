using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Logging;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="HttpHandlerOptionsCreator"/> class.
/// </summary>
public class HttpHandlerOptionsCreatorTests
{
    private readonly Mock<IServiceProvider> _serviceProvider;
    private HttpHandlerOptionsCreator _creator;

    public HttpHandlerOptionsCreatorTests()
    {
        _serviceProvider = new Mock<IServiceProvider>();
    }

    [Fact]
    public void Create_FromFileHttpHandlerOptions_WithNoTracer_ShouldReturnHttpHandlerOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var fileOptions = new FileHttpHandlerOptions
        {
            AllowAutoRedirect = true,
            UseCookieContainer = true,
            UseProxy = true,
            UseTracing = true, // Will be false since no tracer
            MaxConnectionsPerServer = 100,
            PooledConnectionLifetimeSeconds = 60,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.AllowAutoRedirect.Should().BeTrue();
        result.UseCookieContainer.Should().BeTrue();
        result.UseProxy.Should().BeTrue();
        result.UseTracing.Should().BeFalse(); // No tracer
        result.MaxConnectionsPerServer.Should().Be(100);
        result.PooledConnectionLifeTime.Should().Be(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public void Create_FromFileHttpHandlerOptions_WithTracer_ShouldReturnHttpHandlerOptionsWithTracing()
    {
        // Arrange
        var mockTracer = new Mock<IOcelotTracer>();
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns(mockTracer.Object);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var fileOptions = new FileHttpHandlerOptions
        {
            UseTracing = true,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.UseTracing.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileHttpHandlerOptions_WithNullOptions_ShouldReturnDefaultHttpHandlerOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        FileHttpHandlerOptions fileOptions = null;

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.AllowAutoRedirect.Should().BeFalse();
        result.UseCookieContainer.Should().BeFalse();
        result.UseProxy.Should().BeFalse();
        result.UseTracing.Should().BeFalse();
        result.MaxConnectionsPerServer.Should().Be(int.MaxValue);
        result.PooledConnectionLifeTime.Should().Be(TimeSpan.FromSeconds(HttpHandlerOptions.DefaultPooledConnectionLifetimeSeconds));
    }

    [Fact]
    public void Create_FromFileHttpHandlerOptions_WithNullValues_ShouldUseDefaults()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var fileOptions = new FileHttpHandlerOptions
        {
            AllowAutoRedirect = null,
            UseCookieContainer = null,
            UseProxy = null,
            UseTracing = null,
            MaxConnectionsPerServer = null,
            PooledConnectionLifetimeSeconds = null,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.AllowAutoRedirect.Should().BeFalse();
        result.UseCookieContainer.Should().BeFalse();
        result.UseProxy.Should().BeFalse();
        result.UseTracing.Should().BeFalse();
        result.MaxConnectionsPerServer.Should().Be(int.MaxValue);
        result.PooledConnectionLifeTime.Should().Be(TimeSpan.FromSeconds(HttpHandlerOptions.DefaultPooledConnectionLifetimeSeconds));
    }

    [Fact]
    public void Create_FromFileRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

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
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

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
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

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
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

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
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = true,
                UseCookieContainer = true,
                UseProxy = true,
                MaxConnectionsPerServer = 100,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue();
        result.UseCookieContainer.Should().BeTrue();
        result.UseProxy.Should().BeTrue();
        result.MaxConnectionsPerServer.Should().Be(100);
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalHasEmptyRouteKeys_ShouldUseGlobalOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = true,
                RouteKeys = new HashSet<string>(), // Empty means global
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsSpecificToRoute_ShouldUseGlobalOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = true,
                RouteKeys = new HashSet<string> { "route1" }, // Specific to this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsNotForThisRoute_ShouldReturnDefaultOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = true,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeFalse();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasOptions_AndNoGlobalOptions_ShouldUseRouteOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                AllowAutoRedirect = true,
                UseCookieContainer = true,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue();
        result.UseCookieContainer.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndIsGlobal_ShouldMergeOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                AllowAutoRedirect = true, // Route specifies
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = false,
                UseCookieContainer = true,
                UseProxy = true,
                MaxConnectionsPerServer = 100,
                PooledConnectionLifetimeSeconds = 60,
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue(); // Route wins
        result.UseCookieContainer.Should().BeTrue(); // From global
        result.UseProxy.Should().BeTrue(); // From global
        result.MaxConnectionsPerServer.Should().Be(100); // From global
        result.PooledConnectionLifeTime.Should().Be(TimeSpan.FromSeconds(60)); // From global
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndNotInGroup_ShouldUseRouteOnly()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                AllowAutoRedirect = true,
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = false,
                UseCookieContainer = true,
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue();
        result.UseCookieContainer.Should().BeFalse(); // Not merged
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileDynamicRoute { Key = "dynamic1" };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = true,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue();
    }

    [Fact]
    public void Create_WhenBothOptionsAreNull_ShouldReturnDefaultOptions()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.AllowAutoRedirect.Should().BeFalse();
    }

    [Fact]
    public void Create_MergeAllowAutoRedirect_RouteNullGlobalTrue_ShouldUseGlobalValue()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                AllowAutoRedirect = null, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                AllowAutoRedirect = true,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAutoRedirect.Should().BeTrue();
    }

    [Fact]
    public void Create_MergeMaxConnectionsPerServer_RouteNullGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                MaxConnectionsPerServer = null, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            HttpHandlerOptions = new FileGlobalHttpHandlerOptions
            {
                MaxConnectionsPerServer = 100,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.MaxConnectionsPerServer.Should().Be(100);
    }

    [Fact]
    public void Create_UseTracing_WithTracerAndUseTracingTrue_ShouldEnableTracing()
    {
        // Arrange
        var mockTracer = new Mock<IOcelotTracer>();
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns(mockTracer.Object);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                UseTracing = true,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.UseTracing.Should().BeTrue();
    }

    [Fact]
    public void Create_UseTracing_WithTracerButUseTracingFalse_ShouldDisableTracing()
    {
        // Arrange
        var mockTracer = new Mock<IOcelotTracer>();
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns(mockTracer.Object);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                UseTracing = false,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.UseTracing.Should().BeFalse();
    }

    [Fact]
    public void Create_UseTracing_WithoutTracerButUseTracingTrue_ShouldDisableTracing()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        var route = new FileRoute
        {
            Key = "route1",
            HttpHandlerOptions = new FileHttpHandlerOptions
            {
                UseTracing = true,
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.UseTracing.Should().BeFalse();
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Arrange
        _serviceProvider.Setup(x => x.GetService(typeof(IOcelotTracer))).Returns((IOcelotTracer)null);
        _creator = new HttpHandlerOptionsCreator(_serviceProvider.Object);

        // Assert
        _creator.Should().BeAssignableTo<IHttpHandlerOptionsCreator>();
    }
}
