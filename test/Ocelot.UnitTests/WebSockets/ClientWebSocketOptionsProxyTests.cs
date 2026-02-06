using FluentAssertions;
using Ocelot.WebSockets;
using System.Net;
using System.Net.Security;
using System.Net.WebSockets;
using System.Security.Cryptography.X509Certificates;
using Xunit;

namespace Ocelot.UnitTests.WebSockets;

public class ClientWebSocketOptionsProxyTests
{
    private readonly ClientWebSocket _clientWebSocket;
    private readonly ClientWebSocketOptionsProxy _proxy;

    public ClientWebSocketOptionsProxyTests()
    {
        _clientWebSocket = new ClientWebSocket();
        _proxy = new ClientWebSocketOptionsProxy(_clientWebSocket.Options);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidOptions_ShouldInitialize()
    {
        // Arrange
        var options = new ClientWebSocket().Options;

        // Act
        var proxy = new ClientWebSocketOptionsProxy(options);

        // Assert
        proxy.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullOptions_ShouldThrowNullReferenceOnAccess()
    {
        // Arrange & Act
        var proxy = new ClientWebSocketOptionsProxy(null);

        // Assert
        var act = () => proxy.KeepAliveInterval;
        act.Should().Throw<NullReferenceException>();
    }

    #endregion

    #region HttpVersion Property Tests

    [Fact]
    public void HttpVersion_Get_ShouldReturnUnderlyingValue()
    {
        // Arrange & Act
        var version = _proxy.HttpVersion;

        // Assert
        version.Should().NotBeNull();
    }

    [Fact]
    public void HttpVersion_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        var newVersion = new Version(2, 0);

        // Act
        _proxy.HttpVersion = newVersion;

        // Assert
        _proxy.HttpVersion.Should().Be(newVersion);
        _clientWebSocket.Options.HttpVersion.Should().Be(newVersion);
    }

    #endregion

    #region HttpVersionPolicy Property Tests

    [Theory]
    [InlineData(HttpVersionPolicy.RequestVersionExact)]
    [InlineData(HttpVersionPolicy.RequestVersionOrHigher)]
    [InlineData(HttpVersionPolicy.RequestVersionOrLower)]
    public void HttpVersionPolicy_Set_ShouldUpdateUnderlyingValue(HttpVersionPolicy policy)
    {
        // Arrange & Act
        _proxy.HttpVersionPolicy = policy;

        // Assert
        _proxy.HttpVersionPolicy.Should().Be(policy);
        _clientWebSocket.Options.HttpVersionPolicy.Should().Be(policy);
    }

    #endregion

    #region UseDefaultCredentials Property Tests

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UseDefaultCredentials_Set_ShouldUpdateUnderlyingValue(bool value)
    {
        // Arrange & Act
        _proxy.UseDefaultCredentials = value;

        // Assert
        _proxy.UseDefaultCredentials.Should().Be(value);
        _clientWebSocket.Options.UseDefaultCredentials.Should().Be(value);
    }

    #endregion

    #region Credentials Property Tests

    [Fact]
    public void Credentials_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        var credentials = new NetworkCredential("user", "pass");

        // Act
        _proxy.Credentials = credentials;

        // Assert
        _proxy.Credentials.Should().Be(credentials);
        _clientWebSocket.Options.Credentials.Should().Be(credentials);
    }

    [Fact]
    public void Credentials_SetNull_ShouldUpdateUnderlyingValue()
    {
        // Arrange & Act
        _proxy.Credentials = null;

        // Assert
        _proxy.Credentials.Should().BeNull();
    }

    #endregion

    #region Proxy Property Tests

    [Fact]
    public void Proxy_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        var webProxy = new WebProxy("http://proxy.example.com:8080");

        // Act
        _proxy.Proxy = webProxy;

        // Assert
        _proxy.Proxy.Should().Be(webProxy);
        _clientWebSocket.Options.Proxy.Should().Be(webProxy);
    }

    #endregion

    #region ClientCertificates Property Tests

    [Fact]
    public void ClientCertificates_Get_ShouldReturnCollection()
    {
        // Arrange & Act
        var certs = _proxy.ClientCertificates;

        // Assert
        certs.Should().NotBeNull();
    }

    [Fact]
    public void ClientCertificates_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        var certs = new X509CertificateCollection();

        // Act
        _proxy.ClientCertificates = certs;

        // Assert
        _proxy.ClientCertificates.Should().BeSameAs(certs);
    }

    #endregion

    #region RemoteCertificateValidationCallback Property Tests

    [Fact]
    public void RemoteCertificateValidationCallback_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        RemoteCertificateValidationCallback callback = (sender, certificate, chain, errors) => true;

        // Act
        _proxy.RemoteCertificateValidationCallback = callback;

        // Assert
        _proxy.RemoteCertificateValidationCallback.Should().Be(callback);
        _clientWebSocket.Options.RemoteCertificateValidationCallback.Should().Be(callback);
    }

    [Fact]
    public void RemoteCertificateValidationCallback_SetNull_ShouldUpdateUnderlyingValue()
    {
        // Arrange & Act
        _proxy.RemoteCertificateValidationCallback = null;

        // Assert
        _proxy.RemoteCertificateValidationCallback.Should().BeNull();
    }

    #endregion

    #region Cookies Property Tests

    [Fact]
    public void Cookies_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        var container = new CookieContainer();
        container.Add(new Uri("http://localhost"), new Cookie("test", "value"));

        // Act
        _proxy.Cookies = container;

        // Assert
        _proxy.Cookies.Should().Be(container);
        _clientWebSocket.Options.Cookies.Should().Be(container);
    }

    #endregion

    #region KeepAliveInterval Property Tests

    [Fact]
    public void KeepAliveInterval_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        var interval = TimeSpan.FromSeconds(45);

        // Act
        _proxy.KeepAliveInterval = interval;

        // Assert
        _proxy.KeepAliveInterval.Should().Be(interval);
        _clientWebSocket.Options.KeepAliveInterval.Should().Be(interval);
    }

    [Fact]
    public void KeepAliveInterval_SetZero_ShouldUpdateUnderlyingValue()
    {
        // Arrange & Act
        _proxy.KeepAliveInterval = TimeSpan.Zero;

        // Assert
        _proxy.KeepAliveInterval.Should().Be(TimeSpan.Zero);
    }

    #endregion

    #region DangerousDeflateOptions Property Tests

    [Fact]
    public void DangerousDeflateOptions_Get_ShouldReturnUnderlyingValue()
    {
        // Arrange & Act
        var options = _proxy.DangerousDeflateOptions;

        // Assert - by default it's null
        options.Should().BeNull();
    }

    [Fact]
    public void DangerousDeflateOptions_Set_ShouldUpdateUnderlyingValue()
    {
        // Arrange
        var deflateOptions = new WebSocketDeflateOptions
        {
            ClientMaxWindowBits = 15,
            ServerMaxWindowBits = 15
        };

        // Act
        _proxy.DangerousDeflateOptions = deflateOptions;

        // Assert
        _proxy.DangerousDeflateOptions.Should().Be(deflateOptions);
        _clientWebSocket.Options.DangerousDeflateOptions.Should().Be(deflateOptions);
    }

    #endregion

    #region CollectHttpResponseDetails Property Tests

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CollectHttpResponseDetails_Set_ShouldUpdateUnderlyingValue(bool value)
    {
        // Arrange & Act
        _proxy.CollectHttpResponseDetails = value;

        // Assert
        _proxy.CollectHttpResponseDetails.Should().Be(value);
        _clientWebSocket.Options.CollectHttpResponseDetails.Should().Be(value);
    }

    #endregion

    #region AddSubProtocol Method Tests

    [Fact]
    public void AddSubProtocol_WithValidProtocol_ShouldAddToUnderlyingOptions()
    {
        // Arrange
        var protocol = "graphql-ws";

        // Act
        _proxy.AddSubProtocol(protocol);

        // Assert - Can't directly verify, but it shouldn't throw
        // The protocol will be used during handshake
    }

    [Fact]
    public void AddSubProtocol_WithMultipleProtocols_ShouldAddAll()
    {
        // Arrange & Act
        _proxy.AddSubProtocol("protocol1");
        _proxy.AddSubProtocol("protocol2");

        // Assert - shouldn't throw
    }

    [Fact]
    public void AddSubProtocol_WithNullProtocol_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => _proxy.AddSubProtocol(null);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddSubProtocol_WithEmptyProtocol_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => _proxy.AddSubProtocol(string.Empty);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    #endregion

    #region SetBuffer Method Tests

    [Fact]
    public void SetBuffer_WithValidSizes_ShouldNotThrow()
    {
        // Arrange & Act
        var act = () => _proxy.SetBuffer(4096, 4096);

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void SetBuffer_WithZeroReceiveSize_ShouldThrow()
    {
        // Arrange & Act
        var act = () => _proxy.SetBuffer(0, 4096);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void SetBuffer_WithZeroSendSize_ShouldThrow()
    {
        // Arrange & Act
        var act = () => _proxy.SetBuffer(4096, 0);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void SetBuffer_WithArraySegment_ShouldNotThrow()
    {
        // Arrange
        var buffer = new ArraySegment<byte>(new byte[8192]);

        // Act
        var act = () => _proxy.SetBuffer(4096, 4096, buffer);

        // Assert
        act.Should().NotThrow();
    }

    #endregion

    #region SetRequestHeader Method Tests

    [Fact]
    public void SetRequestHeader_WithValidHeader_ShouldNotThrow()
    {
        // Arrange & Act
        var act = () => _proxy.SetRequestHeader("X-Custom-Header", "test-value");

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void SetRequestHeader_WithMultipleHeaders_ShouldNotThrow()
    {
        // Arrange & Act
        _proxy.SetRequestHeader("X-Header-1", "value1");
        _proxy.SetRequestHeader("X-Header-2", "value2");

        // Assert - no exception should be thrown
    }

    [Fact]
    public void SetRequestHeader_WithNullHeaderName_ShouldThrowArgumentNullException()
    {
        // Arrange & Act
        var act = () => _proxy.SetRequestHeader(null, "value");

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void SetRequestHeader_WithEmptyHeaderName_ShouldThrowArgumentException()
    {
        // Arrange & Act
        var act = () => _proxy.SetRequestHeader(string.Empty, "value");

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SetRequestHeader_WithNullValue_ShouldNotThrow()
    {
        // Arrange & Act
        var act = () => _proxy.SetRequestHeader("X-Header", null);

        // Assert - null values are allowed to clear headers
        act.Should().NotThrow();
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void Proxy_ShouldImplementIClientWebSocketOptions()
    {
        // Assert
        _proxy.Should().BeAssignableTo<IClientWebSocketOptions>();
    }

    #endregion
}
