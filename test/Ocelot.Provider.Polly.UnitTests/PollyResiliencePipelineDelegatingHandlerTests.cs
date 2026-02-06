using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.Provider.Polly.Interfaces;
using Polly;
using Polly.CircuitBreaker;
using System.Net;
using Xunit;

namespace Ocelot.Provider.Polly.UnitTests;

public class PollyResiliencePipelineDelegatingHandlerTests
{
    private readonly Mock<IHttpContextAccessor> _contextAccessor;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IPollyQoSResiliencePipelineProvider<HttpResponseMessage>> _qosProvider;
    private readonly Mock<HttpContext> _httpContext;
    private readonly Mock<IServiceProvider> _serviceProvider;

    public PollyResiliencePipelineDelegatingHandlerTests()
    {
        _contextAccessor = new Mock<IHttpContextAccessor>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _qosProvider = new Mock<IPollyQoSResiliencePipelineProvider<HttpResponseMessage>>();
        _httpContext = new Mock<HttpContext>();
        _serviceProvider = new Mock<IServiceProvider>();

        _loggerFactory
            .Setup(x => x.CreateLogger<PollyResiliencePipelineDelegatingHandler>())
            .Returns(_logger.Object);

        _httpContext
            .Setup(x => x.RequestServices)
            .Returns(_serviceProvider.Object);

        _contextAccessor
            .Setup(x => x.HttpContext)
            .Returns(_httpContext.Object);

        _serviceProvider
            .Setup(x => x.GetService(typeof(IPollyQoSResiliencePipelineProvider<HttpResponseMessage>)))
            .Returns(_qosProvider.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange
        var route = CreateDownstreamRoute();

        // Act
        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object);

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldCreateLogger()
    {
        // Arrange
        var route = CreateDownstreamRoute();

        // Act
        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object);

        // Assert
        _loggerFactory.Verify(x => x.CreateLogger<PollyResiliencePipelineDelegatingHandler>(), Times.Once);
    }

    #endregion

    #region SendAsync Tests

    [Fact]
    public async Task SendAsync_WithNoPipeline_ShouldCallInnerHandler()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK);
        var innerHandler = new TestDelegatingHandler(expectedResponse);

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns((ResiliencePipeline<HttpResponseMessage>)null);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        var result = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(expectedResponse);
    }

    [Fact]
    public async Task SendAsync_WithPipeline_ShouldExecuteThroughPipeline()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK);
        var innerHandler = new TestDelegatingHandler(expectedResponse);
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        var result = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(expectedResponse);
        _qosProvider.Verify(x => x.GetResiliencePipeline(route), Times.Once);
    }

    [Fact]
    public async Task SendAsync_ShouldPassRequestToInnerHandler()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var capturedRequest = (HttpRequestMessage)null;
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK);
        var innerHandler = new TestDelegatingHandler(req =>
        {
            capturedRequest = req;
            return expectedResponse;
        });
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/test");

        // Act
        await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        capturedRequest.Should().BeSameAs(request);
    }

    [Fact]
    public async Task SendAsync_WithCancellation_ShouldRespectCancellation()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var cts = new CancellationTokenSource();
        var innerHandler = new TestDelegatingHandler(async (req, ct) =>
        {
            await Task.Delay(5000, ct); // Long delay that should be cancelled
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        cts.CancelAfter(50); // Cancel quickly
        var act = async () => await invoker.SendAsync(request, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task SendAsync_WithSuccess_ShouldReturnResponse()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("Success")
        };
        var innerHandler = new TestDelegatingHandler(expectedResponse);
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        var result = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await result.Content.ReadAsStringAsync();
        content.Should().Be("Success");
    }

    [Fact]
    public async Task SendAsync_WithServerError_ShouldReturnErrorResponse()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.InternalServerError);
        var innerHandler = new TestDelegatingHandler(expectedResponse);
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        var result = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task SendAsync_WithHttpRequestException_ShouldPropagateException()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var innerHandler = new TestDelegatingHandler(_ =>
            throw new HttpRequestException("Connection failed"));
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        var act = async () => await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<HttpRequestException>()
            .WithMessage("Connection failed");
    }

    [Fact]
    public async Task SendAsync_ShouldUseCorrectPipelineForRoute()
    {
        // Arrange
        var route = CreateDownstreamRoute(loadBalancerKey: "specific-route");
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK);
        var innerHandler = new TestDelegatingHandler(expectedResponse);
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(It.Is<DownstreamRoute>(r => r.LoadBalancerKey == "specific-route")))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        _qosProvider.Verify(x => x.GetResiliencePipeline(It.Is<DownstreamRoute>(r => r.LoadBalancerKey == "specific-route")), Times.Once);
    }

    #endregion

    #region Service Provider Integration Tests

    [Fact]
    public async Task SendAsync_ShouldResolveQoSProviderFromServiceProvider()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK);
        var innerHandler = new TestDelegatingHandler(expectedResponse);
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        // Act
        await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        _serviceProvider.Verify(x => x.GetService(typeof(IPollyQoSResiliencePipelineProvider<HttpResponseMessage>)), Times.Once);
    }

    #endregion

    #region Multiple Requests Tests

    [Fact]
    public async Task SendAsync_MultipleRequests_ShouldUseSamePipelineProvider()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK);
        var innerHandler = new TestDelegatingHandler(expectedResponse);
        var pipeline = ResiliencePipeline<HttpResponseMessage>.Empty;

        _qosProvider
            .Setup(x => x.GetResiliencePipeline(route))
            .Returns(pipeline);

        var handler = new PollyResiliencePipelineDelegatingHandler(
            route,
            _contextAccessor.Object,
            _loggerFactory.Object)
        {
            InnerHandler = innerHandler
        };

        var invoker = new HttpMessageInvoker(handler);

        // Act
        for (int i = 0; i < 5; i++)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");
            await invoker.SendAsync(request, CancellationToken.None);
        }

        // Assert - Provider should be called for each request
        _qosProvider.Verify(x => x.GetResiliencePipeline(route), Times.Exactly(5));
    }

    #endregion

    #region Helper Methods

    private static DownstreamRoute CreateDownstreamRoute(string loadBalancerKey = "test-key")
    {
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = 5000
        };

        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithQosOptions(qosOptions)
            .WithLoadBalancerKey(loadBalancerKey)
            .Build();
    }

    #endregion

    #region Test Helpers

    private class TestDelegatingHandler : DelegatingHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public TestDelegatingHandler(HttpResponseMessage response)
            : this(_ => response)
        {
        }

        public TestDelegatingHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
            : this((req, _) => Task.FromResult(handler(req)))
        {
        }

        public TestDelegatingHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _handler(request, cancellationToken);
        }
    }

    #endregion
}
