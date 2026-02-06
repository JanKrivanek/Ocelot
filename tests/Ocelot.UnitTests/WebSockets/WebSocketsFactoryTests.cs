using FluentAssertions;
using Moq;
using Ocelot.WebSockets;
using System.Net.WebSockets;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

/// <summary>
/// Tests for <see cref="WebSocketsFactory"/>.
/// </summary>
public class WebSocketsFactoryTests
{
    private readonly WebSocketsFactory _factory;

    public WebSocketsFactoryTests()
    {
        _factory = new WebSocketsFactory();
    }

    [Fact]
    public void CreateClient_ReturnsIClientWebSocket()
    {
        // Act
        var client = _factory.CreateClient();

        // Assert
        client.Should().NotBeNull();
        client.Should().BeAssignableTo<IClientWebSocket>();
    }

    [Fact]
    public void CreateClient_ReturnsClientWithOptions()
    {
        // Act
        var client = _factory.CreateClient();

        // Assert
        client.Options.Should().NotBeNull();
    }

    [Fact]
    public void CreateClient_CalledMultipleTimes_ReturnsNewInstancesEachTime()
    {
        // Act
        var client1 = _factory.CreateClient();
        var client2 = _factory.CreateClient();

        // Assert
        client1.Should().NotBeSameAs(client2);
    }

    [Fact]
    public void CreateClient_ReturnsClientWebSocketProxy()
    {
        // Act
        var client = _factory.CreateClient();

        // Assert
        client.Should().BeOfType<ClientWebSocketProxy>();
    }

    [Fact]
    public void CreateClient_ReturnsClientThatCanConvertToWebSocket()
    {
        // Act
        var client = _factory.CreateClient();
        var webSocket = client.ToWebSocket();

        // Assert
        webSocket.Should().NotBeNull();
        webSocket.Should().BeAssignableTo<WebSocket>();
    }
}
