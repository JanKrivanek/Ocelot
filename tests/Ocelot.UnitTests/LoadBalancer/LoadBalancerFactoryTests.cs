using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Creators;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery;
using Ocelot.ServiceDiscovery.Providers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer;

/// <summary>
/// Tests for <see cref="LoadBalancerFactory"/>.
/// </summary>
public class LoadBalancerFactoryTests
{
    private readonly Mock<IServiceDiscoveryProviderFactory> _mockServiceProviderFactory;
    private readonly Mock<IServiceDiscoveryProvider> _mockServiceProvider;
    private readonly Mock<ILoadBalancerCreator> _mockLoadBalancerCreator;
    private readonly Mock<ILoadBalancer> _mockLoadBalancer;

    public LoadBalancerFactoryTests()
    {
        _mockServiceProviderFactory = new Mock<IServiceDiscoveryProviderFactory>();
        _mockServiceProvider = new Mock<IServiceDiscoveryProvider>();
        _mockLoadBalancerCreator = new Mock<ILoadBalancerCreator>();
        _mockLoadBalancer = new Mock<ILoadBalancer>();

        _mockServiceProviderFactory
            .Setup(x => x.Get(It.IsAny<ServiceProviderConfiguration>(), It.IsAny<DownstreamRoute>()))
            .Returns(new OkResponse<IServiceDiscoveryProvider>(_mockServiceProvider.Object));
    }

    [Fact]
    public void Get_WhenServiceProviderFactoryReturnsError_ShouldReturnError()
    {
        // Arrange
        var error = new Ocelot.ServiceDiscovery.UnableToFindServiceDiscoveryProviderError("Test error");
        _mockServiceProviderFactory
            .Setup(x => x.Get(It.IsAny<ServiceProviderConfiguration>(), It.IsAny<DownstreamRoute>()))
            .Returns(new ErrorResponse<IServiceDiscoveryProvider>(error));

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { _mockLoadBalancerCreator.Object });

        var route = CreateDownstreamRoute(nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WhenNoMatchingCreator_ShouldReturnError()
    {
        // Arrange
        _mockLoadBalancerCreator.Setup(x => x.Type).Returns("SomeOtherType");

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { _mockLoadBalancerCreator.Object });

        var route = CreateDownstreamRoute(nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindLoadBalancerCreatorError>();
    }

    [Fact]
    public void Get_WhenCreatorReturnsError_ShouldReturnError()
    {
        // Arrange
        var error = new InvokingLoadBalancerCreatorError(new Exception("Test"));
        _mockLoadBalancerCreator.Setup(x => x.Type).Returns(nameof(RoundRobin));
        _mockLoadBalancerCreator
            .Setup(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()))
            .Returns(new ErrorResponse<ILoadBalancer>(error));

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { _mockLoadBalancerCreator.Object });

        var route = CreateDownstreamRoute(nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WhenCreatorSucceeds_ShouldReturnLoadBalancer()
    {
        // Arrange
        _mockLoadBalancer.Setup(x => x.Type).Returns(nameof(RoundRobin));
        _mockLoadBalancerCreator.Setup(x => x.Type).Returns(nameof(RoundRobin));
        _mockLoadBalancerCreator
            .Setup(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { _mockLoadBalancerCreator.Object });

        var route = CreateDownstreamRoute(nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeSameAs(_mockLoadBalancer.Object);
    }

    [Fact]
    public void Get_WithNullLoadBalancerOptions_ShouldDefaultToNoLoadBalancer()
    {
        // Arrange
        var noLoadBalancerCreator = new Mock<ILoadBalancerCreator>();
        noLoadBalancerCreator.Setup(x => x.Type).Returns(nameof(NoLoadBalancer));
        noLoadBalancerCreator
            .Setup(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { noLoadBalancerCreator.Object });

        var route = CreateDownstreamRouteWithNullOptions();
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Get_WithMultipleCreators_ShouldSelectCorrectOne()
    {
        // Arrange
        var roundRobinCreator = new Mock<ILoadBalancerCreator>();
        roundRobinCreator.Setup(x => x.Type).Returns(nameof(RoundRobin));
        roundRobinCreator
            .Setup(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var leastConnectionCreator = new Mock<ILoadBalancerCreator>();
        leastConnectionCreator.Setup(x => x.Type).Returns(nameof(LeastConnection));

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { roundRobinCreator.Object, leastConnectionCreator.Object });

        var route = CreateDownstreamRoute(nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeFalse();
        roundRobinCreator.Verify(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()), Times.Once);
        leastConnectionCreator.Verify(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()), Times.Never);
    }

    [Fact]
    public void Get_WithLeastConnectionType_ShouldSelectLeastConnectionCreator()
    {
        // Arrange
        var roundRobinCreator = new Mock<ILoadBalancerCreator>();
        roundRobinCreator.Setup(x => x.Type).Returns(nameof(RoundRobin));

        var leastConnectionCreator = new Mock<ILoadBalancerCreator>();
        leastConnectionCreator.Setup(x => x.Type).Returns(nameof(LeastConnection));
        leastConnectionCreator
            .Setup(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { roundRobinCreator.Object, leastConnectionCreator.Object });

        var route = CreateDownstreamRoute(nameof(LeastConnection));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeFalse();
        leastConnectionCreator.Verify(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()), Times.Once);
        roundRobinCreator.Verify(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()), Times.Never);
    }

    [Fact]
    public void Get_WithCookieStickySessionsType_ShouldSelectCorrectCreator()
    {
        // Arrange
        var cookieCreator = new Mock<ILoadBalancerCreator>();
        cookieCreator.Setup(x => x.Type).Returns(nameof(CookieStickySessions));
        cookieCreator
            .Setup(x => x.Create(It.IsAny<DownstreamRoute>(), It.IsAny<IServiceDiscoveryProvider>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator> { cookieCreator.Object });

        var route = CreateDownstreamRoute(nameof(CookieStickySessions));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Get_WithEmptyCreatorsList_ShouldReturnError()
    {
        // Arrange
        var factory = new LoadBalancerFactory(
            _mockServiceProviderFactory.Object,
            new List<ILoadBalancerCreator>());

        var route = CreateDownstreamRoute(nameof(RoundRobin));
        var config = CreateServiceProviderConfiguration();

        // Act
        var result = factory.Get(route, config);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindLoadBalancerCreatorError>();
    }

    private DownstreamRoute CreateDownstreamRoute(string loadBalancerType)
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

    private DownstreamRoute CreateDownstreamRouteWithNullOptions()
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
            loadBalancerOptions: null,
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
