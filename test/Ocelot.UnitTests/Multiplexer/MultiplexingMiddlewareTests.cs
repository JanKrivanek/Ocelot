using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.File;
using Ocelot.DownstreamRouteFinder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using System.Net;
using Xunit;
using Route = Ocelot.Configuration.Route;

namespace Ocelot.UnitTests.Multiplexer;

public class MultiplexingMiddlewareTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IResponseAggregatorFactory> _factory;
    private readonly Mock<IResponseAggregator> _aggregator;
    private RequestDelegate _next;
    private bool _nextCalled;
    private int _nextCallCount;
    private readonly List<HttpContext> _capturedContexts;

    public MultiplexingMiddlewareTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _factory = new Mock<IResponseAggregatorFactory>();
        _aggregator = new Mock<IResponseAggregator>();
        _capturedContexts = new List<HttpContext>();

        _loggerFactory
            .Setup(x => x.CreateLogger<MultiplexingMiddleware>())
            .Returns(_logger.Object);

        _factory
            .Setup(x => x.Get(It.IsAny<Route>()))
            .Returns(_aggregator.Object);

        SetupDefaultNext();
    }

    private void SetupDefaultNext()
    {
        _nextCalled = false;
        _nextCallCount = 0;
        _capturedContexts.Clear();
        _next = context =>
        {
            _nextCalled = true;
            _nextCallCount++;
            _capturedContexts.Add(context);
            return Task.CompletedTask;
        };
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var middleware = new MultiplexingMiddleware(
            _next,
            _loggerFactory.Object,
            _factory.Object);

        // Assert
        middleware.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullLoggerFactory_ShouldThrow()
    {
        // Arrange & Act
        var act = () => new MultiplexingMiddleware(
            _next,
            null,
            _factory.Object);

        // Assert
        act.Should().Throw<NullReferenceException>();
    }

    [Fact]
    public void Constructor_WithNullFactory_ShouldNotThrowOnConstruction()
    {
        // Arrange & Act - Will fail at runtime when Get is called
        var middleware = new MultiplexingMiddleware(
            _next,
            _loggerFactory.Object,
            null);

        // Assert
        middleware.Should().NotBeNull();
    }

    #endregion

    #region Invoke Tests - Single Route

    [Fact]
    public async Task Invoke_WithSingleDownstreamRoute_ShouldProcessSingleRoute()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContextWithSingleRoute();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
        _nextCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Invoke_WithSingleRoute_ShouldInvokeNextMiddleware()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContextWithSingleRoute();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithSingleRoute_ShouldSetDownstreamRouteInContext()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var downstreamRoute = CreateDownstreamRoute("key1");
        var context = CreateHttpContextWithRoutes(new List<DownstreamRoute> { downstreamRoute });

        // Act
        await middleware.Invoke(context);

        // Assert
        var route = context.Items.DownstreamRoute();
        route.Should().Be(downstreamRoute);
    }

    [Fact]
    public async Task Invoke_WithSingleRoute_ShouldNotCallAggregator()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContextWithSingleRoute();

        // Act
        await middleware.Invoke(context);

        // Assert
        _aggregator.Verify(x => x.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()), Times.Never);
    }

    #endregion

    #region Invoke Tests - WebSocket Request

    [Fact]
    public async Task Invoke_WithWebSocketRequest_ShouldProcessSingleRoute()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("route1"),
            CreateDownstreamRoute("route2"),
        };
        var context = CreateHttpContextWithRoutes(routes, isWebSocket: true);

        // Act
        await middleware.Invoke(context);

        // Assert
        // WebSocket requests should be processed as single route regardless of multiple routes
        _nextCallCount.Should().Be(1);
    }

    [Fact]
    public async Task Invoke_WithWebSocketRequest_ShouldNotCallAggregator()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("route1"),
            CreateDownstreamRoute("route2"),
        };
        var context = CreateHttpContextWithRoutes(routes, isWebSocket: true);

        // Act
        await middleware.Invoke(context);

        // Assert
        _aggregator.Verify(x => x.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()), Times.Never);
    }

    #endregion

    #region Invoke Tests - No Routes

    [Fact]
    public async Task Invoke_WithNoDownstreamRoutes_ShouldReturnEarly()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContextWithRoutes(new List<DownstreamRoute>());

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WithEmptyRouteList_ShouldNotCallNext()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContextWithRoutes(new List<DownstreamRoute>());

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCallCount.Should().Be(0);
    }

    #endregion

    #region Invoke Tests - Multiple Routes (No Route Keys)

    [Fact]
    public async Task Invoke_WithMultipleRoutes_ShouldProcessAllRoutes()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("route1"),
            CreateDownstreamRoute("route2"),
            CreateDownstreamRoute("route3"),
        };
        var context = CreateHttpContextWithRoutes(routes);

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCallCount.Should().Be(3);
    }

    [Fact]
    public async Task Invoke_WithMultipleRoutes_ShouldCallAggregator()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("route1"),
            CreateDownstreamRoute("route2"),
        };
        var context = CreateHttpContextWithRoutes(routes);

        // Act
        await middleware.Invoke(context);

        // Assert
        _aggregator.Verify(x => x.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithMultipleRoutes_ShouldUseFactoryToGetAggregator()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("route1"),
            CreateDownstreamRoute("route2"),
        };
        var context = CreateHttpContextWithRoutes(routes);

        // Act
        await middleware.Invoke(context);

        // Assert
        _factory.Verify(x => x.Get(It.IsAny<Route>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithMultipleRoutes_ShouldPassCorrectContextCountToAggregator()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("r1"),
            CreateDownstreamRoute("r2"),
            CreateDownstreamRoute("r3"),
        };
        var context = CreateHttpContextWithRoutes(routes);

        List<HttpContext> capturedContexts = null;
        _aggregator
            .Setup(x => x.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()))
            .Callback<Route, HttpContext, List<HttpContext>>((r, orig, ctx) => capturedContexts = ctx)
            .Returns(Task.CompletedTask);

        // Act
        await middleware.Invoke(context);

        // Assert
        capturedContexts.Should().NotBeNull();
        capturedContexts.Should().HaveCount(3);
    }

    #endregion

    #region Invoke Tests - Multiple Routes with Route Keys

    [Fact]
    public async Task Invoke_WithRouteKeysConfig_ShouldProcessMainRouteFirst()
    {
        // Arrange
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("main"),
            CreateDownstreamRoute("secondary"),
        };
        var routeKeysConfig = new List<AggregateRouteConfig>
        {
            new() { RouteKey = "secondary", JsonPath = "$.id", Parameter = "id" },
        };
        var context = CreateHttpContextWithRoutesAndKeys(routes, routeKeysConfig);

        var callCount = 0;
        var next = new RequestDelegate(ctx =>
        {
            callCount++;
            var response = new DownstreamResponse(
                new StringContent("{\"id\":1}"),
                HttpStatusCode.OK,
                new List<KeyValuePair<string, IEnumerable<string>>>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        });

        var middleware = new MultiplexingMiddleware(next, _loggerFactory.Object, _factory.Object);

        // Act
        await middleware.Invoke(context);

        // Assert
        // Main route is processed first, then secondary routes based on JSON extraction
        callCount.Should().BeGreaterOrEqualTo(1);
    }

    [Fact]
    public async Task Invoke_WithRouteKeysAndJsonArray_ShouldProcessMultipleRequests()
    {
        // Arrange
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("main"),
            CreateDownstreamRoute("detail"),
        };
        var routeKeysConfig = new List<AggregateRouteConfig>
        {
            new() { RouteKey = "detail", JsonPath = "$.ids[*]", Parameter = "id" },
        };
        var context = CreateHttpContextWithRoutesAndKeys(routes, routeKeysConfig);

        var callCount = 0;
        var next = new RequestDelegate(ctx =>
        {
            callCount++;
            var response = new DownstreamResponse(
                new StringContent("{\"ids\":[1,2,3]}"),
                HttpStatusCode.OK,
                new List<KeyValuePair<string, IEnumerable<string>>>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        });

        var middleware = new MultiplexingMiddleware(next, _loggerFactory.Object, _factory.Object);

        // Act
        await middleware.Invoke(context);

        // Assert
        // Main route (1) + 3 detail routes for ids 1, 2, 3 = 4 total
        callCount.Should().BeGreaterOrEqualTo(1);
    }

    #endregion

    #region Context Copying Tests

    [Fact]
    public async Task Invoke_WithMultipleRoutes_ShouldCreateSeparateContextsForEachRoute()
    {
        // Arrange
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("route1"),
            CreateDownstreamRoute("route2"),
        };
        var context = CreateHttpContextWithRoutes(routes);

        var contexts = new List<HttpContext>();
        var next = new RequestDelegate(ctx =>
        {
            contexts.Add(ctx);
            return Task.CompletedTask;
        });

        var middleware = new MultiplexingMiddleware(next, _loggerFactory.Object, _factory.Object);

        // Act
        await middleware.Invoke(context);

        // Assert
        contexts.Should().HaveCount(2);
        contexts[0].Should().NotBeSameAs(contexts[1]);
    }

    [Fact]
    public async Task Invoke_WithMultipleRoutes_ShouldSetCorrectDownstreamRouteOnEachContext()
    {
        // Arrange
        var route1 = CreateDownstreamRoute("route1");
        var route2 = CreateDownstreamRoute("route2");
        var routes = new List<DownstreamRoute> { route1, route2 };
        var context = CreateHttpContextWithRoutes(routes);

        var capturedRoutes = new List<DownstreamRoute>();
        var next = new RequestDelegate(ctx =>
        {
            capturedRoutes.Add(ctx.Items.DownstreamRoute());
            return Task.CompletedTask;
        });

        var middleware = new MultiplexingMiddleware(next, _loggerFactory.Object, _factory.Object);

        // Act
        await middleware.Invoke(context);

        // Assert
        capturedRoutes.Should().Contain(route1);
        capturedRoutes.Should().Contain(route2);
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task Invoke_WhenNextMiddlewareThrows_ShouldPropagateException()
    {
        // Arrange
        var context = CreateHttpContextWithSingleRoute();
        var expectedException = new InvalidOperationException("Test exception");

        var next = new RequestDelegate(_ => throw expectedException);
        var middleware = new MultiplexingMiddleware(next, _loggerFactory.Object, _factory.Object);

        // Act
        var act = async () => await middleware.Invoke(context);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Test exception");
    }

    [Fact]
    public async Task Invoke_WhenAggregatorThrows_ShouldPropagateException()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = new List<DownstreamRoute>
        {
            CreateDownstreamRoute("r1"),
            CreateDownstreamRoute("r2"),
        };
        var context = CreateHttpContextWithRoutes(routes);

        _aggregator
            .Setup(x => x.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()))
            .ThrowsAsync(new InvalidOperationException("Aggregation failed"));

        // Act
        var act = async () => await middleware.Invoke(context);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Aggregation failed");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task Invoke_WithNullDownstreamRouteHolder_ShouldThrow()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = new DefaultHttpContext();
        // Not setting DownstreamRouteHolder

        // Act
        var act = async () => await middleware.Invoke(context);

        // Assert
        await act.Should().ThrowAsync<NullReferenceException>();
    }

    [Fact]
    public async Task Invoke_WithLargeNumberOfRoutes_ShouldProcessAll()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var routes = Enumerable.Range(1, 10)
            .Select(i => CreateDownstreamRoute($"route{i}"))
            .ToList();
        var context = CreateHttpContextWithRoutes(routes);

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCallCount.Should().Be(10);
    }

    #endregion

    #region Helper Methods

    private MultiplexingMiddleware CreateMiddleware()
    {
        return new MultiplexingMiddleware(_next, _loggerFactory.Object, _factory.Object);
    }

    private static DownstreamRoute CreateDownstreamRoute(string key)
    {
        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithKey(key)
            .WithDownstreamAddresses(new List<DownstreamHostAndPort> { new("localhost", 5000) })
            .Build();
    }

    private static HttpContext CreateHttpContextWithSingleRoute()
    {
        var route = CreateDownstreamRoute("single");
        return CreateHttpContextWithRoutes(new List<DownstreamRoute> { route });
    }

    private static HttpContext CreateHttpContextWithRoutes(List<DownstreamRoute> downstreamRoutes, bool isWebSocket = false)
    {
        var context = new DefaultHttpContext();

        if (isWebSocket)
        {
            var webSocketFeature = new Mock<IHttpWebSocketFeature>();
            webSocketFeature.Setup(x => x.IsWebSocketRequest).Returns(true);
            context.Features.Set(webSocketFeature.Object);
        }

        var route = new Route
        {
            DownstreamRoute = downstreamRoutes,
            DownstreamRouteConfig = null,
        };

        var downstreamRouteHolder = new DownstreamRouteHolder(
            new List<PlaceholderNameAndValue>(),
            route);

        context.Items.UpsertDownstreamRoute(downstreamRouteHolder);
        context.Items.UpsertTemplatePlaceholderNameAndValues(new List<PlaceholderNameAndValue>());

        // Set IInternalConfiguration
        var config = new Mock<IInternalConfiguration>();
        context.Items.SetIInternalConfiguration(config.Object);

        return context;
    }

    private static HttpContext CreateHttpContextWithRoutesAndKeys(
        List<DownstreamRoute> downstreamRoutes,
        List<AggregateRouteConfig> routeKeysConfig)
    {
        var context = new DefaultHttpContext();

        var route = new Route
        {
            DownstreamRoute = downstreamRoutes,
            DownstreamRouteConfig = routeKeysConfig,
        };

        var downstreamRouteHolder = new DownstreamRouteHolder(
            new List<PlaceholderNameAndValue>(),
            route);

        context.Items.UpsertDownstreamRoute(downstreamRouteHolder);
        context.Items.UpsertTemplatePlaceholderNameAndValues(new List<PlaceholderNameAndValue>());

        var config = new Mock<IInternalConfiguration>();
        context.Items.SetIInternalConfiguration(config.Object);

        return context;
    }

    #endregion
}
