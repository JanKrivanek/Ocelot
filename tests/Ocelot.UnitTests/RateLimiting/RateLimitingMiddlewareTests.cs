using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.RateLimiting;
using Ocelot.Request.Middleware;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.RateLimiting;

/// <summary>
/// Tests for <see cref="RateLimitingMiddleware"/>.
/// </summary>
public class RateLimitingMiddlewareTests
{
    private readonly Mock<IRateLimiting> _mockLimiter;
    private readonly Mock<IHttpContextAccessor> _mockContextAccessor;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly DefaultHttpContext _httpContext;

    public RateLimitingMiddlewareTests()
    {
        _mockLimiter = new Mock<IRateLimiting>();
        _mockContextAccessor = new Mock<IHttpContextAccessor>();
        _mockLoggerFactory = MockLoggerFactory.Create();
        _httpContext = new DefaultHttpContext();
        _mockContextAccessor.Setup(x => x.HttpContext).Returns(_httpContext);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateLoggerFromFactory()
    {
        // Arrange
        RequestDelegate next = ctx => Task.CompletedTask;

        // Act
        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Assert
        middleware.Should().NotBeNull();
        _mockLoggerFactory.Verify(x => x.CreateLogger<RateLimitingMiddleware>(), Times.Once);
    }

    #endregion

    #region Invoke - Rate Limiting Disabled Tests

    [Fact]
    public async Task Invoke_WhenRateLimitingDisabled_ShouldCallNext()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: false);
        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeTrue();
        _mockLimiter.Verify(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()), Times.Never);
    }

    #endregion

    #region Invoke - Whitelist Tests

    [Fact]
    public async Task Invoke_WhenClientIsWhitelisted_ShouldBypassRateLimiting()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, clientWhitelist: new List<string> { "whitelisted-client" });
        _httpContext.Request.Headers["Oc-Client"] = "whitelisted-client";

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeTrue();
        _mockLimiter.Verify(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenClientNotWhitelisted_ShouldProcessRateLimiting()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, clientWhitelist: new List<string> { "other-client" });
        _httpContext.Request.Headers["Oc-Client"] = "my-client";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.GetHeaders(It.IsAny<HttpContext>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>(), It.IsAny<RateLimitCounter>()))
            .Returns(new RateLimitHeaders(_httpContext, 10, 9, DateTime.UtcNow.AddSeconds(1)));

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeTrue();
        _mockLimiter.Verify(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()), Times.Once);
    }

    #endregion

    #region Invoke - Unknown Client Tests

    [Fact]
    public async Task Invoke_WhenClientIdHeaderNotPresent_ShouldReturnServiceUnavailable()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true);
        // Note: No client ID header set - the client is unknown

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors.First().Should().BeOfType<QuotaExceededError>();
        errors.First().HttpStatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    [Fact]
    public async Task Invoke_WhenClientIdHeaderIsWhitespace_ShouldReturnServiceUnavailable()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true);
        _httpContext.Request.Headers["Oc-Client"] = "   "; // Whitespace-only

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors.First().HttpStatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    #endregion

    #region Invoke - Rate Limit Exceeded Tests

    [Fact]
    public async Task Invoke_WhenQuotaExceeded_ShouldSetErrorAndNotCallNext()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, limit: 5);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 10 }; // Exceeds limit of 5
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.RetryAfter(It.IsAny<RateLimitCounter>(), It.IsAny<RateLimitRule>(), It.IsAny<DateTime>()))
            .Returns(10.0);

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors.First().Should().BeOfType<QuotaExceededError>();
    }

    [Fact]
    public async Task Invoke_WhenQuotaExceeded_ShouldSetDownstreamResponse()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, limit: 5);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 10 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.RetryAfter(It.IsAny<RateLimitCounter>(), It.IsAny<RateLimitRule>(), It.IsAny<DateTime>()))
            .Returns(5.5);

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var downstreamResponse = _httpContext.Items.DownstreamResponse();
        downstreamResponse.Should().NotBeNull();
    }

    [Fact]
    public async Task Invoke_WhenQuotaExceeded_WithHeadersEnabled_ShouldSetRetryAfterHeader()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, limit: 5, enableHeaders: true);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 10 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.RetryAfter(It.IsAny<RateLimitCounter>(), It.IsAny<RateLimitRule>(), It.IsAny<DateTime>()))
            .Returns(10.5);

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Response.Headers.RetryAfter.ToString().Should().Be("10.5");
    }

    #endregion

    #region Invoke - Successful Request Tests

    [Fact]
    public async Task Invoke_WhenWithinLimit_ShouldCallNext()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, limit: 10);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.GetHeaders(It.IsAny<HttpContext>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>(), It.IsAny<RateLimitCounter>()))
            .Returns(new RateLimitHeaders(_httpContext, 10, 5, DateTime.UtcNow.AddSeconds(1)));

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenWithinLimit_WithHeadersEnabled_ShouldSetupHeadersCallback()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, limit: 10, enableHeaders: true);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.GetHeaders(It.IsAny<HttpContext>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>(), It.IsAny<RateLimitCounter>()))
            .Returns(new RateLimitHeaders(_httpContext, 10, 5, DateTime.UtcNow.AddSeconds(1)));

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLimiter.Verify(x => x.GetHeaders(It.IsAny<HttpContext>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>(), It.IsAny<RateLimitCounter>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHeadersDisabled_ShouldNotSetupHeadersCallback()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, limit: 10, enableHeaders: false);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLimiter.Verify(x => x.GetHeaders(It.IsAny<HttpContext>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>(), It.IsAny<RateLimitCounter>()), Times.Never);
    }

    #endregion

    #region IsWhitelisted Tests

    [Fact]
    public void IsWhitelisted_WhenClientInWhitelist_ShouldReturnTrue()
    {
        // Arrange
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = new RateLimitOptions(true, "Oc-Client", new List<string> { "client1", "client2" }, true, "", "", new RateLimitRule("1s", "0ms", 10), 429);

        // Act
        var result = RateLimitingMiddleware.IsWhitelisted(identity, options);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsWhitelisted_WhenClientNotInWhitelist_ShouldReturnFalse()
    {
        // Arrange
        var identity = new ClientRequestIdentity("client3", "route1");
        var options = new RateLimitOptions(true, "Oc-Client", new List<string> { "client1", "client2" }, true, "", "", new RateLimitRule("1s", "0ms", 10), 429);

        // Act
        var result = RateLimitingMiddleware.IsWhitelisted(identity, options);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsWhitelisted_WhenEmptyWhitelist_ShouldReturnFalse()
    {
        // Arrange
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = new RateLimitOptions(true, "Oc-Client", new List<string>(), true, "", "", new RateLimitRule("1s", "0ms", 10), 429);

        // Act
        var result = RateLimitingMiddleware.IsWhitelisted(identity, options);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region DateTime.UtcNow Item Tests

    [Fact]
    public async Task Invoke_ShouldAddUtcNowToContextItems()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: false);
        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Should().ContainKey("UtcNow");
        _httpContext.Items["UtcNow"].Should().BeOfType<DateTime>();
    }

    #endregion

    #region Custom Client Header Tests

    [Fact]
    public async Task Invoke_WithCustomClientHeader_ShouldUseCorrectHeader()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, clientIdHeader: "X-Custom-Client");
        _httpContext.Request.Headers["X-Custom-Client"] = "custom-client-id";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };
        ClientRequestIdentity capturedIdentity = default;
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Callback<ClientRequestIdentity, RateLimitOptions, DateTime>((identity, _, _) => capturedIdentity = identity)
            .Returns(counter);
        _mockLimiter.Setup(x => x.GetHeaders(It.IsAny<HttpContext>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>(), It.IsAny<RateLimitCounter>()))
            .Returns(new RateLimitHeaders(_httpContext, 10, 9, DateTime.UtcNow.AddSeconds(1)));

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedIdentity.ClientId.Should().Be("custom-client-id");
    }

    #endregion

    #region Custom Status Code Tests

    [Fact]
    public async Task Invoke_WhenQuotaExceeded_ShouldUseConfiguredStatusCode()
    {
        // Arrange
        SetupHttpContext(enableRateLimiting: true, limit: 5, statusCode: 503);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 10 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.RetryAfter(It.IsAny<RateLimitCounter>(), It.IsAny<RateLimitRule>(), It.IsAny<DateTime>()))
            .Returns(10.0);

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var error = _httpContext.Items.Errors().First() as QuotaExceededError;
        error.HttpStatusCode.Should().Be(503);
    }

    #endregion

    #region Custom Quota Message Tests

    [Fact]
    public async Task Invoke_WhenQuotaExceeded_ShouldFormatQuotaMessage()
    {
        // Arrange
        var customMessage = "Custom rate limit: {0} requests per {1}";
        SetupHttpContext(enableRateLimiting: true, limit: 5, quotaMessage: customMessage);
        _httpContext.Request.Headers["Oc-Client"] = "client1";

        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 10 };
        _mockLimiter.Setup(x => x.ProcessRequest(It.IsAny<ClientRequestIdentity>(), It.IsAny<RateLimitOptions>(), It.IsAny<DateTime>()))
            .Returns(counter);
        _mockLimiter.Setup(x => x.RetryAfter(It.IsAny<RateLimitCounter>(), It.IsAny<RateLimitRule>(), It.IsAny<DateTime>()))
            .Returns(10.0);

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new RateLimitingMiddleware(next, _mockLoggerFactory.Object, _mockLimiter.Object, _mockContextAccessor.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var error = _httpContext.Items.Errors().First() as QuotaExceededError;
        error.Message.Should().Be("Custom rate limit: 5 requests per 1s");
    }

    #endregion

    #region Helper Methods

    private void SetupHttpContext(
        bool enableRateLimiting = true,
        IList<string> clientWhitelist = null,
        long limit = 10,
        string period = "1s",
        string wait = "0ms",
        string clientIdHeader = "Oc-Client",
        int statusCode = 429,
        string quotaMessage = "",
        bool enableHeaders = true,
        RateLimitOptions rateLimitOptions = null)
    {
        if (rateLimitOptions == null)
        {
            rateLimitOptions = new RateLimitOptions(
                enableRateLimiting,
                clientIdHeader,
                clientWhitelist ?? new List<string>(),
                enableHeaders,
                quotaMessage,
                RateLimitOptions.DefaultCounterPrefix,
                new RateLimitRule(period, wait, limit),
                statusCode);
        }

        var downstreamRoute = CreateDownstreamRoute(rateLimitOptions);
        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private DownstreamRoute CreateDownstreamRoute(RateLimitOptions rateLimitOptions)
    {
        return new DownstreamRoute(
            key: "test-key",
            upstreamPathTemplate: null,
            upstreamHeadersFindAndReplace: null,
            downstreamHeadersFindAndReplace: null,
            downstreamAddresses: null,
            serviceName: "testService",
            serviceNamespace: null,
            httpHandlerOptions: null,
            qosOptions: null,
            downstreamScheme: "http",
            requestIdKey: null,
            cacheOptions: null,
            loadBalancerOptions: null,
            rateLimitOptions: rateLimitOptions,
            routeClaimsRequirement: null,
            claimsToQueries: null,
            claimsToHeaders: null,
            claimsToClaims: null,
            claimsToPath: null,
            authenticationOptions: null,
            downstreamPathTemplate: new DownstreamPathTemplate("/test-path"),
            loadBalancerKey: "testLoadBalancerKey",
            delegatingHandlers: null,
            addHeadersToDownstream: null,
            addHeadersToUpstream: null,
            dangerousAcceptAnyServerCertificateValidator: false,
            securityOptions: null,
            downstreamHttpMethod: null,
            downstreamHttpVersion: null,
            downstreamHttpVersionPolicy: HttpVersionPolicy.RequestVersionOrLower,
            upstreamHeaders: null,
            metadataOptions: null,
            timeout: null);
    }

    #endregion
}
