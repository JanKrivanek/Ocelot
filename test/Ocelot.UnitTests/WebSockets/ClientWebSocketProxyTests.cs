using FluentAssertions;
using Moq;
using Ocelot.WebSockets;
using System.Net.WebSockets;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

public class ClientWebSocketProxyTests
{
    private readonly Mock<WebSocket> _mockWebSocket;
    private readonly Mock<IClientWebSocketConnector> _mockConnector;
    private readonly Mock<IClientWebSocketOptions> _mockOptions;
    private readonly ClientWebSocketProxy _proxy;

    public ClientWebSocketProxyTests()
    {
        _mockWebSocket = new Mock<WebSocket>();
        _mockConnector = new Mock<IClientWebSocketConnector>();
        _mockOptions = new Mock<IClientWebSocketOptions>();

        _mockConnector.Setup(x => x.Options).Returns(_mockOptions.Object);

        _proxy = new ClientWebSocketProxy(_mockWebSocket.Object, _mockConnector.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var proxy = new ClientWebSocketProxy(_mockWebSocket.Object, _mockConnector.Object);

        // Assert
        proxy.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullSocket_ShouldThrowNullReferenceOnAccess()
    {
        // Arrange & Act
        var proxy = new ClientWebSocketProxy(null, _mockConnector.Object);

        // Assert - accessing properties should throw
        var act = () => proxy.State;
        act.Should().Throw<NullReferenceException>();
    }

    #endregion

    #region IClientWebSocketConnector Tests

    [Fact]
    public void Options_ShouldReturnConnectorOptions()
    {
        // Arrange & Act
        var options = _proxy.Options;

        // Assert
        options.Should().Be(_mockOptions.Object);
    }

    [Fact]
    public void ToWebSocket_ShouldReturnInnerWebSocket()
    {
        // Arrange & Act
        var webSocket = _proxy.ToWebSocket();

        // Assert
        webSocket.Should().Be(_mockWebSocket.Object);
    }

    [Fact]
    public async Task ConnectAsync_ShouldCallConnectorConnectAsync()
    {
        // Arrange
        var uri = new Uri("ws://localhost:5000");
        var cancellationToken = CancellationToken.None;
        _mockConnector.Setup(x => x.ConnectAsync(uri, cancellationToken)).Returns(Task.CompletedTask);

        // Act
        await _proxy.ConnectAsync(uri, cancellationToken);

        // Assert
        _mockConnector.Verify(x => x.ConnectAsync(uri, cancellationToken), Times.Once);
    }

    #endregion

    #region WebSocket Property Tests

    [Fact]
    public void CloseStatus_ShouldReturnInnerWebSocketCloseStatus()
    {
        // Arrange
        _mockWebSocket.Setup(x => x.CloseStatus).Returns(WebSocketCloseStatus.NormalClosure);

        // Act
        var closeStatus = _proxy.CloseStatus;

        // Assert
        closeStatus.Should().Be(WebSocketCloseStatus.NormalClosure);
    }

    [Fact]
    public void CloseStatus_WhenNull_ShouldReturnNull()
    {
        // Arrange
        _mockWebSocket.Setup(x => x.CloseStatus).Returns((WebSocketCloseStatus?)null);

        // Act
        var closeStatus = _proxy.CloseStatus;

        // Assert
        closeStatus.Should().BeNull();
    }

    [Fact]
    public void CloseStatusDescription_ShouldReturnInnerWebSocketDescription()
    {
        // Arrange
        var expectedDescription = "Connection closed normally";
        _mockWebSocket.Setup(x => x.CloseStatusDescription).Returns(expectedDescription);

        // Act
        var description = _proxy.CloseStatusDescription;

        // Assert
        description.Should().Be(expectedDescription);
    }

    [Theory]
    [InlineData(WebSocketState.None)]
    [InlineData(WebSocketState.Connecting)]
    [InlineData(WebSocketState.Open)]
    [InlineData(WebSocketState.CloseSent)]
    [InlineData(WebSocketState.CloseReceived)]
    [InlineData(WebSocketState.Closed)]
    [InlineData(WebSocketState.Aborted)]
    public void State_ShouldReturnInnerWebSocketState(WebSocketState expectedState)
    {
        // Arrange
        _mockWebSocket.Setup(x => x.State).Returns(expectedState);

        // Act
        var state = _proxy.State;

        // Assert
        state.Should().Be(expectedState);
    }

    [Fact]
    public void SubProtocol_ShouldReturnInnerWebSocketSubProtocol()
    {
        // Arrange
        var expectedProtocol = "graphql-ws";
        _mockWebSocket.Setup(x => x.SubProtocol).Returns(expectedProtocol);

        // Act
        var protocol = _proxy.SubProtocol;

        // Assert
        protocol.Should().Be(expectedProtocol);
    }

    [Fact]
    public void SubProtocol_WhenNull_ShouldReturnNull()
    {
        // Arrange
        _mockWebSocket.Setup(x => x.SubProtocol).Returns((string)null);

        // Act
        var protocol = _proxy.SubProtocol;

        // Assert
        protocol.Should().BeNull();
    }

    #endregion

    #region WebSocket Method Tests

    [Fact]
    public void Abort_ShouldCallInnerWebSocketAbort()
    {
        // Arrange & Act
        _proxy.Abort();

        // Assert
        _mockWebSocket.Verify(x => x.Abort(), Times.Once);
    }

    [Fact]
    public async Task CloseAsync_ShouldCallInnerWebSocketCloseAsync()
    {
        // Arrange
        var closeStatus = WebSocketCloseStatus.NormalClosure;
        var statusDescription = "Test close";
        var cancellationToken = CancellationToken.None;

        _mockWebSocket
            .Setup(x => x.CloseAsync(closeStatus, statusDescription, cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.CloseAsync(closeStatus, statusDescription, cancellationToken);

        // Assert
        _mockWebSocket.Verify(x => x.CloseAsync(closeStatus, statusDescription, cancellationToken), Times.Once);
    }

    [Fact]
    public async Task CloseOutputAsync_ShouldCallInnerWebSocketCloseOutputAsync()
    {
        // Arrange
        var closeStatus = WebSocketCloseStatus.EndpointUnavailable;
        var statusDescription = "Endpoint unavailable";
        var cancellationToken = CancellationToken.None;

        _mockWebSocket
            .Setup(x => x.CloseOutputAsync(closeStatus, statusDescription, cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.CloseOutputAsync(closeStatus, statusDescription, cancellationToken);

        // Assert
        _mockWebSocket.Verify(x => x.CloseOutputAsync(closeStatus, statusDescription, cancellationToken), Times.Once);
    }

    [Fact]
    public void Dispose_ShouldCallInnerWebSocketDispose()
    {
        // Arrange & Act
        _proxy.Dispose();

        // Assert
        _mockWebSocket.Verify(x => x.Dispose(), Times.Once);
    }

    [Fact]
    public async Task ReceiveAsync_ShouldCallInnerWebSocketReceiveAsync()
    {
        // Arrange
        var buffer = new ArraySegment<byte>(new byte[1024]);
        var cancellationToken = CancellationToken.None;
        var expectedResult = new WebSocketReceiveResult(100, WebSocketMessageType.Binary, true);

        _mockWebSocket
            .Setup(x => x.ReceiveAsync(buffer, cancellationToken))
            .ReturnsAsync(expectedResult);

        // Act
        var result = await _proxy.ReceiveAsync(buffer, cancellationToken);

        // Assert
        result.Should().Be(expectedResult);
        _mockWebSocket.Verify(x => x.ReceiveAsync(buffer, cancellationToken), Times.Once);
    }

    [Fact]
    public async Task SendAsync_ShouldCallInnerWebSocketSendAsync()
    {
        // Arrange
        var buffer = new ArraySegment<byte>(new byte[] { 1, 2, 3 });
        var messageType = WebSocketMessageType.Binary;
        var endOfMessage = true;
        var cancellationToken = CancellationToken.None;

        _mockWebSocket
            .Setup(x => x.SendAsync(buffer, messageType, endOfMessage, cancellationToken))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.SendAsync(buffer, messageType, endOfMessage, cancellationToken);

        // Assert
        _mockWebSocket.Verify(x => x.SendAsync(buffer, messageType, endOfMessage, cancellationToken), Times.Once);
    }

    [Theory]
    [InlineData(WebSocketMessageType.Text)]
    [InlineData(WebSocketMessageType.Binary)]
    [InlineData(WebSocketMessageType.Close)]
    public async Task SendAsync_WithDifferentMessageTypes_ShouldPassCorrectType(WebSocketMessageType messageType)
    {
        // Arrange
        var buffer = new ArraySegment<byte>(new byte[] { 1 });
        var cancellationToken = CancellationToken.None;

        _mockWebSocket
            .Setup(x => x.SendAsync(It.IsAny<ArraySegment<byte>>(), messageType, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _proxy.SendAsync(buffer, messageType, true, cancellationToken);

        // Assert
        _mockWebSocket.Verify(x => x.SendAsync(buffer, messageType, true, cancellationToken), Times.Once);
    }

    #endregion

    #region Integration-like Tests

    [Fact]
    public async Task FullCycle_ConnectSendReceiveClose_ShouldWork()
    {
        // Arrange
        var uri = new Uri("ws://localhost:5000");
        var sendBuffer = new ArraySegment<byte>(new byte[] { 1, 2, 3 });
        var receiveBuffer = new ArraySegment<byte>(new byte[1024]);
        var receiveResult = new WebSocketReceiveResult(3, WebSocketMessageType.Binary, true);

        _mockConnector.Setup(x => x.ConnectAsync(uri, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockWebSocket.Setup(x => x.State).Returns(WebSocketState.Open);
        _mockWebSocket.Setup(x => x.SendAsync(sendBuffer, WebSocketMessageType.Binary, true, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockWebSocket.Setup(x => x.ReceiveAsync(receiveBuffer, It.IsAny<CancellationToken>())).ReturnsAsync(receiveResult);
        _mockWebSocket.Setup(x => x.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // Act
        await _proxy.ConnectAsync(uri, CancellationToken.None);
        var state = _proxy.State;
        await _proxy.SendAsync(sendBuffer, WebSocketMessageType.Binary, true, CancellationToken.None);
        var result = await _proxy.ReceiveAsync(receiveBuffer, CancellationToken.None);
        await _proxy.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None);

        // Assert
        state.Should().Be(WebSocketState.Open);
        result.Count.Should().Be(3);
        result.MessageType.Should().Be(WebSocketMessageType.Binary);
    }

    #endregion
}
