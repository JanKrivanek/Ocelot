using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalRateLimitingTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalRateLimiting();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void ShouldInheritFromFileRateLimitRule()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimiting();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitRule>();
    }

    [Fact]
    public void ByHeader_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimiting();

        // Assert
        sut.ByHeader.Should().BeNull();
    }

    [Fact]
    public void ByHeader_ShouldStoreAndRetrieveArrayValue()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();
        var byHeaderArray = new[]
        {
            new FileGlobalRateLimitByHeaderRule { Limit = 100 },
            new FileGlobalRateLimitByHeaderRule { Limit = 200 }
        };

        // Act
        sut.ByHeader = byHeaderArray;

        // Assert
        sut.ByHeader.Should().HaveCount(2);
        sut.ByHeader[0].Limit.Should().Be(100);
        sut.ByHeader[1].Limit.Should().Be(200);
    }

    [Fact]
    public void ByMethod_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimiting();

        // Assert
        sut.ByMethod.Should().BeNull();
    }

    [Fact]
    public void ByMethod_ShouldStoreAndRetrieveArrayValue()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();
        var byMethodArray = new[]
        {
            new FileGlobalRateLimit { Name = "GetLimit", Methods = new HashSet<string> { "GET" } },
            new FileGlobalRateLimit { Name = "PostLimit", Methods = new HashSet<string> { "POST" } }
        };

        // Act
        sut.ByMethod = byMethodArray;

        // Assert
        sut.ByMethod.Should().HaveCount(2);
        sut.ByMethod[0].Name.Should().Be("GetLimit");
        sut.ByMethod[1].Name.Should().Be("PostLimit");
    }

    [Fact]
    public void ByIP_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimiting();

        // Assert
        sut.ByIP.Should().BeNull();
    }

    [Fact]
    public void ByIP_ShouldStoreAndRetrieveArrayValue()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();
        var byIPArray = new[]
        {
            new FileGlobalRateLimitByIpRule { Limit = 500 },
            new FileGlobalRateLimitByIpRule { Limit = 1000 }
        };

        // Act
        sut.ByIP = byIPArray;

        // Assert
        sut.ByIP.Should().HaveCount(2);
        sut.ByIP[0].Limit.Should().Be(500);
        sut.ByIP[1].Limit.Should().Be(1000);
    }

    [Fact]
    public void ByAspNet_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimiting();

        // Assert
        sut.ByAspNet.Should().BeNull();
    }

    [Fact]
    public void ByAspNet_ShouldStoreAndRetrieveArrayValue()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();
        var byAspNetArray = new[]
        {
            new FileGlobalRateLimitByAspNetRule { Policy = "fixed-window" },
            new FileGlobalRateLimitByAspNetRule { Policy = "sliding-window" }
        };

        // Act
        sut.ByAspNet = byAspNetArray;

        // Assert
        sut.ByAspNet.Should().HaveCount(2);
        sut.ByAspNet[0].Policy.Should().Be("fixed-window");
        sut.ByAspNet[1].Policy.Should().Be("sliding-window");
    }

    [Fact]
    public void Metadata_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimiting();

        // Assert
        sut.Metadata.Should().BeNull();
    }

    [Fact]
    public void Metadata_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();

        // Act
        sut.Metadata = new Dictionary<string, string>
        {
            { "key1", "value1" },
            { "key2", "value2" }
        };

        // Assert
        sut.Metadata.Should().HaveCount(2);
        sut.Metadata.Should().ContainKey("key1");
    }

    [Fact]
    public void ShouldInheritEnableRateLimitingProperty()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();

        // Act
        sut.EnableRateLimiting = true;

        // Assert
        sut.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritLimitProperty()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();

        // Act
        sut.Limit = 10000;

        // Assert
        sut.Limit.Should().Be(10000);
    }

    [Fact]
    public void ShouldInheritPeriodProperty()
    {
        // Arrange
        var sut = new FileGlobalRateLimiting();

        // Act
        sut.Period = "1d";

        // Assert
        sut.Period.Should().Be("1d");
    }
}
