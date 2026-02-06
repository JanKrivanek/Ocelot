using FluentAssertions;
using Moq;
using Ocelot.WebSockets;
using System.Net.WebSockets;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

public class ClientWebSocketConnectorTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidClientWebSocket_ShouldInitialize()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();

        // Act
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Assert
        connector.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullClientWebSocket_ShouldThrowNullReferenceException()
    {
        // Arrange & Act
        var act = () => new ClientWebSocketConnector(null);

        // Assert
        act.Should().Throw<NullReferenceException>();
    }

    #endregion

    #region ToWebSocket Tests

    [Fact]
    public void ToWebSocket_ShouldReturnTheClientWebSocket()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var result = connector.ToWebSocket();

        // Assert
        result.Should().Be(clientWebSocket);
    }

    [Fact]
    public void ToWebSocket_CalledMultipleTimes_ShouldReturnSameInstance()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var result1 = connector.ToWebSocket();
        var result2 = connector.ToWebSocket();

        // Assert
        result1.Should().BeSameAs(result2);
    }

    #endregion

    #region Options Tests

    [Fact]
    public void Options_ShouldReturnClientWebSocketOptionsProxy()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var options = connector.Options;

        // Assert
        options.Should().NotBeNull();
        options.Should().BeOfType<ClientWebSocketOptionsProxy>();
    }

    [Fact]
    public void Options_CalledMultipleTimes_ShouldReturnSameInstance()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var options1 = connector.Options;
        var options2 = connector.Options;

        // Assert
        options1.Should().BeSameAs(options2);
    }

    [Fact]
    public void Options_ShouldWrapClientWebSocketOptions()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var options = connector.Options;
        options.KeepAliveInterval = TimeSpan.FromSeconds(30);

        // Assert - changes should reflect in the underlying ClientWebSocket
        clientWebSocket.Options.KeepAliveInterval.Should().Be(TimeSpan.FromSeconds(30));
    }

    #endregion

    #region ConnectAsync Tests

    [Fact]
    public async Task ConnectAsync_WithValidUri_ShouldAttemptConnection()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);
        var uri = new Uri("ws://localhost:5000");

        // Act & Assert - This will fail because there's no server, but we're testing the method is called
        var act = async () => await connector.ConnectAsync(uri, CancellationToken.None);

        // This should throw because no server is listening
        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task ConnectAsync_WithCancellationToken_ShouldRespectCancellation()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);
        var uri = new Uri("ws://localhost:5000");
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var act = async () => await connector.ConnectAsync(uri, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void Connector_ShouldImplementIClientWebSocketConnector()
    {
        // Arrange
        var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Assert
        connector.Should().BeAssignableTo<IClientWebSocketConnector>();
    }

    #endregion
}
