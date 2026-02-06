using FluentAssertions;
using Moq;
using Ocelot.WebSockets;
using System.Net;
using System.Net.Security;
using System.Net.WebSockets;
using System.Security.Cryptography.X509Certificates;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

/// <summary>
/// Tests for <see cref="ClientWebSocketOptionsProxy"/>.
/// Note: ClientWebSocketOptions is a sealed class that wraps the real .NET ClientWebSocketOptions.
/// Many of the methods/properties require an actual ClientWebSocket instance and cannot be fully
/// unit tested without making real network connections. These tests cover what can be tested.
/// </summary>
public class ClientWebSocketOptionsProxyTests
{
    private ClientWebSocket _clientWebSocket;
    private ClientWebSocketOptionsProxy _proxy;

    public ClientWebSocketOptionsProxyTests()
    {
        _clientWebSocket = new ClientWebSocket();
        _proxy = new ClientWebSocketOptionsProxy(_clientWebSocket.Options);
    }

    [Fact]
    public void HttpVersion_Get_ReturnsDefaultVersion()
    {
        // Act
        var version = _proxy.HttpVersion;

        // Assert
        version.Should().NotBeNull();
    }

    [Fact]
    public void HttpVersion_Set_SetsVersion()
    {
        // Arrange
        var newVersion = new Version(2, 0);

        // Act
        _proxy.HttpVersion = newVersion;

        // Assert
        _proxy.HttpVersion.Should().Be(newVersion);
    }

    [Fact]
    public void HttpVersionPolicy_Get_ReturnsDefaultPolicy()
    {
        // Act
        var policy = _proxy.HttpVersionPolicy;

        // Assert
        policy.Should().Be(HttpVersionPolicy.RequestVersionOrLower);
    }

    [Fact]
    public void HttpVersionPolicy_Set_SetsPolicy()
    {
        // Arrange
        var newPolicy = HttpVersionPolicy.RequestVersionExact;

        // Act
        _proxy.HttpVersionPolicy = newPolicy;

        // Assert
        _proxy.HttpVersionPolicy.Should().Be(newPolicy);
    }

    [Fact]
    public void UseDefaultCredentials_Get_ReturnsFalseByDefault()
    {
        // Act
        var result = _proxy.UseDefaultCredentials;

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void UseDefaultCredentials_Set_SetsValue()
    {
        // Act
        _proxy.UseDefaultCredentials = true;

        // Assert
        _proxy.UseDefaultCredentials.Should().BeTrue();
    }

    [Fact]
    public void Credentials_GetSet_Works()
    {
        // Arrange
        var credentials = new NetworkCredential("user", "pass");

        // Act
        _proxy.Credentials = credentials;
        var result = _proxy.Credentials;

        // Assert
        result.Should().BeSameAs(credentials);
    }

    [Fact]
    public void Proxy_GetSet_Works()
    {
        // Arrange
        var mockProxy = new Mock<IWebProxy>();

        // Act
        _proxy.Proxy = mockProxy.Object;
        var result = _proxy.Proxy;

        // Assert
        result.Should().BeSameAs(mockProxy.Object);
    }

    [Fact]
    public void ClientCertificates_Get_ReturnsCollection()
    {
        // Act
        var result = _proxy.ClientCertificates;

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void RemoteCertificateValidationCallback_GetSet_Works()
    {
        // Arrange
        RemoteCertificateValidationCallback callback = (sender, cert, chain, errors) => true;

        // Act
        _proxy.RemoteCertificateValidationCallback = callback;
        var result = _proxy.RemoteCertificateValidationCallback;

        // Assert
        result.Should().BeSameAs(callback);
    }

    [Fact]
    public void Cookies_GetSet_Works()
    {
        // Arrange
        var cookies = new CookieContainer();

        // Act
        _proxy.Cookies = cookies;
        var result = _proxy.Cookies;

        // Assert
        result.Should().BeSameAs(cookies);
    }

    [Fact]
    public void KeepAliveInterval_GetSet_Works()
    {
        // Arrange
        var interval = TimeSpan.FromSeconds(30);

        // Act
        _proxy.KeepAliveInterval = interval;
        var result = _proxy.KeepAliveInterval;

        // Assert
        result.Should().Be(interval);
    }

    [Fact]
    public void DangerousDeflateOptions_GetSet_Works()
    {
        // Arrange
        var options = new WebSocketDeflateOptions();

        // Act
        _proxy.DangerousDeflateOptions = options;
        var result = _proxy.DangerousDeflateOptions;

        // Assert
        result.Should().BeSameAs(options);
    }

    [Fact]
    public void CollectHttpResponseDetails_GetSet_Works()
    {
        // Act
        _proxy.CollectHttpResponseDetails = true;
        var result = _proxy.CollectHttpResponseDetails;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void AddSubProtocol_AddsProtocol()
    {
        // This test verifies the method doesn't throw
        // Arrange
        var protocol = "graphql-ws";

        // Act & Assert
        _proxy.Invoking(p => p.AddSubProtocol(protocol))
            .Should().NotThrow();
    }

    [Fact]
    public void SetBuffer_WithTwoParameters_DoesNotThrow()
    {
        // Act & Assert
        _proxy.Invoking(p => p.SetBuffer(4096, 4096))
            .Should().NotThrow();
    }

    [Fact]
    public void SetBuffer_WithThreeParameters_DoesNotThrow()
    {
        // Arrange
        var buffer = new ArraySegment<byte>(new byte[8192]);

        // Act & Assert
        _proxy.Invoking(p => p.SetBuffer(4096, 4096, buffer))
            .Should().NotThrow();
    }

    [Fact]
    public void SetRequestHeader_SetsHeader()
    {
        // Act & Assert
        _proxy.Invoking(p => p.SetRequestHeader("X-Custom-Header", "custom-value"))
            .Should().NotThrow();
    }

    [Fact]
    public void Proxy_ImplementsIClientWebSocketOptions()
    {
        // Assert
        _proxy.Should().BeAssignableTo<IClientWebSocketOptions>();
    }

}
