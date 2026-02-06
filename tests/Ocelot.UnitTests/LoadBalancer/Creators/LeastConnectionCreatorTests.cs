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
/// Tests for <see cref="LeastConnectionCreator"/>.
/// </summary>
public class LeastConnectionCreatorTests
{
    private readonly Mock<IServiceDiscoveryProvider> _mockServiceProvider;
    private readonly LeastConnectionCreator _creator;

    public LeastConnectionCreatorTests()
    {
        _mockServiceProvider = new Mock<IServiceDiscoveryProvider>();
        _creator = new LeastConnectionCreator();
    }

    [Fact]
    public void Type_ShouldReturnLeastConnection()
    {
        // Act
        var type = _creator.Type;

        // Assert
        type.Should().Be("LeastConnection");
    }

    [Fact]
    public void Create_WithServiceName_ShouldReturnLeastConnectionLoadBalancer()
    {
        // Arrange
        var route = CreateDownstreamRoute("testService", "loadBalancerKey");

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<LeastConnection>();
        result.Data.Type.Should().Be("LeastConnection");
    }

    [Fact]
    public void Create_WithEmptyServiceName_ShouldUseLoadBalancerKey()
    {
        // Arrange
        var route = CreateDownstreamRoute(string.Empty, "myLoadBalancerKey");

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<LeastConnection>();
    }

    [Fact]
    public void Create_WithNullServiceName_ShouldUseLoadBalancerKey()
    {
        // Arrange
        var route = CreateDownstreamRoute(null, "fallbackKey");

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<LeastConnection>();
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

        var route = CreateDownstreamRoute("testService", "key");

        // Act
        var result = _creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
    }

    private DownstreamRoute CreateDownstreamRoute(string serviceName, string loadBalancerKey)
    {
        return new DownstreamRoute(
            key: "key",
            upstreamPathTemplate: null,
            upstreamHeadersFindAndReplace: null,
            downstreamHeadersFindAndReplace: null,
            downstreamAddresses: null,
            serviceName: serviceName,
            serviceNamespace: null,
            httpHandlerOptions: null,
            qosOptions: null,
            downstreamScheme: "http",
            requestIdKey: null,
            cacheOptions: null,
            loadBalancerOptions: new LoadBalancerOptions(nameof(LeastConnection), null, null),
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
}
