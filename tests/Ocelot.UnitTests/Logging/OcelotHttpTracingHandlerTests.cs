using FluentAssertions;
using Moq;
using Moq.Protected;
using Ocelot.Infrastructure.RequestData;
using Ocelot.Logging;
using Ocelot.Responses;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Logging;

/// <summary>
/// Tests for <see cref="OcelotHttpTracingHandler"/>.
/// </summary>
public class OcelotHttpTracingHandlerTests
{
    private readonly Mock<IOcelotTracer> _mockTracer;
    private readonly Mock<IRequestScopedDataRepository> _mockRepository;

    public OcelotHttpTracingHandlerTests()
    {
        _mockTracer = new Mock<IOcelotTracer>();
        _mockRepository = new Mock<IRequestScopedDataRepository>();

        _mockRepository.Setup(x => x.Add(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse());
    }

    #region TraceId Constant Tests

    [Fact]
    public void TraceId_ShouldBeTraceId()
    {
        // Assert
        OcelotHttpTracingHandler.TraceId.Should().Be("TraceId");
    }

    #endregion

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateInstance()
    {
        // Act
        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullTracer_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new OcelotHttpTracingHandler(null, _mockRepository.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("tracer");
    }

    [Fact]
    public void Constructor_WithNullRepository_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new OcelotHttpTracingHandler(_mockTracer.Object, null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("repo");
    }

    [Fact]
    public void Constructor_WithNullHttpMessageHandler_ShouldUseDefaultHandler()
    {
        // Act
        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object, null);

        // Assert
        handler.Should().NotBeNull();
        handler.InnerHandler.Should().NotBeNull();
        handler.InnerHandler.Should().BeOfType<HttpClientHandler>();
    }

    [Fact]
    public void Constructor_WithCustomHttpMessageHandler_ShouldUseProvidedHandler()
    {
        // Arrange
        var customHandler = new TestHttpMessageHandler();

        // Act
        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object, customHandler);

        // Assert
        handler.InnerHandler.Should().BeSameAs(customHandler);
    }

    #endregion

    #region SendAsync Tests

    [Fact]
    public async Task SendAsync_ShouldDelegateToTracer()
    {
        // Arrange
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.OK);
        _mockTracer.Setup(x => x.SendAsync(
            It.IsAny<HttpRequestMessage>(),
            It.IsAny<Action<string>>(),
            It.IsAny<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);
        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://test.com");

        // Act
        var response = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        _mockTracer.Verify(x => x.SendAsync(
            request,
            It.IsAny<Action<string>>(),
            It.IsAny<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>(),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SendAsync_ShouldReturnTracerResponse()
    {
        // Arrange
        var expectedResponse = new HttpResponseMessage(HttpStatusCode.Created);
        _mockTracer.Setup(x => x.SendAsync(
            It.IsAny<HttpRequestMessage>(),
            It.IsAny<Action<string>>(),
            It.IsAny<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);
        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://test.com");

        // Act
        var response = await invoker.SendAsync(request, CancellationToken.None);

        // Assert
        response.Should().BeSameAs(expectedResponse);
    }

    [Fact]
    public async Task SendAsync_AddTraceIdCallback_ShouldAddToRepository()
    {
        // Arrange
        Action<string> capturedCallback = null;
        _mockTracer.Setup(x => x.SendAsync(
            It.IsAny<HttpRequestMessage>(),
            It.IsAny<Action<string>>(),
            It.IsAny<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>(),
            It.IsAny<CancellationToken>()))
            .Callback<HttpRequestMessage, Action<string>, Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>, CancellationToken>(
                (req, callback, send, ct) => { capturedCallback = callback; })
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));

        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);
        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://test.com");

        // Act
        await invoker.SendAsync(request, CancellationToken.None);

        // Verify callback was captured
        capturedCallback.Should().NotBeNull();

        // Invoke the callback
        capturedCallback("test-trace-id");

        // Assert
        _mockRepository.Verify(x => x.Add(OcelotHttpTracingHandler.TraceId, "test-trace-id"), Times.Once);
    }

    [Fact]
    public async Task SendAsync_WithCancellationToken_ShouldPassToTracer()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        CancellationToken capturedToken = default;

        _mockTracer.Setup(x => x.SendAsync(
            It.IsAny<HttpRequestMessage>(),
            It.IsAny<Action<string>>(),
            It.IsAny<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>(),
            It.IsAny<CancellationToken>()))
            .Callback<HttpRequestMessage, Action<string>, Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>, CancellationToken>(
                (req, callback, send, ct) => { capturedToken = ct; })
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK));

        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);
        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://test.com");

        // Act
        await invoker.SendAsync(request, token);

        // Assert
        capturedToken.Should().Be(token);
    }

    [Fact]
    public async Task SendAsync_WhenTracerThrows_ShouldPropagateException()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Tracer failed");
        _mockTracer.Setup(x => x.SendAsync(
            It.IsAny<HttpRequestMessage>(),
            It.IsAny<Action<string>>(),
            It.IsAny<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>(),
            It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);
        var invoker = new HttpMessageInvoker(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://test.com");

        // Act
        var act = () => invoker.SendAsync(request, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Tracer failed");
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void Class_ShouldImplementITracingHandler()
    {
        // Arrange & Act
        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);

        // Assert
        handler.Should().BeAssignableTo<ITracingHandler>();
    }

    [Fact]
    public void Class_ShouldExtendDelegatingHandler()
    {
        // Arrange & Act
        var handler = new OcelotHttpTracingHandler(_mockTracer.Object, _mockRepository.Object);

        // Assert
        handler.Should().BeAssignableTo<DelegatingHandler>();
    }

    #endregion

    #region Helper Classes

    private class TestHttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    #endregion
}
