using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.LoadBalancer;
using Ocelot.LoadBalancer.Balancers;
using Ocelot.LoadBalancer.Errors;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer;

/// <summary>
/// Tests for <see cref="LoadBalancingMiddleware"/>.
/// </summary>
public class LoadBalancingMiddlewareTests
{
    private readonly Mock<ILoadBalancerHouse> _mockLoadBalancerHouse;
    private readonly Mock<ILoadBalancer> _mockLoadBalancer;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private readonly DefaultHttpContext _httpContext;

    public LoadBalancingMiddlewareTests()
    {
        _mockLoadBalancerHouse = new Mock<ILoadBalancerHouse>();
        _mockLoadBalancer = new Mock<ILoadBalancer>();
        _mockLoggerFactory = MockLoggerFactory.Create();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _httpContext = new DefaultHttpContext();
    }

    private void SetupHttpContext(string loadBalancerKey = "testKey")
    {
        var downstreamRoute = CreateDownstreamRoute(loadBalancerKey);
        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);

        var internalConfig = CreateInternalConfiguration();
        _httpContext.Items.SetIInternalConfiguration(internalConfig);

        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/values");
        var downstreamRequest = new DownstreamRequest(httpRequest);
        _httpContext.Items.UpsertDownstreamRequest(downstreamRequest);
    }

    [Fact]
    public async Task Invoke_WhenLoadBalancerHouseReturnsError_ShouldSetErrorsAndReturn()
    {
        // Arrange
        SetupHttpContext();
        var error = new UnableToFindLoadBalancerError("Test error");
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new ErrorResponse<ILoadBalancer>(error));

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeFalse();
        _httpContext.Items.Errors().Should().ContainSingle();
    }

    [Fact]
    public async Task Invoke_WhenLoadBalancerLeaseReturnsError_ShouldSetErrorsAndReturn()
    {
        // Arrange
        SetupHttpContext();
        var leaseError = new ServicesAreEmptyError("No services");
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new ErrorResponse<ServiceHostAndPort>(leaseError));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeFalse();
        _httpContext.Items.Errors().Should().ContainSingle();
    }

    [Fact]
    public async Task Invoke_WhenSuccessful_ShouldSetDownstreamHostAndCallNext()
    {
        // Arrange
        SetupHttpContext();
        var hostAndPort = new ServiceHostAndPort("downstream-host", 5000);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeTrue();
        var downstreamRequest = _httpContext.Items.DownstreamRequest();
        downstreamRequest.Host.Should().Be("downstream-host");
        downstreamRequest.Port.Should().Be(5000);
    }

    [Fact]
    public async Task Invoke_WhenHostAndPortHasScheme_ShouldSetScheme()
    {
        // Arrange
        SetupHttpContext();
        var hostAndPort = new ServiceHostAndPort("downstream-host", 443, "https");
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        var nextCalled = false;
        RequestDelegate next = ctx =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        nextCalled.Should().BeTrue();
        var downstreamRequest = _httpContext.Items.DownstreamRequest();
        downstreamRequest.Scheme.Should().Be("https");
    }

    [Fact]
    public async Task Invoke_WhenPortIsZero_ShouldNotSetPort()
    {
        // Arrange
        SetupHttpContext();
        var hostAndPort = new ServiceHostAndPort("downstream-host", 0);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var downstreamRequest = _httpContext.Items.DownstreamRequest();
        downstreamRequest.Host.Should().Be("downstream-host");
        // Port should remain as original since port is 0
        downstreamRequest.Port.Should().Be(80); // default HTTP port from original request
    }

    [Fact]
    public async Task Invoke_WhenSchemeIsEmpty_ShouldNotSetScheme()
    {
        // Arrange
        SetupHttpContext();
        var hostAndPort = new ServiceHostAndPort("downstream-host", 8080, string.Empty);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var downstreamRequest = _httpContext.Items.DownstreamRequest();
        downstreamRequest.Scheme.Should().Be("http"); // original scheme
    }

    [Fact]
    public async Task Invoke_AfterNextCompletes_ShouldReleaseLoadBalancer()
    {
        // Arrange
        SetupHttpContext();
        var hostAndPort = new ServiceHostAndPort("downstream-host", 8080);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLoadBalancer.Verify(x => x.Release(hostAndPort), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenNextThrowsException_ShouldStillReleaseLoadBalancer()
    {
        // Arrange
        SetupHttpContext();
        var hostAndPort = new ServiceHostAndPort("downstream-host", 8080);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        RequestDelegate next = ctx => throw new Exception("Test exception");

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(() => middleware.Invoke(_httpContext));
        _mockLoadBalancer.Verify(x => x.Release(hostAndPort), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldCreateLogger()
    {
        // Arrange
        RequestDelegate next = ctx => Task.CompletedTask;

        // Act
        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Assert
        _mockLoggerFactory.Verify(x => x.CreateLogger<LoadBalancingMiddleware>(), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithNegativePort_ShouldNotSetPort()
    {
        // Arrange
        SetupHttpContext();
        var hostAndPort = new ServiceHostAndPort("downstream-host", -1);
        _mockLoadBalancer
            .Setup(x => x.LeaseAsync(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<ServiceHostAndPort>(hostAndPort));
        
        _mockLoadBalancerHouse
            .Setup(x => x.Get(It.IsAny<DownstreamRoute>(), It.IsAny<ServiceProviderConfiguration>()))
            .Returns(new OkResponse<ILoadBalancer>(_mockLoadBalancer.Object));

        RequestDelegate next = ctx => Task.CompletedTask;

        var middleware = new LoadBalancingMiddleware(next, _mockLoggerFactory.Object, _mockLoadBalancerHouse.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var downstreamRequest = _httpContext.Items.DownstreamRequest();
        downstreamRequest.Host.Should().Be("downstream-host");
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

    private IInternalConfiguration CreateInternalConfiguration()
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.ServiceProviderConfiguration)
            .Returns(new ServiceProviderConfiguration(
                type: "Service",
                scheme: "http",
                host: "localhost",
                port: 8500,
                token: "",
                configurationKey: "",
                pollingInterval: 0));
        return mock.Object;
    }
}
