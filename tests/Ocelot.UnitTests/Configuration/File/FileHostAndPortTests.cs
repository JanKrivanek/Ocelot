using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileHostAndPortTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileHostAndPort();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetHostToNull()
    {
        // Act
        var sut = new FileHostAndPort();

        // Assert
        sut.Host.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetPortToZero()
    {
        // Act
        var sut = new FileHostAndPort();

        // Assert
        sut.Port.Should().Be(0);
    }

    [Fact]
    public void ParameterizedConstructor_ShouldSetHostAndPort()
    {
        // Act
        var sut = new FileHostAndPort("localhost", 5000);

        // Assert
        sut.Host.Should().Be("localhost");
        sut.Port.Should().Be(5000);
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileHostAndPort("example.com", 8080);

        // Act
        var copy = new FileHostAndPort(original);

        // Assert
        copy.Host.Should().Be("example.com");
        copy.Port.Should().Be(8080);
    }

    [Fact]
    public void CopyConstructor_ShouldCopyNullHost()
    {
        // Arrange
        var original = new FileHostAndPort { Host = null, Port = 80 };

        // Act
        var copy = new FileHostAndPort(original);

        // Assert
        copy.Host.Should().BeNull();
        copy.Port.Should().Be(80);
    }

    [Fact]
    public void Host_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHostAndPort();

        // Act
        sut.Host = "api.example.com";

        // Assert
        sut.Host.Should().Be("api.example.com");
    }

    [Fact]
    public void Host_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileHostAndPort { Host = "test" };

        // Act
        sut.Host = null;

        // Assert
        sut.Host.Should().BeNull();
    }

    [Fact]
    public void Host_ShouldSupportEmptyString()
    {
        // Arrange
        var sut = new FileHostAndPort();

        // Act
        sut.Host = string.Empty;

        // Assert
        sut.Host.Should().BeEmpty();
    }

    [Fact]
    public void Host_ShouldSupportIPv4Address()
    {
        // Arrange
        var sut = new FileHostAndPort();

        // Act
        sut.Host = "192.168.1.100";

        // Assert
        sut.Host.Should().Be("192.168.1.100");
    }

    [Fact]
    public void Host_ShouldSupportIPv6Address()
    {
        // Arrange
        var sut = new FileHostAndPort();

        // Act
        sut.Host = "::1";

        // Assert
        sut.Host.Should().Be("::1");
    }

    [Fact]
    public void Port_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHostAndPort();

        // Act
        sut.Port = 443;

        // Assert
        sut.Port.Should().Be(443);
    }

    [Fact]
    public void Port_ShouldSupportZero()
    {
        // Arrange
        var sut = new FileHostAndPort();

        // Act
        sut.Port = 0;

        // Assert
        sut.Port.Should().Be(0);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(443)]
    [InlineData(8080)]
    [InlineData(5000)]
    [InlineData(65535)]
    public void Port_ShouldSupportCommonPorts(int port)
    {
        // Arrange
        var sut = new FileHostAndPort();

        // Act
        sut.Port = port;

        // Assert
        sut.Port.Should().Be(port);
    }

    [Fact]
    public void ToString_ShouldReturnHostColonPort()
    {
        // Arrange
        var sut = new FileHostAndPort("localhost", 5000);

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be("localhost:5000");
    }

    [Fact]
    public void ToString_ShouldHandleNullHost()
    {
        // Arrange
        var sut = new FileHostAndPort { Host = null, Port = 80 };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be(":80");
    }

    [Fact]
    public void ToString_ShouldHandleEmptyHost()
    {
        // Arrange
        var sut = new FileHostAndPort { Host = string.Empty, Port = 443 };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be(":443");
    }

    [Fact]
    public void ToString_ShouldHandleZeroPort()
    {
        // Arrange
        var sut = new FileHostAndPort { Host = "example.com", Port = 0 };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be("example.com:0");
    }

    [Theory]
    [InlineData("localhost", 5000, "localhost:5000")]
    [InlineData("api.example.com", 8080, "api.example.com:8080")]
    [InlineData("192.168.1.1", 80, "192.168.1.1:80")]
    [InlineData("::1", 443, "::1:443")]
    public void ToString_ShouldFormatCorrectly(string host, int port, string expected)
    {
        // Arrange
        var sut = new FileHostAndPort(host, port);

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be(expected);
    }
}
