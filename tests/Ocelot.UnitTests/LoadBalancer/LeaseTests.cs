using FluentAssertions;
using Ocelot.LoadBalancer;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer;

/// <summary>
/// Tests for <see cref="Lease"/> struct.
/// </summary>
public class LeaseTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateNullLease()
    {
        // Act
        var lease = new Lease();

        // Assert
        lease.HostAndPort.Should().BeNull();
        lease.Connections.Should().Be(0);
    }

    [Fact]
    public void CopyConstructor_ShouldCopyValues()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var original = new Lease(hostAndPort, 5);

        // Act
        var copy = new Lease(original);

        // Assert
        copy.HostAndPort.Should().Be(hostAndPort);
        copy.Connections.Should().Be(5);
    }

    [Fact]
    public void ConstructorWithHostAndPort_ShouldSetHostAndPortAndZeroConnections()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        var lease = new Lease(hostAndPort);

        // Assert
        lease.HostAndPort.Should().Be(hostAndPort);
        lease.Connections.Should().Be(0);
    }

    [Fact]
    public void ConstructorWithHostAndPortAndConnections_ShouldSetBothValues()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        var lease = new Lease(hostAndPort, 10);

        // Assert
        lease.HostAndPort.Should().Be(hostAndPort);
        lease.Connections.Should().Be(10);
    }

    [Fact]
    public void Null_ShouldReturnDefaultLease()
    {
        // Act
        var nullLease = Lease.Null;

        // Assert
        nullLease.HostAndPort.Should().BeNull();
        nullLease.Connections.Should().Be(0);
    }

    [Fact]
    public void Connections_ShouldBeMutable()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 0);

        // Act
        lease.Connections = 5;

        // Assert
        lease.Connections.Should().Be(5);
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 3);

        // Act
        var result = lease.ToString();

        // Assert
        result.Should().Contain("3");
        result.Should().Contain("localhost");
    }

    [Fact]
    public void GetHashCode_ShouldReturnHostAndPortHashCode()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 5);

        // Act
        var hashCode = lease.GetHashCode();

        // Assert
        hashCode.Should().Be(hostAndPort.GetHashCode());
    }

    [Fact]
    public void Equals_WithSameHostAndPort_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease1 = new Lease(hostAndPort, 1);
        var lease2 = new Lease(hostAndPort, 5);

        // Act
        var result = lease1.Equals(lease2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentHostAndPort_ShouldReturnFalse()
    {
        // Arrange
        var lease1 = new Lease(new ServiceHostAndPort("localhost", 8080), 1);
        var lease2 = new Lease(new ServiceHostAndPort("localhost", 9090), 1);

        // Act
        var result = lease1.Equals(lease2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EqualsObject_WithLeaseObject_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease1 = new Lease(hostAndPort, 1);
        object lease2 = new Lease(hostAndPort, 5);

        // Act
        var result = lease1.Equals(lease2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void EqualsObject_WithNonLeaseObject_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 1);
        object other = "not a lease";

        // Act
        var result = lease.Equals(other);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EqualsObject_WithNull_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 1);

        // Act
        var result = lease.Equals(null);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void OperatorEquality_WithSameLease_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease1 = new Lease(hostAndPort, 1);
        var lease2 = new Lease(hostAndPort, 10);

        // Act
        var result = lease1 == lease2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OperatorInequality_WithDifferentLease_ShouldReturnTrue()
    {
        // Arrange
        var lease1 = new Lease(new ServiceHostAndPort("localhost", 8080), 1);
        var lease2 = new Lease(new ServiceHostAndPort("localhost", 9090), 1);

        // Act
        var result = lease1 != lease2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OperatorEquality_ServiceHostAndPortAndLease_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 5);

        // Act
        var result = hostAndPort == lease;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OperatorInequality_ServiceHostAndPortAndLease_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(new ServiceHostAndPort("localhost", 9090), 5);

        // Act
        var result = hostAndPort != lease;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OperatorEquality_LeaseAndServiceHostAndPort_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 5);

        // Act
        var result = lease == hostAndPort;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void OperatorInequality_LeaseAndServiceHostAndPort_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 9090);
        var lease = new Lease(new ServiceHostAndPort("localhost", 8080), 5);

        // Act
        var result = lease != hostAndPort;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ConnectionsIncrement_ShouldIncrease()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 0);

        // Act
        lease.Connections++;

        // Assert
        lease.Connections.Should().Be(1);
    }

    [Fact]
    public void ConnectionsDecrement_ShouldDecrease()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 5);

        // Act
        lease.Connections--;

        // Assert
        lease.Connections.Should().Be(4);
    }
}
