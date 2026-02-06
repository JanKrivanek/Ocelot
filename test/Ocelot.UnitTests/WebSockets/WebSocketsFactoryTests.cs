using FluentAssertions;
using Ocelot.WebSockets;
using System.Net.WebSockets;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

public class WebSocketsFactoryTests
{
    private readonly WebSocketsFactory _factory;

    public WebSocketsFactoryTests()
    {
        _factory = new WebSocketsFactory();
    }

    #region CreateClient Tests

    [Fact]
    public void CreateClient_ShouldReturnClientWebSocketProxy()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        client.Should().NotBeNull();
        client.Should().BeOfType<ClientWebSocketProxy>();
    }

    [Fact]
    public void CreateClient_ShouldReturnNewInstanceEachCall()
    {
        // Arrange & Act
        var client1 = _factory.CreateClient();
        var client2 = _factory.CreateClient();

        // Assert
        client1.Should().NotBeSameAs(client2);
    }

    [Fact]
    public void CreateClient_ReturnedClient_ShouldBeInNoneState()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        // ClientWebSocket starts in None state before connecting
        client.State.Should().Be(WebSocketState.None);
    }

    [Fact]
    public void CreateClient_ReturnedClient_ShouldHaveOptions()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        client.Options.Should().NotBeNull();
    }

    [Fact]
    public void CreateClient_ReturnedClient_ShouldImplementIClientWebSocket()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        client.Should().BeAssignableTo<IClientWebSocket>();
    }

    [Fact]
    public void CreateClient_ReturnedClient_ShouldImplementIClientWebSocketConnector()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        client.Should().BeAssignableTo<IClientWebSocketConnector>();
    }

    [Fact]
    public void CreateClient_MultipleCalls_ShouldReturnDistinctInstances()
    {
        // Arrange
        var instances = new List<IClientWebSocket>();

        // Act
        for (int i = 0; i < 10; i++)
        {
            instances.Add(_factory.CreateClient());
        }

        // Assert
        instances.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void CreateClient_ReturnedClient_CanAccessToWebSocket()
    {
        // Arrange & Act
        var client = _factory.CreateClient();
        var webSocket = client.ToWebSocket();

        // Assert
        webSocket.Should().NotBeNull();
        webSocket.Should().BeOfType<ClientWebSocket>();
    }

    [Fact]
    public void CreateClient_ReturnedClientOptions_ShouldBeClientWebSocketOptionsProxy()
    {
        // Arrange & Act
        var client = _factory.CreateClient();
        var options = client.Options;

        // Assert
        options.Should().NotBeNull();
        options.Should().BeOfType<ClientWebSocketOptionsProxy>();
    }

    [Fact]
    public void CreateClient_ShouldNotThrowException()
    {
        // Arrange & Act
        var act = () => _factory.CreateClient();

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void CreateClient_ReturnedClient_CloseStatusShouldBeNull()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        client.CloseStatus.Should().BeNull();
    }

    [Fact]
    public void CreateClient_ReturnedClient_CloseStatusDescriptionShouldBeNull()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        client.CloseStatusDescription.Should().BeNull();
    }

    [Fact]
    public void CreateClient_ReturnedClient_SubProtocolShouldBeNull()
    {
        // Arrange & Act
        var client = _factory.CreateClient();

        // Assert
        client.SubProtocol.Should().BeNull();
    }

    #endregion

    #region Factory Pattern Tests

    [Fact]
    public void Factory_ShouldImplementIWebSocketsFactory()
    {
        // Arrange & Act & Assert
        _factory.Should().BeAssignableTo<IWebSocketsFactory>();
    }

    [Fact]
    public void Factory_ShouldBeStateless()
    {
        // Arrange - creating factory and clients
        var factory1 = new WebSocketsFactory();
        var factory2 = new WebSocketsFactory();

        // Act
        var client1 = factory1.CreateClient();
        var client2 = factory2.CreateClient();

        // Assert - both factories should produce valid independent clients
        client1.Should().NotBeNull();
        client2.Should().NotBeNull();
        client1.Should().NotBeSameAs(client2);
    }

    #endregion
}
