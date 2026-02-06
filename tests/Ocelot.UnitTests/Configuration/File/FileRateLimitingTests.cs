using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileRateLimitingTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Arrange & Act
        var sut = new FileRateLimiting();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileRateLimitRule()
    {
        // Arrange & Act
        var sut = new FileRateLimiting();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitRule>();
    }

    [Fact]
    public void ByHeader_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileRateLimiting();

        // Assert
        sut.ByHeader.Should().BeNull();
    }

    [Fact]
    public void ByHeader_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimiting();
        var byHeader = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Limit = 100,
            Period = "1h"
        };

        // Act
        sut.ByHeader = byHeader;

        // Assert
        sut.ByHeader.Should().NotBeNull();
        sut.ByHeader.Limit.Should().Be(100);
    }

    [Fact]
    public void ByMethod_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileRateLimiting();

        // Assert
        sut.ByMethod.Should().BeNull();
    }

    [Fact]
    public void ByMethod_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimiting();
        var byMethod = new FileGlobalRateLimit
        {
            Name = "GetLimit",
            Pattern = "/api/*",
            Methods = new HashSet<string> { "GET" }
        };

        // Act
        sut.ByMethod = byMethod;

        // Assert
        sut.ByMethod.Should().NotBeNull();
        sut.ByMethod.Name.Should().Be("GetLimit");
    }

    [Fact]
    public void ByIP_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileRateLimiting();

        // Assert
        sut.ByIP.Should().BeNull();
    }

    [Fact]
    public void ByIP_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimiting();
        var byIP = new FileRateLimitByIpRule
        {
            EnableRateLimiting = true,
            Limit = 50,
            IPWhitelist = new List<string> { "192.168.1.1" }
        };

        // Act
        sut.ByIP = byIP;

        // Assert
        sut.ByIP.Should().NotBeNull();
        sut.ByIP.Limit.Should().Be(50);
    }

    [Fact]
    public void ByAspNet_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileRateLimiting();

        // Assert
        sut.ByAspNet.Should().BeNull();
    }

    [Fact]
    public void ByAspNet_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimiting();
        var byAspNet = new FileRateLimitByAspNetRule
        {
            Policy = "fixed-window"
        };

        // Act
        sut.ByAspNet = byAspNet;

        // Assert
        sut.ByAspNet.Should().NotBeNull();
        sut.ByAspNet.Policy.Should().Be("fixed-window");
    }

    [Fact]
    public void Metadata_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileRateLimiting();

        // Assert
        sut.Metadata.Should().BeNull();
    }

    [Fact]
    public void Metadata_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileRateLimiting();

        // Act
        sut.Metadata = new Dictionary<string, string>
        {
            { "key1", "value1" },
            { "key2", "value2" }
        };

        // Assert
        sut.Metadata.Should().HaveCount(2);
        sut.Metadata.Should().ContainKey("key1");
        sut.Metadata["key1"].Should().Be("value1");
    }

    [Fact]
    public void ShouldInheritEnableRateLimitingProperty()
    {
        // Arrange
        var sut = new FileRateLimiting();

        // Act
        sut.EnableRateLimiting = true;

        // Assert
        sut.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritLimitProperty()
    {
        // Arrange
        var sut = new FileRateLimiting();

        // Act
        sut.Limit = 500;

        // Assert
        sut.Limit.Should().Be(500);
    }

    [Fact]
    public void ShouldInheritPeriodProperty()
    {
        // Arrange
        var sut = new FileRateLimiting();

        // Act
        sut.Period = "1d";

        // Assert
        sut.Period.Should().Be("1d");
    }
}
