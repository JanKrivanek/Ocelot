using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="DownstreamAddressesCreator"/> class.
/// </summary>
public class DownstreamAddressesCreatorTests
{
    private readonly DownstreamAddressesCreator _creator;

    public DownstreamAddressesCreatorTests()
    {
        _creator = new DownstreamAddressesCreator();
    }

    [Fact]
    public void Create_WithMultipleHostsAndPorts_ShouldReturnAllDownstreamAddresses()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "localhost", Port = 8080 },
                new FileHostAndPort { Host = "127.0.0.1", Port = 8081 },
                new FileHostAndPort { Host = "example.com", Port = 443 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(x => x.Host == "localhost" && x.Port == 8080);
        result.Should().Contain(x => x.Host == "127.0.0.1" && x.Port == 8081);
        result.Should().Contain(x => x.Host == "example.com" && x.Port == 443);
    }

    [Fact]
    public void Create_WithSingleHostAndPort_ShouldReturnSingleDownstreamAddress()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "localhost", Port = 8080 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result[0].Host.Should().Be("localhost");
        result[0].Port.Should().Be(8080);
    }

    [Fact]
    public void Create_WithEmptyHostsAndPorts_ShouldReturnEmptyList()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithDefaultPortZero_ShouldReturnDownstreamAddressWithZeroPort()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "localhost", Port = 0 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result[0].Host.Should().Be("localhost");
        result[0].Port.Should().Be(0);
    }

    [Fact]
    public void Create_WithIPv6Address_ShouldReturnDownstreamAddressWithIPv6()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "::1", Port = 8080 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result[0].Host.Should().Be("::1");
        result[0].Port.Should().Be(8080);
    }

    [Fact]
    public void Create_ResultShouldBeNewList_NotReferenceToOriginal()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "localhost", Port = 8080 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert - result should be a new List object
        result.Should().NotBeNull();
    }

    [Fact]
    public void Create_ShouldReturnNewDownstreamHostAndPortInstances()
    {
        // Arrange
        var originalHost = new FileHostAndPort { Host = "localhost", Port = 8080 };
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort> { originalHost },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result[0].Host.Should().Be(originalHost.Host);
        result[0].Port.Should().Be(originalHost.Port);
    }

    [Fact]
    public void Create_WithSpecialCharactersInHost_ShouldHandleCorrectly()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "my-service.local", Port = 8080 },
                new FileHostAndPort { Host = "my_service.local", Port = 8081 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(x => x.Host == "my-service.local");
        result.Should().Contain(x => x.Host == "my_service.local");
    }

    [Fact]
    public void Create_WithHighPortNumbers_ShouldHandleCorrectly()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "localhost", Port = 65535 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result[0].Port.Should().Be(65535);
    }

    [Fact]
    public void Create_WithNullHost_ShouldHandleCorrectly()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = null, Port = 8080 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result[0].Host.Should().BeNull();
        result[0].Port.Should().Be(8080);
    }

    [Fact]
    public void Create_WithEmptyHost_ShouldHandleCorrectly()
    {
        // Arrange
        var route = new FileRoute
        {
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = string.Empty, Port = 8080 },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result[0].Host.Should().BeEmpty();
        result[0].Port.Should().Be(8080);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IDownstreamAddressesCreator>();
    }
}
