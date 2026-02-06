using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.QualityOfService;
using Ocelot.Requester;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Requester;

/// <summary>
/// Tests for <see cref="DelegatingHandlerFactory"/>.
/// </summary>
public class DelegatingHandlerFactoryTests
{
    private readonly Mock<ITracingHandlerFactory> _mockTracingFactory;
    private readonly Mock<IQoSFactory> _mockQoSFactory;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private readonly ServiceCollection _services;
    private ServiceProvider _serviceProvider;
    private DelegatingHandlerFactory _sut;

    public DelegatingHandlerFactoryTests()
    {
        _mockTracingFactory = new Mock<ITracingHandlerFactory>();
        _mockQoSFactory = new Mock<IQoSFactory>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _services = new ServiceCollection();
    }

    private void BuildServiceProvider()
    {
        _serviceProvider = _services.BuildServiceProvider();
        _sut = new DelegatingHandlerFactory(
            _mockTracingFactory.Object,
            _mockQoSFactory.Object,
            _serviceProvider,
            _mockLoggerFactory.Object);
    }

    private static DownstreamRoute CreateDownstreamRoute(
        bool useTracing = false,
        bool useQos = false,
        int? qosTimeout = null,
        List<string> delegatingHandlers = null)
    {
        var builder = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrLower)
            .WithHttpHandlerOptions(new HttpHandlerOptions { UseTracing = useTracing });

        if (delegatingHandlers != null)
        {
            builder.WithDelegatingHandlers(delegatingHandlers);
        }

        if (useQos || qosTimeout.HasValue)
        {
            var qos = new QoSOptions(qosTimeout ?? 5000);
            builder.WithQosOptions(qos);
        }
        else
        {
            builder.WithQosOptions(new QoSOptions());
        }

        return builder.Build();
    }

    [Fact]
    public void Get_WithNoHandlers_ShouldReturnEmptyList()
    {
        // Arrange
        BuildServiceProvider();
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void Get_WithTracing_ShouldAddTracingHandler()
    {
        // Arrange
        var tracingHandler = new TracingDelegatingHandler();
        _mockTracingFactory.Setup(x => x.Get()).Returns(tracingHandler);

        BuildServiceProvider();
        var route = CreateDownstreamRoute(useTracing: true);

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().Contain(tracingHandler);
    }

    [Fact]
    public void Get_WithQoS_ShouldAddQoSHandler()
    {
        // Arrange
        var qosHandler = new TestDelegatingHandler();
        _mockQoSFactory.Setup(x => x.Get(It.IsAny<DownstreamRoute>()))
            .Returns(new OkResponse<DelegatingHandler>(qosHandler));

        BuildServiceProvider();
        var route = CreateDownstreamRoute(useQos: true, qosTimeout: 5000);

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().Contain(qosHandler);
    }

    [Fact]
    public void Get_WithQoSError_ShouldAddNoQosDelegatingHandlerAndLogWarning()
    {
        // Arrange
        _mockQoSFactory.Setup(x => x.Get(It.IsAny<DownstreamRoute>()))
            .Returns(new ErrorResponse<DelegatingHandler>(new FakeError("QoS error")));

        BuildServiceProvider();
        var route = CreateDownstreamRoute(useQos: true, qosTimeout: 5000);

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().ContainSingle();
        result[0].Should().BeOfType<NoQosDelegatingHandler>();
        _mockLogger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.Once);
    }

    [Fact]
    public void Get_WithQoSReturnsNull_ShouldAddNoQosDelegatingHandler()
    {
        // Arrange
        _mockQoSFactory.Setup(x => x.Get(It.IsAny<DownstreamRoute>()))
            .Returns((Response<DelegatingHandler>)null);

        BuildServiceProvider();
        var route = CreateDownstreamRoute(useQos: true, qosTimeout: 5000);

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().ContainSingle();
        result[0].Should().BeOfType<NoQosDelegatingHandler>();
    }

    [Fact]
    public void Get_WithGlobalDelegatingHandler_ShouldAddGlobalHandler()
    {
        // Arrange
        var globalHandler = new TestDelegatingHandler();
        _services.AddSingleton(new GlobalDelegatingHandler(globalHandler));

        BuildServiceProvider();
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().Contain(globalHandler);
    }

    [Fact]
    public void Get_WithMultipleGlobalDelegatingHandlers_ShouldAddAllGlobalHandlers()
    {
        // Arrange
        var globalHandler1 = new TestDelegatingHandler();
        var globalHandler2 = new TestDelegatingHandler();
        _services.AddSingleton(new GlobalDelegatingHandler(globalHandler1));
        _services.AddSingleton(new GlobalDelegatingHandler(globalHandler2));

        BuildServiceProvider();
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().Contain(globalHandler1);
        result.Should().Contain(globalHandler2);
    }

    [Fact]
    public void Get_WithDelegatingHandlerInConfig_ShouldAddRouteSpecificHandler()
    {
        // Arrange
        var routeHandler = new RouteSpecificHandler();
        _services.AddTransient<DelegatingHandler, RouteSpecificHandler>();

        BuildServiceProvider();
        var route = CreateDownstreamRoute(delegatingHandlers: new List<string> { nameof(RouteSpecificHandler) });

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().ContainSingle();
        result[0].Should().BeOfType<RouteSpecificHandler>();
    }

    [Fact]
    public void Get_WithGlobalHandlerInConfig_ShouldTreatAsRouteSpecific()
    {
        // Arrange
        var globalHandler = new GlobalTestHandler();
        _services.AddSingleton(new GlobalDelegatingHandler(globalHandler));

        BuildServiceProvider();
        var route = CreateDownstreamRoute(delegatingHandlers: new List<string> { nameof(GlobalTestHandler) });

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().Contain(globalHandler);
    }

    [Fact]
    public void Get_WithMultipleDelegatingHandlersInConfig_ShouldSortByConfigOrder()
    {
        // Arrange
        var handler1 = new Handler1();
        var handler2 = new Handler2();
        var handler3 = new Handler3();
        _services.AddTransient<DelegatingHandler, Handler1>();
        _services.AddTransient<DelegatingHandler, Handler2>();
        _services.AddTransient<DelegatingHandler, Handler3>();

        BuildServiceProvider();
        // Specify order: Handler3, Handler1, Handler2
        var route = CreateDownstreamRoute(delegatingHandlers: new List<string> { "Handler3", "Handler1", "Handler2" });

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().HaveCount(3);
        result[0].Should().BeOfType<Handler3>();
        result[1].Should().BeOfType<Handler1>();
        result[2].Should().BeOfType<Handler2>();
    }

    [Fact]
    public void Get_WithTracingAndQoS_ShouldAddBothHandlers()
    {
        // Arrange
        var tracingHandler = new TracingDelegatingHandler();
        var qosHandler = new TestDelegatingHandler();

        _mockTracingFactory.Setup(x => x.Get()).Returns(tracingHandler);
        _mockQoSFactory.Setup(x => x.Get(It.IsAny<DownstreamRoute>()))
            .Returns(new OkResponse<DelegatingHandler>(qosHandler));

        BuildServiceProvider();
        var route = CreateDownstreamRoute(useTracing: true, useQos: true, qosTimeout: 5000);

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().Contain(tracingHandler);
        result.Should().Contain(qosHandler);
    }

    [Fact]
    public void Get_WithNoTracing_ShouldNotCallTracingFactory()
    {
        // Arrange
        BuildServiceProvider();
        var route = CreateDownstreamRoute(useTracing: false);

        // Act
        _sut.Get(route);

        // Assert
        _mockTracingFactory.Verify(x => x.Get(), Times.Never);
    }

    [Fact]
    public void Get_WithNoQoS_ShouldNotCallQoSFactory()
    {
        // Arrange
        BuildServiceProvider();
        var route = CreateDownstreamRoute(useQos: false);

        // Act
        _sut.Get(route);

        // Assert
        _mockQoSFactory.Verify(x => x.Get(It.IsAny<DownstreamRoute>()), Times.Never);
    }

    [Fact]
    public void Get_WithEmptyDelegatingHandlersList_ShouldNotAddRouteSpecificHandlers()
    {
        // Arrange
        _services.AddTransient<DelegatingHandler, TestDelegatingHandler>();

        BuildServiceProvider();
        var route = CreateDownstreamRoute(delegatingHandlers: new List<string>());

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Get_WithNonExistentHandlerInConfig_ShouldNotAddHandler()
    {
        // Arrange
        BuildServiceProvider();
        var route = CreateDownstreamRoute(delegatingHandlers: new List<string> { "NonExistentHandler" });

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().BeEmpty();
    }

    #region Test Handlers

    private class TestDelegatingHandler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class TracingDelegatingHandler : DelegatingHandler, ITracingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class RouteSpecificHandler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class GlobalTestHandler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class Handler1 : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class Handler2 : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class Handler3 : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class FakeError : Ocelot.Errors.Error
    {
        public FakeError(string message) : base(message, Ocelot.Errors.OcelotErrorCode.UnableToCompleteRequestError, 500)
        {
        }
    }

    #endregion
}
