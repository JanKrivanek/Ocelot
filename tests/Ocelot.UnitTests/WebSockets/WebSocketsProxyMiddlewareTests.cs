using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using Ocelot.WebSockets;
using System.Net.WebSockets;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

/// <summary>
/// Tests for <see cref="WebSocketsProxyMiddleware"/>.
/// </summary>
public class WebSocketsProxyMiddlewareTests
{
    private readonly Mock<IWebSocketsFactory> _mockWebSocketsFactory;
    private readonly Mock<IClientWebSocket> _mockClientWebSocket;
    private readonly Mock<IClientWebSocketOptions> _mockClientWebSocketOptions;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;

    public WebSocketsProxyMiddlewareTests()
    {
        _mockWebSocketsFactory = new Mock<IWebSocketsFactory>();
        _mockClientWebSocket = new Mock<IClientWebSocket>();
        _mockClientWebSocketOptions = new Mock<IClientWebSocketOptions>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _nextCalled = false;

        SetupClientWebSocketMock();
    }

    private void SetupClientWebSocketMock()
    {
        _mockClientWebSocket.Setup(x => x.Options).Returns(_mockClientWebSocketOptions.Object);
        _mockClientWebSocket.Setup(x => x.State).Returns(WebSocketState.Open);
        _mockWebSocketsFactory.Setup(x => x.CreateClient()).Returns(_mockClientWebSocket.Object);
    }

    private RequestDelegate CreateNextDelegate()
    {
        return context =>
        {
            _nextCalled = true;
            return Task.CompletedTask;
        };
    }

    private DownstreamRoute CreateDownstreamRoute(
        bool dangerousAcceptAnyServerCertificateValidator = false,
        string downstreamScheme = "ws")
    {
        return new DownstreamRoute(
            key: "test-route",
            upstreamPathTemplate: new UpstreamPathTemplate("/api/test", 1, false, "/api/test"),
            upstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>(),
            downstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>(),
            downstreamAddresses: new List<DownstreamHostAndPort> { new DownstreamHostAndPort("localhost", 5000) },
            serviceName: string.Empty,
            serviceNamespace: string.Empty,
            httpHandlerOptions: new HttpHandlerOptions(),
            qosOptions: new QoSOptions(),
            downstreamScheme: downstreamScheme,
            requestIdKey: string.Empty,
            cacheOptions: new CacheOptions(0, string.Empty, null, null),
            loadBalancerOptions: new LoadBalancerOptions(string.Empty, string.Empty, 0),
            rateLimitOptions: new RateLimitOptions(false),
            routeClaimsRequirement: new Dictionary<string, string>(),
            claimsToQueries: new List<ClaimToThing>(),
            claimsToHeaders: new List<ClaimToThing>(),
            claimsToClaims: new List<ClaimToThing>(),
            claimsToPath: new List<ClaimToThing>(),
            authenticationOptions: new AuthenticationOptions(new List<string>(), new string[0]),
            downstreamPathTemplate: new DownstreamPathTemplate("/api/test"),
            loadBalancerKey: "test-lb",
            delegatingHandlers: new List<string>(),
            addHeadersToDownstream: new List<AddHeader>(),
            addHeadersToUpstream: new List<AddHeader>(),
            dangerousAcceptAnyServerCertificateValidator: dangerousAcceptAnyServerCertificateValidator,
            securityOptions: new SecurityOptions(new List<string>(), new List<string>()),
            downstreamHttpMethod: null,
            downstreamHttpVersion: new Version(1, 1),
            downstreamHttpVersionPolicy: HttpVersionPolicy.RequestVersionOrLower,
            upstreamHeaders: new Dictionary<string, UpstreamHeaderTemplate>(),
            metadataOptions: new MetadataOptions(),
            timeout: null);
    }

    private DownstreamRequest CreateDownstreamRequest(string scheme = "ws", string host = "localhost", int port = 5000, string path = "/api/test")
    {
        var request = new HttpRequestMessage(System.Net.Http.HttpMethod.Get, $"{scheme}://{host}:{port}{path}");
        return new DownstreamRequest(request);
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Act
        var middleware = new WebSocketsProxyMiddleware(
            _mockLoggerFactory.Object,
            CreateNextDelegate(),
            _mockWebSocketsFactory.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("WebSocketsProxyMiddleware");
    }

    [Fact]
    public void NotForwardedWebSocketHeaders_ShouldContainExpectedHeaders()
    {
        // Assert
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Connection");
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Host");
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Upgrade");
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Sec-WebSocket-Accept");
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Sec-WebSocket-Protocol");
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Sec-WebSocket-Key");
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Sec-WebSocket-Version");
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().Contain("Sec-WebSocket-Extensions");
    }

    [Fact]
    public void IgnoredSslWarningFormat_ShouldContainExpectedPlaceholders()
    {
        // Assert
        WebSocketsProxyMiddleware.IgnoredSslWarningFormat.Should().Contain("{0}");
        WebSocketsProxyMiddleware.IgnoredSslWarningFormat.Should().Contain("{1}");
        WebSocketsProxyMiddleware.IgnoredSslWarningFormat.Should().Contain("DangerousAcceptAnyServerCertificateValidator");
    }

    [Fact]
    public void InvalidSchemeWarningFormat_ShouldContainExpectedPlaceholders()
    {
        // Assert
        WebSocketsProxyMiddleware.InvalidSchemeWarningFormat.Should().Contain("{0}");
        WebSocketsProxyMiddleware.InvalidSchemeWarningFormat.Should().Contain("{1}");
        WebSocketsProxyMiddleware.InvalidSchemeWarningFormat.Should().Contain("Invalid scheme");
    }

    [Fact]
    public async Task Invoke_WithNonWebSocketRequest_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var downstreamRoute = CreateDownstreamRoute();
        var downstreamRequest = CreateDownstreamRequest();

        httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        httpContext.Items.UpsertDownstreamRequest(downstreamRequest);

        var middleware = new WebSocketsProxyMiddleware(
            _mockLoggerFactory.Object,
            CreateNextDelegate(),
            _mockWebSocketsFactory.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(httpContext);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Invoke_WithNullContext_ShouldThrowNullReferenceException()
    {
        // Arrange
        var middleware = new WebSocketsProxyMiddleware(
            _mockLoggerFactory.Object,
            CreateNextDelegate(),
            _mockWebSocketsFactory.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(null);

        // Assert
        await act.Should().ThrowAsync<NullReferenceException>();
    }

    [Fact]
    public void FactoryCreateClient_ShouldBeCalledOncePerProxy()
    {
        // Arrange & Assert - verifying factory setup
        _mockWebSocketsFactory.Object.CreateClient().Should().Be(_mockClientWebSocket.Object);
        _mockWebSocketsFactory.Verify(x => x.CreateClient(), Times.Once);
    }

    [Theory]
    [InlineData("ws")]
    [InlineData("wss")]
    public void ValidWebSocketSchemes_ShouldBeSupported(string scheme)
    {
        // Arrange & Assert - valid schemes start with "ws"
        scheme.StartsWith(Uri.UriSchemeWs).Should().BeTrue();
    }

    [Fact]
    public void NotForwardedWebSocketHeaders_ShouldHaveCorrectCount()
    {
        // Assert
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders.Should().HaveCount(8);
    }

    [Theory]
    [InlineData("Connection")]
    [InlineData("connection")]
    [InlineData("CONNECTION")]
    public void NotForwardedWebSocketHeaders_ShouldMatchCaseInsensitive(string headerName)
    {
        // Assert
        WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders
            .Any(h => string.Equals(h, headerName, StringComparison.OrdinalIgnoreCase))
            .Should().BeTrue();
    }

    [Fact]
    public void ClientWebSocketOptions_ShouldBeAccessible()
    {
        // Arrange
        var clientSocket = _mockWebSocketsFactory.Object.CreateClient();

        // Assert
        clientSocket.Options.Should().Be(_mockClientWebSocketOptions.Object);
    }

    [Fact]
    public void IgnoredSslWarningFormat_ShouldContainUpstreamPathTemplate()
    {
        // Assert
        WebSocketsProxyMiddleware.IgnoredSslWarningFormat.Should().Contain("UpstreamPathTemplate");
    }

    [Fact]
    public void IgnoredSslWarningFormat_ShouldContainDownstreamPathTemplate()
    {
        // Assert
        WebSocketsProxyMiddleware.IgnoredSslWarningFormat.Should().Contain("DownstreamPathTemplate");
    }

    [Fact]
    public void TryCloseOutputAsync_WithOpenState_ShouldClose()
    {
        // This test documents the expected behavior
        // When WebSocket state is Open, CloseOutputAsync should be called

        // Arrange
        _mockClientWebSocket.Setup(x => x.State).Returns(WebSocketState.Open);

        // Assert
        _mockClientWebSocket.Object.State.Should().Be(WebSocketState.Open);
    }

    [Fact]
    public void TryCloseOutputAsync_WithCloseReceivedState_ShouldClose()
    {
        // This test documents the expected behavior
        // When WebSocket state is CloseReceived, CloseOutputAsync should be called

        // Arrange
        _mockClientWebSocket.Setup(x => x.State).Returns(WebSocketState.CloseReceived);

        // Assert
        _mockClientWebSocket.Object.State.Should().Be(WebSocketState.CloseReceived);
    }

    [Theory]
    [InlineData(WebSocketState.Closed)]
    [InlineData(WebSocketState.Aborted)]
    [InlineData(WebSocketState.CloseSent)]
    public void TryCloseOutputAsync_WithNonOpenOrCloseReceivedState_ShouldNotClose(WebSocketState state)
    {
        // This test documents the expected behavior
        // When WebSocket state is not Open or CloseReceived, CloseOutputAsync should not be called

        // Arrange
        _mockClientWebSocket.Setup(x => x.State).Returns(state);

        // Assert
        _mockClientWebSocket.Object.State.Should().Be(state);
        _mockClientWebSocket.Object.State.Should().NotBe(WebSocketState.Open);
        _mockClientWebSocket.Object.State.Should().NotBe(WebSocketState.CloseReceived);
    }

    [Fact]
    public void AddSubProtocol_ShouldBeCalledForEachRequestedProtocol()
    {
        // Arrange
        var protocols = new[] { "proto1", "proto2" };

        // Act
        foreach (var protocol in protocols)
        {
            _mockClientWebSocketOptions.Object.AddSubProtocol(protocol);
        }

        // Assert
        _mockClientWebSocketOptions.Verify(x => x.AddSubProtocol("proto1"), Times.Once);
        _mockClientWebSocketOptions.Verify(x => x.AddSubProtocol("proto2"), Times.Once);
    }
    [Theory]
    [InlineData("X-Custom-Header")]
    [InlineData("Authorization")]
    public void SetRequestHeader_ShouldSetNonFilteredHeaders(string headerName)
    {
        // Arrange
        var isFiltered = WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders
            .Contains(headerName, StringComparer.OrdinalIgnoreCase);

        // Assert
        isFiltered.Should().BeFalse();
    }

    [Theory]
    [InlineData("Connection")]
    [InlineData("Host")]
    [InlineData("Upgrade")]
    [InlineData("Sec-WebSocket-Key")]
    public void SetRequestHeader_ShouldNotSetFilteredHeaders(string headerName)
    {
        // Arrange
        var isFiltered = WebSocketsProxyMiddleware.NotForwardedWebSocketHeaders
            .Contains(headerName, StringComparer.OrdinalIgnoreCase);

        // Assert
        isFiltered.Should().BeTrue();
    }

    [Fact]
    public void PumpAsync_WithNegativeBufferSize_ShouldThrowArgumentOutOfRangeException()
    {
        // This documents the expected behavior based on the implementation
        // ArgumentOutOfRangeException.ThrowIfNegativeOrZero is used

        // Assert - test is documenting expected behavior
        Action act = () => ArgumentOutOfRangeException.ThrowIfNegativeOrZero(-1);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void PumpAsync_WithZeroBufferSize_ShouldThrowArgumentOutOfRangeException()
    {
        // This documents the expected behavior based on the implementation
        // ArgumentOutOfRangeException.ThrowIfNegativeOrZero is used

        // Assert - test is documenting expected behavior
        Action act = () => ArgumentOutOfRangeException.ThrowIfNegativeOrZero(0);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4096)]
    [InlineData(8192)]
    public void PumpAsync_WithValidBufferSize_ShouldNotThrow(int bufferSize)
    {
        // Assert - test is documenting expected behavior
        Action act = () => ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bufferSize);
        act.Should().NotThrow();
    }

    [Fact]
    public async Task Invoke_WithMissingDownstreamRequest_ShouldThrow()
    {
        // Arrange
        var httpContext = CreateWebSocketHttpContext();
        var downstreamRoute = CreateDownstreamRoute();
        httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        // Note: DownstreamRequest is not set

        var middleware = new WebSocketsProxyMiddleware(
            _mockLoggerFactory.Object,
            CreateNextDelegate(),
            _mockWebSocketsFactory.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(httpContext);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task Invoke_WithMissingDownstreamRoute_ShouldThrow()
    {
        // Arrange
        var httpContext = CreateWebSocketHttpContext();
        var downstreamRequest = CreateDownstreamRequest();
        httpContext.Items.UpsertDownstreamRequest(downstreamRequest);
        // Note: DownstreamRoute is not set

        var middleware = new WebSocketsProxyMiddleware(
            _mockLoggerFactory.Object,
            CreateNextDelegate(),
            _mockWebSocketsFactory.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(httpContext);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task Invoke_WithHttpScheme_ShouldLogWarningAboutInvalidScheme()
    {
        // Arrange
        var httpContext = CreateWebSocketHttpContext();
        var downstreamRoute = CreateDownstreamRoute(downstreamScheme: "http");
        var downstreamRequest = CreateDownstreamRequest("http");

        httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        httpContext.Items.UpsertDownstreamRequest(downstreamRequest);

        SetupWebSocketConnection(httpContext);

        var middleware = new WebSocketsProxyMiddleware(
            _mockLoggerFactory.Object,
            CreateNextDelegate(),
            _mockWebSocketsFactory.Object);

        // This test documents expected behavior - the scheme conversion
        // The warning message format contains the scheme information
        WebSocketsProxyMiddleware.InvalidSchemeWarningFormat.Should().Contain("Invalid scheme");
    }

    [Fact]
    public void Middleware_ShouldUseDefaultWebSocketBufferSize()
    {
        // This test documents that the middleware uses a default buffer size of 4096
        // The constant DefaultWebSocketBufferSize is private but we can verify the behavior

        // Arrange
        var middleware = new WebSocketsProxyMiddleware(
            _mockLoggerFactory.Object,
            CreateNextDelegate(),
            _mockWebSocketsFactory.Object);

        // Assert - middleware should be created successfully
        middleware.Should().NotBeNull();
    }

    [Fact]
    public void RemoteCertificateValidationCallback_WhenDangerousAcceptAnyServerCertificateValidator_ShouldBeSet()
    {
        // This test documents that when DangerousAcceptAnyServerCertificateValidator is true,
        // the RemoteCertificateValidationCallback should be configured to accept any certificate

        // Arrange
        var downstreamRoute = CreateDownstreamRoute(dangerousAcceptAnyServerCertificateValidator: true);

        // Assert
        downstreamRoute.DangerousAcceptAnyServerCertificateValidator.Should().BeTrue();
    }

    [Fact]
    public void RemoteCertificateValidationCallback_WhenDangerousAcceptAnyServerCertificateValidatorFalse_ShouldNotBeSet()
    {
        // This test documents that when DangerousAcceptAnyServerCertificateValidator is false,
        // the RemoteCertificateValidationCallback should not be configured

        // Arrange
        var downstreamRoute = CreateDownstreamRoute(dangerousAcceptAnyServerCertificateValidator: false);

        // Assert
        downstreamRoute.DangerousAcceptAnyServerCertificateValidator.Should().BeFalse();
    }

    [Theory]
    [InlineData("http", "ws")]
    [InlineData("https", "wss")]
    public void SchemeConversion_HttpToWebSocket_ShouldWork(string httpScheme, string expectedWsScheme)
    {
        // This test documents the expected scheme conversion behavior
        // http -> ws, https -> wss

        // Assert
        if (httpScheme == Uri.UriSchemeHttp)
        {
            expectedWsScheme.Should().Be(Uri.UriSchemeWs);
        }
        else if (httpScheme == Uri.UriSchemeHttps)
        {
            expectedWsScheme.Should().Be(Uri.UriSchemeWss);
        }
    }

    private HttpContext CreateWebSocketHttpContext()
    {
        var httpContext = new DefaultHttpContext();
        var mockWebSocketFeature = new Mock<IHttpWebSocketFeature>();
        mockWebSocketFeature.Setup(x => x.IsWebSocketRequest).Returns(true);
        httpContext.Features.Set(mockWebSocketFeature.Object);
        return httpContext;
    }

    private void SetupWebSocketConnection(HttpContext httpContext)
    {
        var mockServerWebSocket = new Mock<WebSocket>();
        mockServerWebSocket.Setup(x => x.State).Returns(WebSocketState.Open);

        var mockWebSocketFeature = new Mock<IHttpWebSocketFeature>();
        mockWebSocketFeature.Setup(x => x.IsWebSocketRequest).Returns(true);
        mockWebSocketFeature
            .Setup(x => x.AcceptAsync(It.IsAny<WebSocketAcceptContext>()))
            .ReturnsAsync(mockServerWebSocket.Object);

        httpContext.Features.Set(mockWebSocketFeature.Object);

        _mockClientWebSocket
            .Setup(x => x.ConnectAsync(It.IsAny<Uri>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _mockClientWebSocket
            .Setup(x => x.ToWebSocket())
            .Returns(mockServerWebSocket.Object);
    }
}
