using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Cache;
using Ocelot.Configuration;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Cache;

/// <summary>
/// Tests for <see cref="OutputCacheMiddleware"/>.
/// </summary>
public class OutputCacheMiddlewareTests
{
    private readonly Mock<IOcelotCache<CachedResponse>> _mockCache;
    private readonly Mock<ICacheKeyGenerator> _mockCacheKeyGenerator;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;

    public OutputCacheMiddlewareTests()
    {
        _mockCache = new Mock<IOcelotCache<CachedResponse>>();
        _mockCacheKeyGenerator = new Mock<ICacheKeyGenerator>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateMiddleware()
    {
        // Arrange
        RequestDelegate next = _ => Task.CompletedTask;

        // Act
        var middleware = new OutputCacheMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockCache.Object,
            _mockCacheKeyGenerator.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be(nameof(OutputCacheMiddleware));
    }

    #endregion

    #region Invoke Tests - Cache Disabled

    [Fact]
    public async Task Invoke_CacheDisabled_ShouldCallNextAndNotInteractWithCache()
    {
        // Arrange
        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: false);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        nextCalled.Should().BeTrue();
        _mockCache.Verify(x => x.Get(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _mockCache.Verify(x => x.Add(It.IsAny<string>(), It.IsAny<CachedResponse>(), It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Never);
    }

    [Fact]
    public async Task Invoke_CacheDisabled_ZeroTtl_ShouldCallNext()
    {
        // Arrange
        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(ttlSeconds: 0);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        nextCalled.Should().BeTrue();
    }

    #endregion

    #region Invoke Tests - Cache Hit

    [Fact]
    public async Task Invoke_CacheHit_ShouldReturnCachedResponseAndNotCallNext()
    {
        // Arrange
        var nextCalled = false;
        RequestDelegate next = _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var cachedResponse = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>> { { "X-Custom", new[] { "value" } } },
            Convert.ToBase64String("cached body"u8.ToArray()),
            new Dictionary<string, IEnumerable<string>> { { "Content-Type", new[] { "text/plain" } } },
            "OK");

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("test-cache-key");

        _mockCache
            .Setup(x => x.Get("test-cache-key", "test-region"))
            .Returns(cachedResponse);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "test-region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        nextCalled.Should().BeFalse();
        var downstreamResponse = httpContext.Items.DownstreamResponse();
        downstreamResponse.Should().NotBeNull();
        downstreamResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Invoke_CacheHit_ShouldSetDownstreamResponseWithCorrectHeaders()
    {
        // Arrange
        RequestDelegate next = _ => Task.CompletedTask;

        var cachedResponse = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>> { { "X-Custom-Header", new[] { "header-value" } } },
            Convert.ToBase64String("test content"u8.ToArray()),
            new Dictionary<string, IEnumerable<string>> { { "Content-Type", new[] { "application/json" } } },
            "OK");

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("cache-key");

        _mockCache
            .Setup(x => x.Get("cache-key", "region"))
            .Returns(cachedResponse);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        var response = httpContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        response.Headers.Should().Contain(h => h.Key == "X-Custom-Header");
    }

    [Fact]
    public async Task Invoke_CacheHit_ShouldLogCacheEntry()
    {
        // Arrange
        RequestDelegate next = _ => Task.CompletedTask;

        var cachedResponse = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            Convert.ToBase64String("body"u8.ToArray()),
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("key");

        _mockCache
            .Setup(x => x.Get("key", "region"))
            .Returns(cachedResponse);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    #endregion

    #region Invoke Tests - Cache Miss

    [Fact]
    public async Task Invoke_CacheMiss_ShouldCallNext()
    {
        // Arrange
        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            // Simulate downstream response being set
            var response = new DownstreamResponse(
                new StringContent("response body"),
                HttpStatusCode.OK,
                new List<Header>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("cache-key");

        _mockCache
            .Setup(x => x.Get("cache-key", "region"))
            .Returns((CachedResponse)null);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_CacheMiss_NoErrors_ShouldAddResponseToCache()
    {
        // Arrange
        RequestDelegate next = ctx =>
        {
            var response = new DownstreamResponse(
                new StringContent("response body"),
                HttpStatusCode.OK,
                new List<Header>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("cache-key");

        _mockCache
            .Setup(x => x.Get("cache-key", "region"))
            .Returns((CachedResponse)null);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockCache.Verify(x => x.Add(
            "cache-key",
            It.Is<CachedResponse>(c => c.StatusCode == HttpStatusCode.OK),
            "region",
            TimeSpan.FromSeconds(60)),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_CacheMiss_WithErrors_ShouldNotAddToCache()
    {
        // Arrange
        RequestDelegate next = ctx =>
        {
            ctx.Items.SetError(new TestError("Test error", OcelotErrorCode.UnknownError));
            return Task.CompletedTask;
        };

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("cache-key");

        _mockCache
            .Setup(x => x.Get("cache-key", "region"))
            .Returns((CachedResponse)null);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockCache.Verify(x => x.Add(
            It.IsAny<string>(),
            It.IsAny<CachedResponse>(),
            It.IsAny<string>(),
            It.IsAny<TimeSpan>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_CacheMiss_NullResponse_ShouldNotAddToCache()
    {
        // Arrange
        RequestDelegate next = ctx =>
        {
            // Don't set a downstream response
            return Task.CompletedTask;
        };

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("cache-key");

        _mockCache
            .Setup(x => x.Get("cache-key", "region"))
            .Returns((CachedResponse)null);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockCache.Verify(x => x.Add(
            It.IsAny<string>(),
            It.Is<CachedResponse>(r => r != null),
            It.IsAny<string>(),
            It.IsAny<TimeSpan>()),
            Times.Never);
    }

    #endregion

    #region Invoke Tests - Response Caching

    [Fact]
    public async Task Invoke_ShouldCacheResponseWithCorrectTtl()
    {
        // Arrange
        const int expectedTtlSeconds = 120;
        RequestDelegate next = ctx =>
        {
            var response = new DownstreamResponse(
                new StringContent("body"),
                HttpStatusCode.OK,
                new List<Header>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("key");

        _mockCache
            .Setup(x => x.Get("key", "region"))
            .Returns((CachedResponse)null);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: expectedTtlSeconds, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockCache.Verify(x => x.Add(
            "key",
            It.IsAny<CachedResponse>(),
            "region",
            TimeSpan.FromSeconds(expectedTtlSeconds)),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldCacheResponseWithCorrectRegion()
    {
        // Arrange
        const string expectedRegion = "custom-region";
        RequestDelegate next = ctx =>
        {
            var response = new DownstreamResponse(
                new StringContent("body"),
                HttpStatusCode.OK,
                new List<Header>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("key");

        _mockCache
            .Setup(x => x.Get("key", expectedRegion))
            .Returns((CachedResponse)null);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: expectedRegion);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockCache.Verify(x => x.Add(
            It.IsAny<string>(),
            It.IsAny<CachedResponse>(),
            expectedRegion,
            It.IsAny<TimeSpan>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldCacheResponseWithHeaders()
    {
        // Arrange
        RequestDelegate next = ctx =>
        {
            var response = new DownstreamResponse(
                new StringContent("body"),
                HttpStatusCode.OK,
                new List<Header> { new("X-Custom", new[] { "value" }) },
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        CachedResponse capturedResponse = null;
        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("key");

        _mockCache
            .Setup(x => x.Get("key", "region"))
            .Returns((CachedResponse)null);

        _mockCache
            .Setup(x => x.Add("key", It.IsAny<CachedResponse>(), "region", It.IsAny<TimeSpan>()))
            .Callback<string, CachedResponse, string, TimeSpan>((k, r, reg, ttl) => capturedResponse = r);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedResponse.Should().NotBeNull();
        capturedResponse.Headers.Should().ContainKey("X-Custom");
    }

    [Fact]
    public async Task Invoke_ShouldCacheResponseWithStatusCode()
    {
        // Arrange
        RequestDelegate next = ctx =>
        {
            var response = new DownstreamResponse(
                new StringContent("created"),
                HttpStatusCode.Created,
                new List<Header>(),
                "Created");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        CachedResponse capturedResponse = null;
        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("key");

        _mockCache
            .Setup(x => x.Get("key", "region"))
            .Returns((CachedResponse)null);

        _mockCache
            .Setup(x => x.Add("key", It.IsAny<CachedResponse>(), "region", It.IsAny<TimeSpan>()))
            .Callback<string, CachedResponse, string, TimeSpan>((k, r, reg, ttl) => capturedResponse = r);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedResponse.Should().NotBeNull();
        capturedResponse.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Invoke_ShouldCacheBase64EncodedBody()
    {
        // Arrange
        const string bodyContent = "test body content";
        RequestDelegate next = ctx =>
        {
            var response = new DownstreamResponse(
                new StringContent(bodyContent),
                HttpStatusCode.OK,
                new List<Header>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        CachedResponse capturedResponse = null;
        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("key");

        _mockCache
            .Setup(x => x.Get("key", "region"))
            .Returns((CachedResponse)null);

        _mockCache
            .Setup(x => x.Add("key", It.IsAny<CachedResponse>(), "region", It.IsAny<TimeSpan>()))
            .Callback<string, CachedResponse, string, TimeSpan>((k, r, reg, ttl) => capturedResponse = r);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        capturedResponse.Should().NotBeNull();
        capturedResponse.Body.Should().NotBeNullOrEmpty();
        // The body should be base64 encoded
        var decodedBody = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(capturedResponse.Body));
        decodedBody.Should().Be(bodyContent);
    }

    #endregion

    #region Invoke Tests - Logging

    [Fact]
    public async Task Invoke_CacheEnabled_ShouldLogCheckingCache()
    {
        // Arrange
        RequestDelegate next = ctx =>
        {
            var response = new DownstreamResponse(
                new StringContent("body"),
                HttpStatusCode.OK,
                new List<Header>(),
                "OK");
            ctx.Items.UpsertDownstreamResponse(response);
            return Task.CompletedTask;
        };

        _mockCacheKeyGenerator
            .Setup(x => x.GenerateRequestCacheKey(It.IsAny<DownstreamRequest>(), It.IsAny<DownstreamRoute>()))
            .ReturnsAsync("key");

        _mockCache
            .Setup(x => x.Get("key", "region"))
            .Returns((CachedResponse)null);

        var middleware = CreateMiddleware(next);
        var httpContext = CreateHttpContext(cacheEnabled: true, ttlSeconds: 60, region: "region");

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    #endregion

    #region Helper Methods

    private OutputCacheMiddleware CreateMiddleware(RequestDelegate next)
    {
        return new OutputCacheMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockCache.Object,
            _mockCacheKeyGenerator.Object);
    }

    private static HttpContext CreateHttpContext(bool cacheEnabled = true, int ttlSeconds = 60, string region = "test-region")
    {
        var httpContext = new DefaultHttpContext();

        // Create downstream request
        var request = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var downstreamRequest = new DownstreamRequest(request);
        httpContext.Items.UpsertDownstreamRequest(downstreamRequest);

        // Create downstream route with cache options
        // UseCache is determined by TtlSeconds > 0, so set ttlSeconds to 0 if cacheEnabled is false
        var effectiveTtl = cacheEnabled ? ttlSeconds : 0;
        var cacheOptions = new CacheOptions(effectiveTtl, region, null, false);
        var downstreamRoute = CreateDownstreamRoute(cacheOptions);
        httpContext.Items.UpsertDownstreamRoute(downstreamRoute);

        // Initialize errors list
        httpContext.Items.UpsertErrors(new List<Error>());

        return httpContext;
    }

    private static DownstreamRoute CreateDownstreamRoute(CacheOptions cacheOptions)
    {
        return new DownstreamRoute(
            key: "test-key",
            upstreamPathTemplate: null,
            upstreamHeadersFindAndReplace: null,
            downstreamHeadersFindAndReplace: null,
            downstreamAddresses: new List<DownstreamHostAndPort>(),
            serviceName: null,
            serviceNamespace: null,
            httpHandlerOptions: null,
            qosOptions: null,
            downstreamScheme: "http",
            requestIdKey: null,
            cacheOptions: cacheOptions,
            loadBalancerOptions: null,
            rateLimitOptions: null,
            routeClaimsRequirement: null,
            claimsToQueries: null,
            claimsToHeaders: null,
            claimsToClaims: null,
            claimsToPath: null,
            authenticationOptions: null,
            downstreamPathTemplate: new DownstreamPathTemplate("/api/test"),
            loadBalancerKey: "test-lb-key",
            delegatingHandlers: null,
            addHeadersToDownstream: null,
            addHeadersToUpstream: null,
            dangerousAcceptAnyServerCertificateValidator: false,
            securityOptions: null,
            downstreamHttpMethod: null,
            downstreamHttpVersion: null,
            downstreamHttpVersionPolicy: System.Net.Http.HttpVersionPolicy.RequestVersionOrLower,
            upstreamHeaders: null,
            metadataOptions: null,
            timeout: null);
    }

    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode = 400)
            : base(message, code, httpStatusCode)
        {
        }
    }

    #endregion
}
