using FluentAssertions;
using Moq;
using Ocelot.WebSockets;
using System.Net.WebSockets;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

/// <summary>
/// Tests for <see cref="ClientWebSocketProxy"/>.
/// </summary>
public class ClientWebSocketProxyTests
{
    private readonly Mock<WebSocket> _mockRealSocket;
    private readonly Mock<IClientWebSocketConnector> _mockConnector;
    private readonly Mock<IClientWebSocketOptions> _mockOptions;
    private readonly ClientWebSocketProxy _proxy;

    public ClientWebSocketProxyTests()
    {
        _mockRealSocket = new Mock<WebSocket>();
        _mockConnector = new Mock<IClientWebSocketConnector>();
        _mockOptions = new Mock<IClientWebSocketOptions>();
        
        _mockConnector.Setup(x => x.Options).Returns(_mockOptions.Object);
        _proxy = new ClientWebSocketProxy(_mockRealSocket.Object, _mockConnector.Object);
    }

    [Fact]
    public void ToWebSocket_ReturnsRealSocket()
    {
        // Act
        var webSocket = _proxy.ToWebSocket();

        // Assert
        webSocket.Should().BeSameAs(_mockRealSocket.Object);
    }

    [Fact]
    public void Options_ReturnsConnectorOptions()
    {
        // Act
        var options = _proxy.Options;

        // Assert
        options.Should().BeSameAs(_mockOptions.Object);
    }

    [Fact]
    public async Task ConnectAsync_DelegatesToConnector()
    {
        // Arrange
        var uri = new Uri("ws://localhost:5000");
        var cancellationToken = CancellationToken.None;

        _mockConnector
            .Setup(x => x.ConnectAsync(uri, cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.ConnectAsync(uri, cancellationToken);

        // Assert
        _mockConnector.Verify(x => x.ConnectAsync(uri, cancellationToken), Times.Once);
    }

    [Fact]
    public void CloseStatus_ReturnsRealSocketCloseStatus()
    {
        // Arrange
        _mockRealSocket.Setup(x => x.CloseStatus).Returns(WebSocketCloseStatus.NormalClosure);

        // Act
        var closeStatus = _proxy.CloseStatus;

        // Assert
        closeStatus.Should().Be(WebSocketCloseStatus.NormalClosure);
    }

    [Fact]
    public void CloseStatus_WhenNull_ReturnsNull()
    {
        // Arrange
        _mockRealSocket.Setup(x => x.CloseStatus).Returns((WebSocketCloseStatus?)null);

        // Act
        var closeStatus = _proxy.CloseStatus;

        // Assert
        closeStatus.Should().BeNull();
    }

    [Fact]
    public void CloseStatusDescription_ReturnsRealSocketDescription()
    {
        // Arrange
        var description = "Connection closed normally";
        _mockRealSocket.Setup(x => x.CloseStatusDescription).Returns(description);

        // Act
        var result = _proxy.CloseStatusDescription;

        // Assert
        result.Should().Be(description);
    }

    [Fact]
    public void State_ReturnsRealSocketState()
    {
        // Arrange
        _mockRealSocket.Setup(x => x.State).Returns(WebSocketState.Open);

        // Act
        var state = _proxy.State;

        // Assert
        state.Should().Be(WebSocketState.Open);
    }

    [Theory]
    [InlineData(WebSocketState.None)]
    [InlineData(WebSocketState.Connecting)]
    [InlineData(WebSocketState.Open)]
    [InlineData(WebSocketState.CloseSent)]
    [InlineData(WebSocketState.CloseReceived)]
    [InlineData(WebSocketState.Closed)]
    [InlineData(WebSocketState.Aborted)]
    public void State_ReturnsAllPossibleStates(WebSocketState expectedState)
    {
        // Arrange
        _mockRealSocket.Setup(x => x.State).Returns(expectedState);

        // Act
        var state = _proxy.State;

        // Assert
        state.Should().Be(expectedState);
    }

    [Fact]
    public void SubProtocol_ReturnsRealSocketSubProtocol()
    {
        // Arrange
        var subProtocol = "graphql-ws";
        _mockRealSocket.Setup(x => x.SubProtocol).Returns(subProtocol);

        // Act
        var result = _proxy.SubProtocol;

        // Assert
        result.Should().Be(subProtocol);
    }

    [Fact]
    public void Abort_CallsRealSocketAbort()
    {
        // Act
        _proxy.Abort();

        // Assert
        _mockRealSocket.Verify(x => x.Abort(), Times.Once);
    }

    [Fact]
    public async Task CloseAsync_DelegatesToRealSocket()
    {
        // Arrange
        var closeStatus = WebSocketCloseStatus.NormalClosure;
        var statusDescription = "Normal closure";
        var cancellationToken = CancellationToken.None;

        _mockRealSocket
            .Setup(x => x.CloseAsync(closeStatus, statusDescription, cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.CloseAsync(closeStatus, statusDescription, cancellationToken);

        // Assert
        _mockRealSocket.Verify(x => x.CloseAsync(closeStatus, statusDescription, cancellationToken), Times.Once);
    }

    [Fact]
    public async Task CloseOutputAsync_DelegatesToRealSocket()
    {
        // Arrange
        var closeStatus = WebSocketCloseStatus.EndpointUnavailable;
        var statusDescription = "Endpoint unavailable";
        var cancellationToken = CancellationToken.None;

        _mockRealSocket
            .Setup(x => x.CloseOutputAsync(closeStatus, statusDescription, cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.CloseOutputAsync(closeStatus, statusDescription, cancellationToken);

        // Assert
        _mockRealSocket.Verify(x => x.CloseOutputAsync(closeStatus, statusDescription, cancellationToken), Times.Once);
    }

    [Fact]
    public void Dispose_CallsRealSocketDispose()
    {
        // Act
        _proxy.Dispose();

        // Assert
        _mockRealSocket.Verify(x => x.Dispose(), Times.Once);
    }

    [Fact]
    public async Task ReceiveAsync_DelegatesToRealSocket()
    {
        // Arrange
        var buffer = new ArraySegment<byte>(new byte[4096]);
        var cancellationToken = CancellationToken.None;
        var expectedResult = new WebSocketReceiveResult(100, WebSocketMessageType.Text, true);

        _mockRealSocket
            .Setup(x => x.ReceiveAsync(buffer, cancellationToken))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await _proxy.ReceiveAsync(buffer, cancellationToken);

        // Assert
        result.Should().Be(expectedResult);
        _mockRealSocket.Verify(x => x.ReceiveAsync(buffer, cancellationToken), Times.Once);
    }

    [Fact]
    public async Task SendAsync_DelegatesToRealSocket()
    {
        // Arrange
        var buffer = new ArraySegment<byte>(new byte[] { 1, 2, 3, 4 });
        var messageType = WebSocketMessageType.Binary;
        var endOfMessage = true;
        var cancellationToken = CancellationToken.None;

        _mockRealSocket
            .Setup(x => x.SendAsync(buffer, messageType, endOfMessage, cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.SendAsync(buffer, messageType, endOfMessage, cancellationToken);

        // Assert
        _mockRealSocket.Verify(x => x.SendAsync(buffer, messageType, endOfMessage, cancellationToken), Times.Once);
    }

    [Fact]
    public void Proxy_ImplementsIClientWebSocket()
    {
        // Assert
        _proxy.Should().BeAssignableTo<IClientWebSocket>();
    }

    [Fact]
    public void Proxy_InheritsFromWebSocket()
    {
        // Assert
        _proxy.Should().BeAssignableTo<WebSocket>();
    }
}
