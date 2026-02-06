using FluentAssertions;
using Ocelot.LoadBalancer;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer;

/// <summary>
/// Tests for <see cref="StickySession"/>.
/// </summary>
public class StickySessionTests
{
    [Fact]
    public void Constructor_ShouldSetAllProperties()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var expiry = DateTime.UtcNow.AddMinutes(20);
        var key = "session-key";

        // Act
        var stickySession = new StickySession(hostAndPort, expiry, key);

        // Assert
        stickySession.HostAndPort.Should().Be(hostAndPort);
        stickySession.Expiry.Should().Be(expiry);
        stickySession.Key.Should().Be(key);
    }

    [Fact]
    public void HostAndPort_Property_ShouldReturnCorrectValue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("api.example.com", 443, "https");
        var session = new StickySession(hostAndPort, DateTime.UtcNow, "key1");

        // Act
        var result = session.HostAndPort;

        // Assert
        result.DownstreamHost.Should().Be("api.example.com");
        result.DownstreamPort.Should().Be(443);
        result.Scheme.Should().Be("https");
    }

    [Fact]
    public void Expiry_Property_ShouldReturnCorrectValue()
    {
        // Arrange
        var expiry = new DateTime(2024, 12, 31, 23, 59, 59, DateTimeKind.Utc);
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), expiry, "key");

        // Act
        var result = session.Expiry;

        // Assert
        result.Should().Be(expiry);
    }

    [Fact]
    public void Key_Property_ShouldReturnCorrectValue()
    {
        // Arrange
        var key = "service:cookie123";
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), DateTime.UtcNow, key);

        // Act
        var result = session.Key;

        // Assert
        result.Should().Be(key);
    }

    [Fact]
    public void Constructor_WithNullHostAndPort_ShouldWork()
    {
        // Arrange & Act
        var session = new StickySession(null, DateTime.UtcNow, "key");

        // Assert
        session.HostAndPort.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullKey_ShouldWork()
    {
        // Arrange & Act
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), DateTime.UtcNow, null);

        // Assert
        session.Key.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyKey_ShouldWork()
    {
        // Arrange & Act
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), DateTime.UtcNow, string.Empty);

        // Assert
        session.Key.Should().BeEmpty();
    }

    [Fact]
    public void Expiry_InThePast_ShouldStillBeStored()
    {
        // Arrange
        var pastExpiry = DateTime.UtcNow.AddMinutes(-10);

        // Act
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), pastExpiry, "key");

        // Assert
        session.Expiry.Should().Be(pastExpiry);
    }

    [Fact]
    public void Expiry_InTheFuture_ShouldBeStored()
    {
        // Arrange
        var futureExpiry = DateTime.UtcNow.AddHours(1);

        // Act
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), futureExpiry, "key");

        // Assert
        session.Expiry.Should().Be(futureExpiry);
    }

    [Fact]
    public void Constructor_WithComplexKey_ShouldPreserveKey()
    {
        // Arrange
        var complexKey = "service-name:session-id:user-123:abc-def-ghi";

        // Act
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), DateTime.UtcNow, complexKey);

        // Assert
        session.Key.Should().Be(complexKey);
    }

    [Fact]
    public void MultipleSessions_WithSameHostAndPort_ShouldBeIndependent()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var expiry1 = DateTime.UtcNow.AddMinutes(10);
        var expiry2 = DateTime.UtcNow.AddMinutes(20);

        // Act
        var session1 = new StickySession(hostAndPort, expiry1, "key1");
        var session2 = new StickySession(hostAndPort, expiry2, "key2");

        // Assert
        session1.Key.Should().NotBe(session2.Key);
        session1.Expiry.Should().NotBe(session2.Expiry);
        session1.HostAndPort.Should().Be(session2.HostAndPort);
    }

    [Fact]
    public void Constructor_WithMinDateTimeValue_ShouldWork()
    {
        // Arrange & Act
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), DateTime.MinValue, "key");

        // Assert
        session.Expiry.Should().Be(DateTime.MinValue);
    }

    [Fact]
    public void Constructor_WithMaxDateTimeValue_ShouldWork()
    {
        // Arrange & Act
        var session = new StickySession(new ServiceHostAndPort("localhost", 8080), DateTime.MaxValue, "key");

        // Assert
        session.Expiry.Should().Be(DateTime.MaxValue);
    }
}
