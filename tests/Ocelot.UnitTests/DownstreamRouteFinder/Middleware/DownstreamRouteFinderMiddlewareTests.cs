using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder;
using Ocelot.DownstreamRouteFinder.Finder;
using Ocelot.DownstreamRouteFinder.Middleware;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.DownstreamRouteFinder.Middleware;

/// <summary>
/// Tests for <see cref="DownstreamRouteFinderMiddleware"/>.
/// </summary>
public class DownstreamRouteFinderMiddlewareTests
{
    private readonly Mock<IDownstreamRouteProviderFactory> _mockFactory;
    private readonly Mock<IDownstreamRouteProvider> _mockProvider;
    private readonly Mock<IInternalConfiguration> _mockInternalConfiguration;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public DownstreamRouteFinderMiddlewareTests()
    {
        _mockFactory = new Mock<IDownstreamRouteProviderFactory>();
        _mockProvider = new Mock<IDownstreamRouteProvider>();
        _mockInternalConfiguration = new Mock<IInternalConfiguration>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _nextCalled = false;
        _httpContext = new DefaultHttpContext();

        // Setup factory to return provider
        _mockFactory
            .Setup(x => x.Get(It.IsAny<IInternalConfiguration>()))
            .Returns(_mockProvider.Object);
    }

    private RequestDelegate CreateNextDelegate()
    {
        return context =>
        {
            _nextCalled = true;
            return Task.CompletedTask;
        };
    }

    private void GivenInternalConfiguration()
    {
        _httpContext.Items.SetIInternalConfiguration(_mockInternalConfiguration.Object);
    }

    private void GivenAGetRequest(string path = "/api/test", string queryString = "")
    {
        _httpContext.Request.Method = HttpMethods.Get;
        _httpContext.Request.Path = path;
        if (!string.IsNullOrEmpty(queryString))
        {
            _httpContext.Request.QueryString = new QueryString(queryString);
        }
    }

    private void GivenHostHeader(string host)
    {
        _httpContext.Request.Headers["Host"] = host;
    }

    private void GivenHeaders(Dictionary<string, string> headers)
    {
        foreach (var header in headers)
        {
            _httpContext.Request.Headers[header.Key] = header.Value;
        }
    }

    private void GivenProviderReturnsRoute()
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/downstream")
            .Build();

        var route = new Route(downstreamRoute);
        var placeholders = new List<PlaceholderNameAndValue>();
        var holder = new DownstreamRouteHolder(placeholders, route);

        _mockProvider
            .Setup(x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns(new OkResponse<DownstreamRouteHolder>(holder));
    }

    private void GivenProviderReturnsRouteWithPlaceholders(List<PlaceholderNameAndValue> placeholders)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/{id}/resource")
            .Build();

        var route = new Route(downstreamRoute);
        var holder = new DownstreamRouteHolder(placeholders, route);

        _mockProvider
            .Setup(x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns(new OkResponse<DownstreamRouteHolder>(holder));
    }

    private void GivenProviderReturnsError(Error error)
    {
        _mockProvider
            .Setup(x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns(new ErrorResponse<DownstreamRouteHolder>(error));
    }

    [Fact]
    public async Task Invoke_ShouldCallProviderWithCorrectParameters()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest("/api/test", "?param=value");
        GivenHostHeader("localhost:5000");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockProvider.Verify(
            x => x.Get(
                "/api/test",
                "?param=value",
                "GET",
                _mockInternalConfiguration.Object,
                "localhost",
                It.IsAny<IDictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldSetDownstreamRouteOnHttpContext()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var downstreamRouteHolder = _httpContext.Items.DownstreamRouteHolder();
        downstreamRouteHolder.Should().NotBeNull();
    }

    [Fact]
    public async Task Invoke_ShouldSetTemplatePlaceholderNameAndValues()
    {
        // Arrange
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123"),
            new PlaceholderNameAndValue("{name}", "test")
        };

        GivenInternalConfiguration();
        GivenAGetRequest("/api/123/test");
        GivenHostHeader("localhost");
        GivenProviderReturnsRouteWithPlaceholders(placeholders);

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var templatePlaceholders = _httpContext.Items.TemplatePlaceholderNameAndValues();
        templatePlaceholders.Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_ShouldCallNextDelegate()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenProviderReturnsError_ShouldSetPipelineErrors()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenProviderReturnsError(new RouteNotFoundError("/api/test"));

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Errors().Should().ContainSingle();
    }

    [Fact]
    public async Task Invoke_WhenProviderReturnsError_ShouldNotCallNext()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenProviderReturnsError(new RouteNotFoundError("/api/test"));

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WhenProviderReturnsError_ShouldLogWarning()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenProviderReturnsError(new RouteNotFoundError("/api/test"));

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldLogDebugForUpstreamUrlPath()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest("/api/test");
        GivenHostHeader("localhost");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Invoke_ShouldExtractHostWithoutPort()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("api.example.com:8080");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockProvider.Verify(
            x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                "api.example.com", // Host without port
                It.IsAny<IDictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldPassHostWithoutPort_WhenNoPortInHeader()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("api.example.com");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockProvider.Verify(
            x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                "api.example.com",
                It.IsAny<IDictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldPassUpstreamHeadersToProvider()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenHeaders(new Dictionary<string, string>
        {
            { "X-Custom-Header", "CustomValue" },
            { "Accept", "application/json" }
        });
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockProvider.Verify(
            x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                It.IsAny<string>(),
                It.Is<IDictionary<string, string>>(h =>
                    h.ContainsKey("X-Custom-Header") &&
                    h.ContainsKey("Accept"))),
            Times.Once);
    }

    [Fact]
    public void Constructor_ShouldInitializeMiddleware()
    {
        // Act
        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("DownstreamRouteFinderMiddleware");
    }

    [Fact]
    public async Task Invoke_ShouldGetProviderFromFactory()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockFactory.Verify(
            x => x.Get(_mockInternalConfiguration.Object),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithDifferentHttpMethods_ShouldPassMethodToProvider()
    {
        // Test various HTTP methods
        var methods = new[] { "GET", "POST", "PUT", "DELETE", "PATCH", "OPTIONS", "HEAD" };

        foreach (var method in methods)
        {
            // Arrange
            _httpContext = new DefaultHttpContext();
            _httpContext.Request.Method = method;
            _httpContext.Request.Path = "/api/test";
            _nextCalled = false;

            GivenInternalConfiguration();
            GivenHostHeader("localhost");
            GivenProviderReturnsRoute();

            var middleware = new DownstreamRouteFinderMiddleware(
                CreateNextDelegate(),
                _mockLoggerFactory.Object,
                _mockFactory.Object);

            // Act
            await middleware.Invoke(_httpContext);

            // Assert
            _mockProvider.Verify(
                x => x.Get(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    method,
                    It.IsAny<IInternalConfiguration>(),
                    It.IsAny<string>(),
                    It.IsAny<IDictionary<string, string>>()),
                Times.Once);

            // Reset mock for next iteration
            _mockProvider.Invocations.Clear();
        }
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldSetAllErrors()
    {
        // Arrange
        var errors = new List<Error>
        {
            new RouteNotFoundError("/api/test"),
            new FakeError("Additional error")
        };

        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");

        _mockProvider
            .Setup(x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                It.IsAny<string>(),
                It.IsAny<IDictionary<string, string>>()))
            .Returns(new ErrorResponse<DownstreamRouteHolder>(errors));

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Errors().Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_WithMultiValueHeaders_ShouldConcatenateWithSemicolon()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        _httpContext.Request.Headers["Accept"] = new Microsoft.Extensions.Primitives.StringValues(new[] { "text/html", "application/json" });
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockProvider.Verify(
            x => x.Get(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IInternalConfiguration>(),
                It.IsAny<string>(),
                It.Is<IDictionary<string, string>>(h =>
                    h["Accept"].Contains("text/html") &&
                    h["Accept"].Contains("application/json"))),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldLogDownstreamTemplates_WhenSuccess()
    {
        // Arrange
        GivenInternalConfiguration();
        GivenAGetRequest();
        GivenHostHeader("localhost");
        GivenProviderReturnsRoute();

        var middleware = new DownstreamRouteFinderMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.AtLeast(2));
    }

    private class RouteNotFoundError : Error
    {
        public RouteNotFoundError(string path)
            : base($"Unable to find downstream route for path: {path}", OcelotErrorCode.UnableToFindDownstreamRouteError, 404)
        {
        }
    }

    private class FakeError : Error
    {
        public FakeError(string message)
            : base(message, OcelotErrorCode.UnknownError, 500)
        {
        }
    }
}
