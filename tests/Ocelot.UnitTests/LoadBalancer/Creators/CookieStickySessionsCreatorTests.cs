using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Creators;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer.Creators;

/// <summary>
/// Tests for <see cref="CookieStickySessionsCreator"/>.
/// </summary>
public class CookieStickySessionsCreatorTests
{
    private readonly Mock<IServiceDiscoveryProvider> _mockServiceProvider;
    private readonly CookieStickySessionsCreator _creator;

    public CookieStickySessionsCreatorTests()
    {
        _mockServiceProvider = new Mock<IServiceDiscoveryProvider>();
        _creator = new CookieStickySessionsCreator();
    }

    [Fact]
    public void Type_ShouldReturnCookieStickySessions()
    {
        // Act
        var type = _creator.Type;

        // Assert
        type.Should().Be("CookieStickySessions");
    }

    [Fact]
    public void Create_ShouldReturnCookieStickySessionsLoadBalancer()
    {
        // Arrange
        var route = CreateDownstreamRoute("sessionCookie", 1000);

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<CookieStickySessions>();
        result.Data.Type.Should().Be("CookieStickySessions");
    }

    [Fact]
    public void Create_WithDefaultCookieName_ShouldWork()
    {
        // Arrange
        var route = CreateDownstreamRoute(CookieStickySessions.DefSessionCookieName, 
            CookieStickySessions.DefSessionExpiryMilliseconds);

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
    }

    [Fact]
    public void Create_WithCustomExpiryTime_ShouldWork()
    {
        // Arrange
        var route = CreateDownstreamRoute("customCookie", 5000);

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<CookieStickySessions>();
    }

    [Fact]
    public void Create_ShouldConnectToServiceProvider()
    {
        // Arrange
        var services = new List<Service>
        {
            new("testService", new ServiceHostAndPort("localhost", 8080), "id1", "1.0", new List<string>())
        };
        _mockServiceProvider
            .Setup(x => x.GetAsync())
            .ReturnsAsync(services);

        var route = CreateDownstreamRoute("sessionCookie", 1000);

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
    }

    [Fact]
    public void Create_MultipleTimes_ShouldReturnNewInstances()
    {
        // Arrange
        var route = CreateDownstreamRoute("sessionCookie", 1000);

        // Act
        var result1 = _creator.Create(route, _mockServiceProvider.Object);
        var result2 = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
        result1.Data.Should().NotBeSameAs(result2.Data);
    }

    [Fact]
    public void Create_WithEmptyCookieName_ShouldUseDefault()
    {
        // Arrange
        var route = CreateDownstreamRoute(string.Empty, 1000);

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
    }

    private DownstreamRoute CreateDownstreamRoute(string cookieKey, int expiryInMs)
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
            loadBalancerOptions: new LoadBalancerOptions(nameof(CookieStickySessions), cookieKey, expiryInMs),
            rateLimitOptions: null,
            routeClaimsRequirement: null,
            claimsToQueries: null,
            claimsToHeaders: null,
            claimsToClaims: null,
            claimsToPath: null,
            authenticationOptions: null,
            downstreamPathTemplate: null,
            loadBalancerKey: "loadBalancerKey",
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
}
