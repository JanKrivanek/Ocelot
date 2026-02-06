using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="AggregatesCreator"/> class.
/// </summary>
public class AggregatesCreatorTests
{
    private readonly Mock<IUpstreamTemplatePatternCreator> _mockTemplateCreator;
    private readonly Mock<IUpstreamHeaderTemplatePatternCreator> _mockHeaderCreator;
    private readonly AggregatesCreator _creator;

    public AggregatesCreatorTests()
    {
        _mockTemplateCreator = new Mock<IUpstreamTemplatePatternCreator>();
        _mockHeaderCreator = new Mock<IUpstreamHeaderTemplatePatternCreator>();
        _creator = new AggregatesCreator(_mockTemplateCreator.Object, _mockHeaderCreator.Object);
    }

    [Fact]
    public void Create_WithValidAggregateRoute_ShouldReturnRoute()
    {
        // Arrange
        var downstreamRoute1 = new DownstreamRouteBuilder().WithKey("route1").Build();
        var downstreamRoute2 = new DownstreamRouteBuilder().WithKey("route2").Build();

        var routes = new List<Route>
        {
            new Route(downstreamRoute1),
            new Route(downstreamRoute2),
        };

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1", "route2" },
                    UpstreamPathTemplate = "/api/aggregate",
                    UpstreamHttpMethod = new HashSet<string> { "GET" },
                    Aggregator = "CustomAggregator",
                },
            },
        };

        _mockTemplateCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new UpstreamPathTemplate("/api/aggregate", 1, false, "/api/aggregate"));

        _mockHeaderCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new Dictionary<string, UpstreamHeaderTemplate>());

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().HaveCount(1);
        result[0].Aggregator.Should().Be("CustomAggregator");
        result[0].DownstreamRoute.Should().HaveCount(2);
    }

    [Fact]
    public void Create_WithMissingRouteKey_ShouldReturnNull()
    {
        // Arrange
        var downstreamRoute1 = new DownstreamRouteBuilder().WithKey("route1").Build();

        var routes = new List<Route>
        {
            new Route(downstreamRoute1),
        };

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1", "route2" }, // route2 doesn't exist
                    UpstreamPathTemplate = "/api/aggregate",
                },
            },
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().BeEmpty(); // Null aggregates are filtered out
    }

    [Fact]
    public void Create_WithEmptyAggregates_ShouldReturnEmptyList()
    {
        // Arrange
        var routes = new List<Route>();
        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>(),
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldSetUpstreamTemplatePattern()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder().WithKey("route1").Build();
        var routes = new List<Route> { new Route(downstreamRoute) };

        var expectedTemplate = new UpstreamPathTemplate("^/api/aggregate$", 1, false, "/api/aggregate");
        _mockTemplateCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(expectedTemplate);
        _mockHeaderCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new Dictionary<string, UpstreamHeaderTemplate>());

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1" },
                    UpstreamPathTemplate = "/api/aggregate",
                    UpstreamHttpMethod = new HashSet<string> { "GET" },
                },
            },
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().HaveCount(1);
        result[0].UpstreamTemplatePattern.Should().Be(expectedTemplate);
    }

    [Fact]
    public void Create_ShouldSetUpstreamHost()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder().WithKey("route1").Build();
        var routes = new List<Route> { new Route(downstreamRoute) };

        _mockTemplateCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new UpstreamPathTemplate("/api/aggregate", 1, false, "/api/aggregate"));
        _mockHeaderCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new Dictionary<string, UpstreamHeaderTemplate>());

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1" },
                    UpstreamPathTemplate = "/api/aggregate",
                    UpstreamHost = "api.example.com",
                    UpstreamHttpMethod = new HashSet<string> { "GET" },
                },
            },
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().HaveCount(1);
        result[0].UpstreamHost.Should().Be("api.example.com");
    }

    [Fact]
    public void Create_ShouldSetUpstreamHttpMethod()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder().WithKey("route1").Build();
        var routes = new List<Route> { new Route(downstreamRoute) };

        _mockTemplateCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new UpstreamPathTemplate("/api/aggregate", 1, false, "/api/aggregate"));
        _mockHeaderCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new Dictionary<string, UpstreamHeaderTemplate>());

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1" },
                    UpstreamPathTemplate = "/api/aggregate",
                    UpstreamHttpMethod = new HashSet<string> { "GET", "POST" },
                },
            },
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().HaveCount(1);
        result[0].UpstreamHttpMethod.Should().HaveCount(2);
    }

    [Fact]
    public void Create_ShouldSetRouteKeysConfig()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder().WithKey("route1").Build();
        var routes = new List<Route> { new Route(downstreamRoute) };

        _mockTemplateCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new UpstreamPathTemplate("/api/aggregate", 1, false, "/api/aggregate"));
        _mockHeaderCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new Dictionary<string, UpstreamHeaderTemplate>());

        var routeKeysConfig = new List<AggregateRouteConfig>
        {
            new AggregateRouteConfig { RouteKey = "route1", Parameter = "param1" },
        };

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1" },
                    UpstreamPathTemplate = "/api/aggregate",
                    UpstreamHttpMethod = new HashSet<string> { "GET" },
                    RouteKeysConfig = routeKeysConfig,
                },
            },
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().HaveCount(1);
        result[0].DownstreamRouteConfig.Should().BeEquivalentTo(routeKeysConfig);
    }

    [Fact]
    public void Create_ShouldSetUpstreamHeaderTemplates()
    {
        // Arrange
        var downstreamRoute = new DownstreamRouteBuilder().WithKey("route1").Build();
        var routes = new List<Route> { new Route(downstreamRoute) };

        var expectedHeaderTemplates = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Custom-Header", new UpstreamHeaderTemplate("^Value$", "Value") },
        };

        _mockTemplateCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new UpstreamPathTemplate("/api/aggregate", 1, false, "/api/aggregate"));
        _mockHeaderCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(expectedHeaderTemplates);

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1" },
                    UpstreamPathTemplate = "/api/aggregate",
                    UpstreamHttpMethod = new HashSet<string> { "GET" },
                },
            },
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().HaveCount(1);
        result[0].UpstreamHeaderTemplates.Should().BeEquivalentTo(expectedHeaderTemplates);
    }

    [Fact]
    public void Create_WithMultipleAggregates_ShouldReturnAllValid()
    {
        // Arrange
        var downstreamRoute1 = new DownstreamRouteBuilder().WithKey("route1").Build();
        var downstreamRoute2 = new DownstreamRouteBuilder().WithKey("route2").Build();

        var routes = new List<Route>
        {
            new Route(downstreamRoute1),
            new Route(downstreamRoute2),
        };

        _mockTemplateCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new UpstreamPathTemplate("/api/aggregate", 1, false, "/api/aggregate"));
        _mockHeaderCreator.Setup(x => x.Create(It.IsAny<IRouteUpstream>()))
            .Returns(new Dictionary<string, UpstreamHeaderTemplate>());

        var fileConfiguration = new FileConfiguration
        {
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route1" },
                    UpstreamPathTemplate = "/api/aggregate1",
                    UpstreamHttpMethod = new HashSet<string> { "GET" },
                },
                new FileAggregateRoute
                {
                    RouteKeys = new HashSet<string> { "route2" },
                    UpstreamPathTemplate = "/api/aggregate2",
                    UpstreamHttpMethod = new HashSet<string> { "GET" },
                },
            },
        };

        // Act
        var result = _creator.Create(fileConfiguration, routes);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IAggregatesCreator>();
    }
}
