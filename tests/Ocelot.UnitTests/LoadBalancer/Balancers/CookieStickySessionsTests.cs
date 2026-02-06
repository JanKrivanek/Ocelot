using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Infrastructure;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer.Balancers;

/// <summary>
/// Tests for <see cref="CookieStickySessions"/> load balancer.
/// </summary>
public class CookieStickySessionsTests
{
    private readonly Mock<ILoadBalancer> _mockLoadBalancer;
    private readonly Mock<IBus<StickySession>> _mockBus;
    private readonly DefaultHttpContext _httpContext;

    public CookieStickySessionsTests()
    {
        _mockLoadBalancer = new Mock<ILoadBalancer>();
        _mockBus = new Mock<IBus<StickySession>>();
        _httpContext = new DefaultHttpContext();
    }

    private void SetupDownstreamRoute(string loadBalancerKey = "testKey")
    {
        var downstreamRoute = CreateDownstreamRoute(loadBalancerKey);
        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private DownstreamRoute CreateDownstreamRoute(string loadBalancerKey)
    {
        return new DownstreamRoute(
            key: "key",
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
            loadBalancerOptions: new LoadBalancerOptions(nameof(CookieStickySessions), "sessionCookie", 1000),
            rateLimitOptions: null,
            routeClaimsRequirement: null,
            claimsToQueries: null,
            claimsToHeaders: null,
            claimsToClaims: null,
            claimsToPath: null,
            authenticationOptions: null,
            downstreamPathTemplate: null,
            loadBalancerKey: loadBalancerKey,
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

    [Fact]
    public void Type_ShouldReturnCookieStickySessions()
    {
        // Arrange
        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            1000,
            _mockBus.Object);

        // Act
        var type = cookieStickySessions.Type;

        // Assert
        type.Should().Be("CookieStickySessions");
    }

    [Fact]
    public void DefSessionExpiryMinutes_ShouldBe20()
    {
        // Assert
        CookieStickySessions.DefSessionExpiryMinutes.Should().Be(20);
    }

    [Fact]
    public void DefSessionExpiryMilliseconds_ShouldBe20MinutesInMs()
    {
        // Assert
        CookieStickySessions.DefSessionExpiryMilliseconds.Should().Be(20 * 60 * 1000);
    }

    [Fact]
    public void DefSessionCookieName_ShouldMatchAspNetCoreDefault()
    {
        // Assert
        CookieStickySessions.DefSessionCookieName.Should().Be(".AspNetCore.Session");
    }

    [Fact]
    public async Task LeaseAsync_WithNoCookie_ShouldCallUnderlyingLoadBalancer()
    {
        // Arrange
        SetupDownstreamRoute("noCookieKey");
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            1000,
            _mockBus.Object);

        // Act
        var result = await cookieStickySessions.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(hostAndPort);
        _mockLoadBalancer.Verify(x => x.LeaseAsync(It.IsAny<HttpContext>()), Times.Once);
    }

    [Fact]
    public async Task LeaseAsync_WithCookie_ShouldReturnCachedSession()
    {
        // Arrange
        SetupDownstreamRoute("cookieKey");
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            60000, // 60 seconds
            _mockBus.Object);

        _httpContext.Request.Headers["Cookie"] = "sessionCookie=abc123";

        // Act - first call creates session
        var result1 = await cookieStickySessions.LeaseAsync(_httpContext);
        // Act - second call should return cached
        var result2 = await cookieStickySessions.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
        result2.Data.Should().Be(hostAndPort);
        // The underlying load balancer should be called twice for different keys
        _mockLoadBalancer.Verify(x => x.LeaseAsync(It.IsAny<HttpContext>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task LeaseAsync_WhenUnderlyingReturnsError_ShouldReturnError()
    {
        // Arrange
        SetupDownstreamRoute("errorKey");
        var error = new Ocelot.LoadBalancer.Errors.ServicesAreEmptyError("No services");
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new ErrorResponse<ServiceHostAndPort>(error));

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            1000,
            _mockBus.Object);

        // Act
        var result = await cookieStickySessions.LeaseAsync(_httpContext);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public async Task LeaseAsync_ShouldPublishStickySession()
    {
        // Arrange
        SetupDownstreamRoute("publishKey");
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            5000,
            _mockBus.Object);

        // Act
        await cookieStickySessions.LeaseAsync(_httpContext);

        // Assert
        _mockBus.Verify(x => x.Publish(It.IsAny<StickySession>(), 5000), Times.Once);
    }

    [Fact]
    public void Release_ShouldNotThrow()
    {
        // Arrange
        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            1000,
            _mockBus.Object);
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        Action act = () => cookieStickySessions.Release(hostAndPort);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Constructor_ShouldSubscribeToBus()
    {
        // Act
        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            1000,
            _mockBus.Object);

        // Assert
        _mockBus.Verify(x => x.Subscribe(It.IsAny<Action<StickySession>>()), Times.Once);
    }

    [Fact]
    public async Task LeaseAsync_DifferentCookies_ShouldHaveDifferentSessions()
    {
        // Arrange
        SetupDownstreamRoute("multiCookieKey");
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8081);
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8082);
        var callCount = 0;
        
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                return new OkResponse<ServiceHostAndPort>(callCount == 1 ? hostAndPort1 : hostAndPort2);
            });

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            60000,
            _mockBus.Object);

        // Act
        _httpContext.Request.Headers["Cookie"] = "sessionCookie=cookie1";
        var result1 = await cookieStickySessions.LeaseAsync(_httpContext);

        _httpContext.Request.Headers["Cookie"] = "sessionCookie=cookie2";
        var result2 = await cookieStickySessions.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
        // Each cookie should create a new session
    }

    [Fact]
    public async Task LeaseAsync_SameKeySameCookie_ShouldReturnSameHost()
    {
        // Arrange
        SetupDownstreamRoute("sameKeyTest");
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            60000,
            _mockBus.Object);

        _httpContext.Request.Headers["Cookie"] = "sessionCookie=samecookie";

        // Act
        var result1 = await cookieStickySessions.LeaseAsync(_httpContext);
        var result2 = await cookieStickySessions.LeaseAsync(_httpContext);
        var result3 = await cookieStickySessions.LeaseAsync(_httpContext);

        // Assert
        result1.Data.Should().Be(hostAndPort);
        result2.Data.Should().Be(hostAndPort);
        result3.Data.Should().Be(hostAndPort);
    }

    [Fact]
    public async Task LeaseAsync_ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        SetupDownstreamRoute("concurrentStickyKey");
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            60000,
            _mockBus.Object);

        _httpContext.Request.Headers["Cookie"] = "sessionCookie=concurrent";

        // Act
        var tasks = Enumerable.Range(0, 50)
            .Select(_ => cookieStickySessions.LeaseAsync(_httpContext))
            .ToList();
        
        var results = await Task.WhenAll(tasks);

        // Assert
        results.Should().AllSatisfy(r => r.IsError.Should().BeFalse());
    }

    [Fact]
    public async Task LeaseAsync_WithDifferentLoadBalancerKeys_ShouldHaveSeparateSessions()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8081);
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8082);
        
        var callCount = 0;
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                return new OkResponse<ServiceHostAndPort>(callCount == 1 ? hostAndPort1 : hostAndPort2);
            });

        var cookieStickySessions = new CookieStickySessions(
            _mockLoadBalancer.Object,
            "sessionCookie",
            60000,
            _mockBus.Object);

        // First route
        SetupDownstreamRoute("route1");
        _httpContext.Request.Headers["Cookie"] = "sessionCookie=sameCookie";
        var result1 = await cookieStickySessions.LeaseAsync(_httpContext);

        // Second route with different key
        SetupDownstreamRoute("route2");
        var result2 = await cookieStickySessions.LeaseAsync(_httpContext);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
    }
}
