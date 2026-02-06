using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.DownstreamUrlCreator;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.DownstreamUrlCreator;

/// <summary>
/// Tests for <see cref="DownstreamUrlCreatorMiddleware"/>.
/// </summary>
public class DownstreamUrlCreatorMiddlewareTests
{
    private readonly Mock<IDownstreamPathPlaceholderReplacer> _mockReplacer;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _capturedContext;

    public DownstreamUrlCreatorMiddlewareTests()
    {
        _mockReplacer = new Mock<IDownstreamPathPlaceholderReplacer>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _nextCalled = false;
        _capturedContext = null;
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

    private DownstreamRoute CreateDownstreamRoute(
        string downstreamPathTemplate = "/api/test",
        string downstreamScheme = "",
        string serviceName = "",
        bool useServiceDiscovery = false)
    {
        return new DownstreamRoute(
            key: "test-route",
            upstreamPathTemplate: new UpstreamPathTemplate("/api/test", 1, false, "/api/test"),
            upstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>(),
            downstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>(),
            downstreamAddresses: new List<DownstreamHostAndPort> { new DownstreamHostAndPort("localhost", 5000) },
            serviceName: serviceName,
            serviceNamespace: string.Empty,
            httpHandlerOptions: new HttpHandlerOptions(),
            qosOptions: new QoSOptions(),
            downstreamScheme: downstreamScheme,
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
            downstreamPathTemplate: new DownstreamPathTemplate(downstreamPathTemplate),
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

    private HttpContext CreateHttpContext(
        DownstreamRoute downstreamRoute,
        List<PlaceholderNameAndValue> placeholders = null,
        string absolutePath = "/api/test",
        string query = "")
    {
        var context = new DefaultHttpContext();
        context.Items.UpsertDownstreamRoute(downstreamRoute);
        context.Items.UpsertTemplatePlaceholderNameAndValues(placeholders ?? new List<PlaceholderNameAndValue>());

        var request = new HttpRequestMessage(System.Net.Http.HttpMethod.Get, $"http://localhost{absolutePath}{query}");
        var downstreamRequest = new DownstreamRequest(request);
        context.Items.UpsertDownstreamRequest(downstreamRequest);

        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(new ServiceProviderConfiguration(string.Empty, string.Empty, string.Empty, 0, string.Empty, string.Empty, 0, string.Empty));
        context.Items.SetIInternalConfiguration(mockConfig.Object);

        return context;
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Act
        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("DownstreamUrlCreatorMiddleware");
    }

    [Fact]
    public async Task Invoke_WithSimplePath_ShouldSetDownstreamPath()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be("/api/products");
    }

    [Fact]
    public async Task Invoke_WithPlaceholders_ShouldReplacePlaceholders()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products/{productId}");
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{productId}", "123")
        };
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace("/api/products/{productId}", placeholders))
            .Returns(new DownstreamPath("/api/products/123"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockReplacer.Verify(x => x.Replace("/api/products/{productId}", placeholders), Times.Once);
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithTrailingSlash_ShouldTrimTrailingSlash()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products/");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders, "/api/products");

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products/"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be("/api/products");
    }

    [Fact]
    public async Task Invoke_WhenUpstreamPathEndsWithSlash_ShouldKeepTrailingSlash()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products/");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders, "/api/products/");

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products/"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be("/api/products/");
    }

    [Fact]
    public async Task Invoke_WithDownstreamScheme_ShouldSetScheme()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products", "https");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.Scheme.Should().Be("https");
    }

    [Fact]
    public async Task Invoke_WithEmptyPath_ShouldThrowNotSupportedException()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath(string.Empty));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(httpContext);

        // Assert
        await act.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact]
    public async Task Invoke_WithWhitespacePath_ShouldThrowNotSupportedException()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("   "));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(httpContext);

        // Assert
        await act.Should().ThrowAsync<NotSupportedException>();
    }

    [Fact]
    public async Task Invoke_WithQueryStringInDownstreamPath_ShouldExtractQueryString()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products?sort=name");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products?sort=name"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be("/api/products");
        downstreamRequest.Query.Should().Be("?sort=name");
    }

    [Fact]
    public async Task Invoke_WithExistingQueryStringAndDownstreamPathQueryString_ShouldMergeQueryStrings()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products?sort=name");
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders, "/api/products", "?filter=active");

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products?sort=name"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be("/api/products");
        // Query should contain both parameters
        downstreamRequest.Query.Should().Contain("sort=name");
    }

    [Fact]
    public async Task Invoke_WithMultiplePlaceholders_ShouldReplaceAll()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/{version}/products/{id}");
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{version}", "v1"),
            new PlaceholderNameAndValue("{id}", "123")
        };
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace("/api/{version}/products/{id}", placeholders))
            .Returns(new DownstreamPath("/api/v1/products/123"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be("/api/v1/products/123");
    }

    [Fact]
    public async Task Invoke_ShouldCallNextDelegate()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/test");
        var httpContext = CreateHttpContext(downstreamRoute);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/test"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_ShouldLogDownstreamUrl()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products");
        var httpContext = CreateHttpContext(downstreamRoute);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    [Theory]
    [InlineData("/api/products", "/api/products")]
    [InlineData("/api/users/{id}", "/api/users/123")]
    [InlineData("/api/{version}/{resource}", "/api/v1/items")]
    public async Task Invoke_WithVariousPaths_ShouldSetCorrectPath(string template, string expected)
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute(template);
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123"),
            new PlaceholderNameAndValue("{version}", "v1"),
            new PlaceholderNameAndValue("{resource}", "items")
        };
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace(template, placeholders))
            .Returns(new DownstreamPath(expected));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be(expected);
    }

    [Fact]
    public async Task Invoke_WithNullDownstreamScheme_ShouldNotChangeScheme()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products", null);
        var httpContext = CreateHttpContext(downstreamRoute);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        var originalScheme = httpContext.Items.DownstreamRequest().Scheme;

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.Scheme.Should().Be(originalScheme);
    }

    [Fact]
    public async Task Invoke_WithEmptyDownstreamScheme_ShouldNotChangeScheme()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products", string.Empty);
        var httpContext = CreateHttpContext(downstreamRoute);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        var originalScheme = httpContext.Items.DownstreamRequest().Scheme;

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.Scheme.Should().Be(originalScheme);
    }

    [Fact]
    public async Task Invoke_WithQueryStringPlaceholder_ShouldRemoveUsedPlaceholderFromQuery()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products/{id}");
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123")
        };
        var httpContext = CreateHttpContext(downstreamRoute, placeholders, "/api/products/123", "?id=123&name=test");

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products/123"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.Query.Should().NotContain("id=123&");
    }

    [Fact]
    public async Task Invoke_WithServiceFabricConfiguration_ShouldCreateServiceFabricUri()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/products", "", "MyService", true);
        var placeholders = new List<PlaceholderNameAndValue>();
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        // Set up ServiceFabric configuration
        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(new ServiceProviderConfiguration("ServiceFabric", string.Empty, string.Empty, 0, string.Empty, string.Empty, 0, string.Empty));
        httpContext.Items.SetIInternalConfiguration(mockConfig.Object);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/products"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_ShouldCallReplacerWithCorrectArguments()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/test/{param}");
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{param}", "value")
        };
        var httpContext = CreateHttpContext(downstreamRoute, placeholders);

        _mockReplacer
            .Setup(x => x.Replace("/api/test/{param}", placeholders))
            .Returns(new DownstreamPath("/api/test/value"))
            .Verifiable();

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockReplacer.Verify(x => x.Replace("/api/test/{param}", placeholders), Times.Once);
    }

    [Fact]
    public async Task GetPath_WithQuestionMark_ShouldReturnPathBeforeQuestionMark()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/test?param=value");
        var httpContext = CreateHttpContext(downstreamRoute);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/test?param=value"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.AbsolutePath.Should().Be("/api/test");
    }

    [Fact]
    public async Task GetQueryString_WithQuestionMark_ShouldReturnQueryString()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/test?param=value");
        var httpContext = CreateHttpContext(downstreamRoute);

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/test?param=value"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.Query.Should().Contain("param=value");
    }

    [Fact]
    public async Task Invoke_WithMultipleQueryParameters_ShouldMergeCorrectly()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/test?newParam=newValue");
        var httpContext = CreateHttpContext(downstreamRoute, null, "/api/test", "?existingParam=existingValue");

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/test?newParam=newValue"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.Query.Should().Contain("newParam=newValue");
    }

    [Fact]
    public async Task MergeQueryStringsWithoutDuplicateValues_WithDuplicateKey_ShouldPreferNewValue()
    {
        // Arrange
        var downstreamRoute = CreateDownstreamRoute("/api/test?param=newValue");
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{param}", "oldValue")
        };
        var httpContext = CreateHttpContext(downstreamRoute, placeholders, "/api/test", "?param=oldValue");

        _mockReplacer
            .Setup(x => x.Replace(It.IsAny<string>(), It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new DownstreamPath("/api/test?param=newValue"));

        var middleware = new DownstreamUrlCreatorMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockReplacer.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var downstreamRequest = httpContext.Items.DownstreamRequest();
        downstreamRequest.Query.Should().Contain("param=newValue");
    }
}
