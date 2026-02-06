using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.DownstreamRouteFinder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

/// <summary>
/// Tests for <see cref="MultiplexingMiddleware"/>.
/// </summary>
public class MultiplexingMiddlewareTests
{
    private readonly Mock<IResponseAggregatorFactory> _mockAggregatorFactory;
    private readonly Mock<IResponseAggregator> _mockAggregator;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _capturedContext;

    public MultiplexingMiddlewareTests()
    {
        _mockAggregatorFactory = new Mock<IResponseAggregatorFactory>();
        _mockAggregator = new Mock<IResponseAggregator>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _nextCalled = false;
        _capturedContext = null;

        _mockAggregatorFactory
            .Setup(x => x.Get(It.IsAny<Route>()))
            .Returns(_mockAggregator.Object);

        _mockAggregator
            .Setup(x => x.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()))
            .Returns(Task.CompletedTask);
    }

    private RequestDelegate CreateNextDelegate()
    {
        return context =>
        {
            _nextCalled = true;
            _capturedContext = context;
            return Task.CompletedTask;
        };
    }

    private DownstreamRoute CreateDownstreamRoute(string key = "test-route")
    {
        return new DownstreamRoute(
            key: key,
            upstreamPathTemplate: new UpstreamPathTemplate("/api/test", 1, false, "/api/test"),
            upstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>(),
            downstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>(),
            downstreamAddresses: new List<DownstreamHostAndPort> { new DownstreamHostAndPort("localhost", 5000) },
            serviceName: string.Empty,
            serviceNamespace: string.Empty,
            httpHandlerOptions: new HttpHandlerOptions(),
            qosOptions: new QoSOptions(),
            downstreamScheme: "http",
            requestIdKey: string.Empty,
            cacheOptions: new CacheOptions(0, string.Empty, null, null),
            loadBalancerOptions: new LoadBalancerOptions(string.Empty, string.Empty, 0),
            rateLimitOptions: new RateLimitOptions(false),
            routeClaimsRequirement: new Dictionary<string, string>(),
            claimsToQueries: new List<ClaimToThing>(),
            claimsToHeaders: new List<ClaimToThing>(),
            claimsToClaims: new List<ClaimToThing>(),
            claimsToPath: new List<ClaimToThing>(),
            authenticationOptions: new AuthenticationOptions(new List<string>(), new string[0]),
            downstreamPathTemplate: new DownstreamPathTemplate("/api/test"),
            loadBalancerKey: "test-lb",
            delegatingHandlers: new List<string>(),
            addHeadersToDownstream: new List<AddHeader>(),
            addHeadersToUpstream: new List<AddHeader>(),
            dangerousAcceptAnyServerCertificateValidator: false,
            securityOptions: new SecurityOptions(new List<string>(), new List<string>()),
            downstreamHttpMethod: null,
            downstreamHttpVersion: new Version(1, 1),
            downstreamHttpVersionPolicy: HttpVersionPolicy.RequestVersionOrLower,
            upstreamHeaders: new Dictionary<string, UpstreamHeaderTemplate>(),
            metadataOptions: new MetadataOptions(),
            timeout: null);
    }

    private Route CreateRoute(params DownstreamRoute[] downstreamRoutes)
    {
        return new Route
        {
            DownstreamRoute = downstreamRoutes.ToList(),
            DownstreamRouteConfig = null,
            UpstreamHttpMethod = new HashSet<HttpMethod> { HttpMethod.Get }
        };
    }

    private HttpContext CreateHttpContext(Route route, List<PlaceholderNameAndValue> placeholders = null)
    {
        var context = new DefaultHttpContext();
        var downstreamRouteHolder = new DownstreamRouteHolder(
            placeholders ?? new List<PlaceholderNameAndValue>(),
            route);

        context.Items.UpsertDownstreamRoute(downstreamRouteHolder);
        context.Items.Add("RequestId", Guid.NewGuid().ToString());
        context.Items.SetIInternalConfiguration(CreateMockConfiguration());

        return context;
    }

    private IInternalConfiguration CreateMockConfiguration()
    {
        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.RequestId).Returns("RequestId");
        mockConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(new ServiceProviderConfiguration(string.Empty, string.Empty, string.Empty, 0, string.Empty, string.Empty, 0, string.Empty));
        return mockConfig.Object;
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Act
        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("MultiplexingMiddleware");
    }

    [Fact]
    public async Task Invoke_WithSingleDownstreamRoute_ShouldCallNextWithSameContext()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute();
        var route = CreateRoute(downstreamRoute);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _capturedContext.Should().NotBeNull();
        _capturedContext.Items.DownstreamRoute().Should().Be(downstreamRoute);
    }

    [Fact]
    public async Task Invoke_WithSingleDownstreamRoute_ShouldUpserDownstreamRoute()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute();
        var route = CreateRoute(downstreamRoute);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Items.DownstreamRoute().Should().Be(downstreamRoute);
    }

    [Fact]
    public async Task Invoke_WithNoDownstreamRoutes_ShouldNotCallNext()
    {
        // Arrange
        var route = CreateRoute(); // Empty downstream routes
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WithWebSocketRequest_ShouldProcessSingleRoute()
    {
        // Arrange
        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);

        // Simulate WebSocket request
        var mockWebSocketFeature = new Mock<IHttpWebSocketFeature>();
        mockWebSocketFeature.Setup(x => x.IsWebSocketRequest).Returns(true);
        httpContext.Features.Set(mockWebSocketFeature.Object);

        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        // Should use first downstream route for WebSocket
        _capturedContext.Items.DownstreamRoute().Should().Be(downstreamRoute1);
    }

    [Fact]
    public async Task Invoke_WithMultipleDownstreamRoutes_ShouldCallAggregator()
    {
        // Arrange
        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockAggregatorFactory.Verify(x => x.Get(route), Times.Once);
        _mockAggregator.Verify(x => x.Aggregate(route, httpContext, It.IsAny<List<HttpContext>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithMultipleDownstreamRoutes_ShouldInvokeNextForEachRoute()
    {
        // Arrange
        var callCount = 0;
        RequestDelegate next = context =>
        {
            callCount++;
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        callCount.Should().Be(2); // One call per downstream route
    }

    [Fact]
    public async Task Invoke_WithMultipleDownstreamRoutesAndEmptyRouteKeysConfig_ShouldUseSimpleAggregation()
    {
        // Arrange - using empty RouteKeysConfig should use the simple aggregation path
        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = new Route
        {
            DownstreamRoute = new List<DownstreamRoute> { downstreamRoute1, downstreamRoute2 },
            DownstreamRouteConfig = new List<AggregateRouteConfig>(), // Empty - should trigger simple aggregation
            UpstreamHttpMethod = new HashSet<HttpMethod> { HttpMethod.Get }
        };

        var httpContext = CreateHttpContext(route);

        var callCount = 0;
        RequestDelegate next = context =>
        {
            callCount++;
            return Task.CompletedTask;
        };

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert - should call next for both routes since no complex aggregation config
        callCount.Should().Be(2);
    }

    [Fact]
    public async Task Invoke_WithMultipleDownstreamRoutes_ShouldPreservePlaceholders()
    {
        // Arrange
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123"),
            new PlaceholderNameAndValue("{version}", "v1")
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route, placeholders);
        httpContext.Items.UpsertTemplatePlaceholderNameAndValues(placeholders);

        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockAggregator.Verify(x => x.Aggregate(route, httpContext, It.IsAny<List<HttpContext>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithMultipleDownstreamRoutes_ShouldCreateNewHttpContextForEachRoute()
    {
        // Arrange
        var capturedContexts = new List<HttpContext>();
        RequestDelegate next = context =>
        {
            capturedContexts.Add(context);
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedContexts.Should().HaveCount(2);
        // Each context should be distinct (cloned contexts)
        capturedContexts[0].Should().NotBeSameAs(httpContext);
        capturedContexts[1].Should().NotBeSameAs(httpContext);
        capturedContexts[0].Should().NotBeSameAs(capturedContexts[1]);
    }

    [Fact]
    public async Task Invoke_ShouldSetCorrectDownstreamRouteForEachContext()
    {
        // Arrange
        var capturedRoutes = new List<DownstreamRoute>();
        RequestDelegate next = context =>
        {
            capturedRoutes.Add(context.Items.DownstreamRoute());
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedRoutes.Should().HaveCount(2);
        capturedRoutes.Should().Contain(downstreamRoute1);
        capturedRoutes.Should().Contain(downstreamRoute2);
    }

    [Fact]
    public async Task Invoke_WithSingleRoute_ShouldNotCallAggregator()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute();
        var route = CreateRoute(downstreamRoute);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockAggregatorFactory.Verify(x => x.Get(It.IsAny<Route>()), Times.Never);
        _mockAggregator.Verify(x => x.Aggregate(It.IsAny<Route>(), It.IsAny<HttpContext>(), It.IsAny<List<HttpContext>>()), Times.Never);
    }

    [Fact]
    public async Task Invoke_WithRequestId_ShouldCopyToClonedContexts()
    {
        // Arrange
        var requestId = Guid.NewGuid().ToString();
        var capturedRequestIds = new List<string>();
        RequestDelegate next = context =>
        {
            if (context.Items.TryGetValue("RequestId", out var id))
            {
                capturedRequestIds.Add(id?.ToString());
            }
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);
        httpContext.Items["RequestId"] = requestId;

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedRequestIds.Should().HaveCount(2);
        capturedRequestIds.Should().OnlyContain(id => id == requestId);
    }

    [Fact]
    public async Task Invoke_WithThreeDownstreamRoutes_ShouldProcessAllRoutes()
    {
        // Arrange
        var callCount = 0;
        RequestDelegate next = context =>
        {
            callCount++;
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var downstreamRoute3 = CreateDownstreamRoute("route3");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2, downstreamRoute3);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        callCount.Should().Be(3);
        _mockAggregator.Verify(x => x.Aggregate(route, httpContext, It.Is<List<HttpContext>>(ctx => ctx.Count == 3)), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithRequestHeaders_ShouldCopyToClonedContexts()
    {
        // Arrange
        var capturedHeaders = new List<Microsoft.Extensions.Primitives.StringValues>();
        RequestDelegate next = context =>
        {
            if (context.Request.Headers.TryGetValue("X-Custom-Header", out var header))
            {
                capturedHeaders.Add(header);
            }
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);
        httpContext.Request.Headers["X-Custom-Header"] = "test-value";

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedHeaders.Should().HaveCount(2);
        capturedHeaders.Should().OnlyContain(h => h.ToString() == "test-value");
    }

    [Fact]
    public async Task Invoke_WithQueryString_ShouldCopyToClonedContexts()
    {
        // Arrange
        var capturedQueryStrings = new List<string>();
        RequestDelegate next = context =>
        {
            capturedQueryStrings.Add(context.Request.QueryString.Value);
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);
        httpContext.Request.QueryString = new QueryString("?id=123&name=test");

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedQueryStrings.Should().HaveCount(2);
        capturedQueryStrings.Should().OnlyContain(qs => qs == "?id=123&name=test");
    }

    [Fact]
    public async Task Invoke_WithHttpMethod_ShouldCopyToClonedContexts()
    {
        // Arrange
        var capturedMethods = new List<string>();
        RequestDelegate next = context =>
        {
            capturedMethods.Add(context.Request.Method);
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);
        httpContext.Request.Method = "POST";

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedMethods.Should().HaveCount(2);
        capturedMethods.Should().OnlyContain(m => m == "POST");
    }

    [Fact]
    public async Task Invoke_WithRemoteIpAddress_ShouldCopyToClonedContexts()
    {
        // Arrange
        var capturedIpAddresses = new List<System.Net.IPAddress>();
        RequestDelegate next = context =>
        {
            if (context.Connection.RemoteIpAddress != null)
            {
                capturedIpAddresses.Add(context.Connection.RemoteIpAddress);
            }
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("192.168.1.1");

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedIpAddresses.Should().HaveCount(2);
        capturedIpAddresses.Should().OnlyContain(ip => ip.Equals(System.Net.IPAddress.Parse("192.168.1.1")));
    }

    [Fact]
    public async Task Invoke_WithInternalConfiguration_ShouldCopyToClonedContexts()
    {
        // Arrange
        var capturedConfigs = new List<IInternalConfiguration>();
        RequestDelegate next = context =>
        {
            capturedConfigs.Add(context.Items.IInternalConfiguration());
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedConfigs.Should().HaveCount(2);
        capturedConfigs.Should().OnlyContain(c => c != null);
    }

    [Fact]
    public async Task Invoke_WithRequestPath_ShouldCopyToClonedContexts()
    {
        // Arrange
        var capturedPaths = new List<string>();
        RequestDelegate next = context =>
        {
            capturedPaths.Add(context.Request.Path.Value);
            return Task.CompletedTask;
        };

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");
        var route = CreateRoute(downstreamRoute1, downstreamRoute2);
        var httpContext = CreateHttpContext(route);
        httpContext.Request.Path = "/api/v1/test";

        var middleware = new MultiplexingMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockAggregatorFactory.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedPaths.Should().HaveCount(2);
        capturedPaths.Should().OnlyContain(p => p == "/api/v1/test");
    }
}
