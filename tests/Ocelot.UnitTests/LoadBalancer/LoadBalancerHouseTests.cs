using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer;

/// <summary>
/// Tests for <see cref="LoadBalancerHouse"/>.
/// </summary>
public class LoadBalancerHouseTests
{
    private readonly Mock<ILoadBalancerFactory> _mockFactory;
    private readonly Mock<ILoadBalancer> _mockLoadBalancer;

    public LoadBalancerHouseTests()
    {
        _mockFactory = new Mock<ILoadBalancerFactory>();
        _mockLoadBalancer = new Mock<ILoadBalancer>();
    }

    [Fact]
    public void Get_WhenNotCached_ShouldCallFactory()
    {
        // Arrange
        _mockLoadBalancer.Setup(x => x.Type).Returns(nameof(RoundRobin));
        _mockFactory
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route = CreateDownstreamRoute("key1", nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = house.Get(route, config);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeSameAs(_mockLoadBalancer.Object);
        _mockFactory.Verify(x => x.Get(route, config), Times.Once);
    }

    [Fact]
    public void Get_WhenCached_ShouldReturnCachedLoadBalancer()
    {
        // Arrange
        _mockLoadBalancer.Setup(x => x.Type).Returns(nameof(RoundRobin));
        _mockFactory
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route = CreateDownstreamRoute("key1", nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result1 = house.Get(route, config);
        var result2 = house.Get(route, config);

        // Assert
        result1.Data.Should().BeSameAs(result2.Data);
        _mockFactory.Verify(x => x.Get(route, config), Times.Once);
    }

    [Fact]
    public void Get_WithDifferentKeys_ShouldCallFactoryForEach()
    {
        // Arrange
        var mockLoadBalancer1 = new Mock<ILoadBalancer>();
        mockLoadBalancer1.Setup(x => x.Type).Returns(nameof(RoundRobin));
        var mockLoadBalancer2 = new Mock<ILoadBalancer>();
        mockLoadBalancer2.Setup(x => x.Type).Returns(nameof(RoundRobin));

        _mockFactory
            .SetupSequence(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(mockLoadBalancer1.Object))
            .Returns(new OkResponse<ILoadBalancer>(mockLoadBalancer2.Object));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route1 = CreateDownstreamRoute("key1", nameof(RoundRobin));
        var route2 = CreateDownstreamRoute("key2", nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result1 = house.Get(route1, config);
        var result2 = house.Get(route2, config);

        // Assert
        result1.Data.Should().BeSameAs(mockLoadBalancer1.Object);
        result2.Data.Should().BeSameAs(mockLoadBalancer2.Object);
        _mockFactory.Verify(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()), Times.Exactly(2));
    }

    [Fact]
    public void Get_WhenFactoryReturnsError_ShouldReturnError()
    {
        // Arrange
        var error = new CouldNotFindLoadBalancerCreatorError("Test error");
        _mockFactory
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new ErrorResponse<ILoadBalancer>(error));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route = CreateDownstreamRoute("key1", nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = house.Get(route, config);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WhenTypeChanges_ShouldRecreateLoadBalancer()
    {
        // Arrange
        var roundRobinBalancer = new Mock<ILoadBalancer>();
        roundRobinBalancer.Setup(x => x.Type).Returns(nameof(RoundRobin));
        
        var leastConnectionBalancer = new Mock<ILoadBalancer>();
        leastConnectionBalancer.Setup(x => x.Type).Returns(nameof(LeastConnection));

        _mockFactory
            .SetupSequence(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(roundRobinBalancer.Object))
            .Returns(new OkResponse<ILoadBalancer>(leastConnectionBalancer.Object));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route1 = CreateDownstreamRoute("key1", nameof(RoundRobin));
        var route2 = CreateDownstreamRoute("key1", nameof(LeastConnection));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result1 = house.Get(route1, config);
        var result2 = house.Get(route2, config);

        // Assert
        result1.Data.Type.Should().Be(nameof(RoundRobin));
        result2.Data.Type.Should().Be(nameof(LeastConnection));
        _mockFactory.Verify(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()), Times.Exactly(2));
    }

    [Fact]
    public void Get_ConcurrentAccess_ShouldBeThreadSafe()
    {
        // Arrange
        _mockLoadBalancer.Setup(x => x.Type).Returns(nameof(RoundRobin));
        _mockFactory
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route = CreateDownstreamRoute("concurrentKey", nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var tasks = Enumerable.Range(0, 50)
            .Select(_ => Task.Run(() => house.Get(route, config)))
            .ToList();
        
        Task.WaitAll(tasks.ToArray());

        // Assert
        tasks.Should().AllSatisfy(t => t.Result.IsError.Should().BeFalse());
    }

    [Fact]
    public void Get_WhenExceptionOccurs_ShouldReturnError()
    {
        // Arrange
        _mockFactory
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Throws(new Exception("Test exception"));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route = CreateDownstreamRoute("exceptionKey", nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = house.Get(route, config);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<UnableToFindLoadBalancerError>();
    }

    [Fact]
    public void Get_WithSameKeyAndType_ShouldReturnCachedWithoutCallingFactory()
    {
        // Arrange
        _mockLoadBalancer.Setup(x => x.Type).Returns(nameof(RoundRobin));
        _mockFactory
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route = CreateDownstreamRoute("cacheKey", nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        house.Get(route, config);
        house.Get(route, config);
        house.Get(route, config);

        // Assert
        _mockFactory.Verify(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()), Times.Once);
    }

    [Fact]
    public void Get_WithCaseInsensitiveTypeMatch_ShouldReturnCached()
    {
        // Arrange
        _mockLoadBalancer.Setup(x => x.Type).Returns("RoundRobin");
        _mockFactory
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var house = new LoadBalancerHouse(_mockFactory.Object);
        var route1 = CreateDownstreamRoute("caseKey", "RoundRobin");
        var route2 = CreateDownstreamRoute("caseKey", "ROUNDROBIN");
        var config = CreateServiceProviderConfiguration();

        // Act
        var result1 = house.Get(route1, config);
        var result2 = house.Get(route2, config);

        // Assert
        result1.Data.Should().BeSameAs(result2.Data);
        _mockFactory.Verify(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()), Times.Once);
    }

    private DownstreamRoute CreateDownstreamRoute(string loadBalancerKey, string loadBalancerType)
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
            loadBalancerOptions: new LoadBalancerOptions(loadBalancerType, null, null),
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

    private ServiceProviderConfiguration CreateServiceProviderConfiguration()
    {
        return new ServiceProviderConfiguration(
            type: "Service",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: "",
            configurationKey: "",
            pollingInterval: 0);
    }
}
