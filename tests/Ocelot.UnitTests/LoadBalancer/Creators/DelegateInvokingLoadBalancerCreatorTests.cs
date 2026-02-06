using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Creators;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer.Creators;

/// <summary>
/// Tests for <see cref="DelegateInvokingLoadBalancerCreator{T}"/>.
/// </summary>
public class DelegateInvokingLoadBalancerCreatorTests
{
    private readonly Mock<IServiceDiscoveryProvider> _mockServiceProvider;

    public DelegateInvokingLoadBalancerCreatorTests()
    {
        _mockServiceProvider = new Mock<IServiceDiscoveryProvider>();
    }

    [Fact]
    public void Type_ShouldReturnGenericTypeName()
    {
        // Arrange
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) => new RoundRobin(provider.GetAsync, "test");
        var creator = new DelegateInvokingLoadBalancerCreator<RoundRobin>(creatorFunc);

        // Act
        var type = creator.Type;

        // Assert
        type.Should().Be("RoundRobin");
    }

    [Fact]
    public void Type_WithCustomLoadBalancer_ShouldReturnCustomTypeName()
    {
        // Arrange
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) => new CustomTestLoadBalancer();
        var creator = new DelegateInvokingLoadBalancerCreator<CustomTestLoadBalancer>(creatorFunc);

        // Act
        var type = creator.Type;

        // Assert
        type.Should().Be("CustomTestLoadBalancer");
    }

    [Fact]
    public void Create_WithValidDelegate_ShouldReturnLoadBalancer()
    {
        // Arrange
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) => new RoundRobin(provider.GetAsync, route.LoadBalancerKey);
        var creator = new DelegateInvokingLoadBalancerCreator<RoundRobin>(creatorFunc);
        var route = CreateDownstreamRoute();

        // Act
        var result = creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<RoundRobin>();
    }

    [Fact]
    public void Create_WhenDelegateThrowsException_ShouldReturnError()
    {
        // Arrange
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) => throw new InvalidOperationException("Test exception");
        var creator = new DelegateInvokingLoadBalancerCreator<RoundRobin>(creatorFunc);
        var route = CreateDownstreamRoute();

        // Act
        var result = creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Should().BeOfType<InvokingLoadBalancerCreatorError>();
    }

    [Fact]
    public void Create_WhenDelegateThrowsNullReferenceException_ShouldReturnError()
    {
        // Arrange
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) => throw new NullReferenceException("Null reference");
        var creator = new DelegateInvokingLoadBalancerCreator<RoundRobin>(creatorFunc);
        var route = CreateDownstreamRoute();

        // Act
        var result = creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<InvokingLoadBalancerCreatorError>();
    }

    [Fact]
    public void Create_MultipleTimes_ShouldInvokeDelegateEachTime()
    {
        // Arrange
        var invokeCount = 0;
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) =>
            {
                invokeCount++;
                return new RoundRobin(provider.GetAsync, route.LoadBalancerKey);
            };
        var creator = new DelegateInvokingLoadBalancerCreator<RoundRobin>(creatorFunc);
        var route = CreateDownstreamRoute();

        // Act
        creator.Create(route, _mockServiceProvider.Object);
        creator.Create(route, _mockServiceProvider.Object);
        creator.Create(route, _mockServiceProvider.Object);

        // Assert
        invokeCount.Should().Be(3);
    }

    [Fact]
    public void Create_WithLeastConnectionType_ShouldWork()
    {
        // Arrange
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) => new LeastConnection(provider.GetAsync, route.LoadBalancerKey);
        var creator = new DelegateInvokingLoadBalancerCreator<LeastConnection>(creatorFunc);
        var route = CreateDownstreamRoute();

        // Act
        var result = creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<LeastConnection>();
    }

    [Fact]
    public void Create_WithNoLoadBalancerType_ShouldWork()
    {
        // Arrange
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) => new NoLoadBalancer(provider.GetAsync);
        var creator = new DelegateInvokingLoadBalancerCreator<NoLoadBalancer>(creatorFunc);
        var route = CreateDownstreamRoute();

        // Act
        var result = creator.Create(route, _mockServiceProvider.Object);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<NoLoadBalancer>();
    }

    [Fact]
    public void Create_DelegateAccessesRoute_ShouldReceiveRoute()
    {
        // Arrange
        DownstreamRoute capturedRoute = null;
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) =>
            {
                capturedRoute = route;
                return new RoundRobin(provider.GetAsync, route.LoadBalancerKey);
            };
        var creator = new DelegateInvokingLoadBalancerCreator<RoundRobin>(creatorFunc);
        var route = CreateDownstreamRoute("myUniqueKey");

        // Act
        creator.Create(route, _mockServiceProvider.Object);

        // Assert
        capturedRoute.Should().NotBeNull();
        capturedRoute.LoadBalancerKey.Should().Be("myUniqueKey");
    }

    [Fact]
    public void Create_DelegateAccessesServiceProvider_ShouldReceiveProvider()
    {
        // Arrange
        IServiceDiscoveryProvider capturedProvider = null;
        Func<DownstreamRoute, IServiceDiscoveryProvider, ILoadBalancer> creatorFunc = 
            (route, provider) =>
            {
                capturedProvider = provider;
                return new RoundRobin(provider.GetAsync, route.LoadBalancerKey);
            };
        var creator = new DelegateInvokingLoadBalancerCreator<RoundRobin>(creatorFunc);
        var route = CreateDownstreamRoute();

        // Act
        creator.Create(route, _mockServiceProvider.Object);

        // Assert
        capturedProvider.Should().NotBeNull();
        capturedProvider.Should().BeSameAs(_mockServiceProvider.Object);
    }

    private DownstreamRoute CreateDownstreamRoute(string loadBalancerKey = "loadBalancerKey")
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
            loadBalancerOptions: new LoadBalancerOptions(nameof(RoundRobin), null, null),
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

    // Custom test load balancer for testing generic type name
    private class CustomTestLoadBalancer : ILoadBalancer
    {
        public string Type => nameof(CustomTestLoadBalancer);

        public Task<Response<ServiceHostAndPort>> LeaseAsync(HttpContext httpContext)
        {
            return Task.FromResult<Response<ServiceHostAndPort>>(
                new OkResponse<ServiceHostAndPort>(new ServiceHostAndPort("localhost", 8080)));
        }

        public void Release(ServiceHostAndPort hostAndPort)
        {
        }
    }
}
