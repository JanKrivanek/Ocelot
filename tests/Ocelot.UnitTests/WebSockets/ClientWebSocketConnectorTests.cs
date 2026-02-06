using FluentAssertions;
using Ocelot.WebSockets;
using System.Net.WebSockets;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

/// <summary>
/// Tests for <see cref="ClientWebSocketConnector"/>.
/// Note: Some methods require actual WebSocket connections which cannot be unit tested.
/// </summary>
public class ClientWebSocketConnectorTests
{
    [Fact]
    public void Constructor_WithClientWebSocket_CreatesConnector()
    {
        // Arrange
        using var clientWebSocket = new ClientWebSocket();

        // Act
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Assert
        connector.Should().NotBeNull();
    }

    [Fact]
    public void ToWebSocket_ReturnsClientWebSocket()
    {
        // Arrange
        using var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var webSocket = connector.ToWebSocket();

        // Assert
        webSocket.Should().BeSameAs(clientWebSocket);
    }

    [Fact]
    public void Options_ReturnsClientWebSocketOptionsProxy()
    {
        // Arrange
        using var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var options = connector.Options;

        // Assert
        options.Should().NotBeNull();
        options.Should().BeAssignableTo<IClientWebSocketOptions>();
    }

    [Fact]
    public void Options_CalledMultipleTimes_ReturnsSameInstance()
    {
        // Arrange
        using var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Act
        var options1 = connector.Options;
        var options2 = connector.Options;

        // Assert
        options1.Should().BeSameAs(options2);
    }

    [Fact]
    public void Connector_ImplementsIClientWebSocketConnector()
    {
        // Arrange
        using var clientWebSocket = new ClientWebSocket();
        var connector = new ClientWebSocketConnector(clientWebSocket);

        // Assert
        connector.Should().BeAssignableTo<IClientWebSocketConnector>();
    }

    // Note: ConnectAsync cannot be tested without making actual network connections
    // In a real scenario, you would use integration tests for that functionality
}
