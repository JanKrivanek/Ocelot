using FluentAssertions;
using Ocelot.LoadBalancer;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.LoadBalancer;

/// <summary>
/// Tests for <see cref="LeaseEventArgs"/>.
/// </summary>
public class LeaseEventArgsTests
{
    [Fact]
    public void Constructor_ShouldSetAllProperties()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort, 5);
        var service = new Service("testService", hostAndPort, "id1", "1.0", new List<string> { "tag1" });
        var serviceIndex = 2;

        // Act
        var args = new LeaseEventArgs(lease, service, serviceIndex);

        // Assert
        args.Lease.Should().Be(lease);
        args.Service.Should().Be(service);
        args.ServiceIndex.Should().Be(serviceIndex);
    }

    [Fact]
    public void Constructor_WithZeroIndex_ShouldWork()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort);
        var service = new Service("testService", hostAndPort, "id1", "1.0", new List<string>());

        // Act
        var args = new LeaseEventArgs(lease, service, 0);

        // Assert
        args.ServiceIndex.Should().Be(0);
    }

    [Fact]
    public void Constructor_WithNullService_ShouldWork()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort);

        // Act
        var args = new LeaseEventArgs(lease, null, 0);

        // Assert
        args.Service.Should().BeNull();
    }

    [Fact]
    public void Lease_Property_ShouldReturnCorrectLease()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 9090);
        var lease = new Lease(hostAndPort, 10);
        var service = new Service("svc", hostAndPort, "id", "v", new List<string>());
        var args = new LeaseEventArgs(lease, service, 1);

        // Act
        var result = args.Lease;

        // Assert
        result.HostAndPort.Should().Be(hostAndPort);
        result.Connections.Should().Be(10);
    }

    [Fact]
    public void Service_Property_ShouldReturnCorrectService()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort);
        var service = new Service("myService", hostAndPort, "serviceId", "2.0", new List<string> { "api", "v2" });
        var args = new LeaseEventArgs(lease, service, 0);

        // Act
        var result = args.Service;

        // Assert
        result.Name.Should().Be("myService");
        result.Id.Should().Be("serviceId");
        result.Version.Should().Be("2.0");
    }

    [Fact]
    public void ServiceIndex_Property_ShouldReturnCorrectIndex()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort);
        var service = new Service("svc", hostAndPort, "id", "v", new List<string>());
        var args = new LeaseEventArgs(lease, service, 42);

        // Act
        var result = args.ServiceIndex;

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void LeaseEventArgs_InheritsFromEventArgs()
    {
        // Arrange & Act
        var args = new LeaseEventArgs(new Lease(), null, 0);

        // Assert
        args.Should().BeAssignableTo<EventArgs>();
    }

    [Fact]
    public void Constructor_WithNegativeIndex_ShouldWork()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var lease = new Lease(hostAndPort);
        var service = new Service("svc", hostAndPort, "id", "v", new List<string>());

        // Act - negative index could indicate error condition
        var args = new LeaseEventArgs(lease, service, -1);

        // Assert
        args.ServiceIndex.Should().Be(-1);
    }
}
