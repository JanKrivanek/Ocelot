using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalCacheOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalCacheOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileCacheOptions()
    {
        // Arrange & Act
        var sut = new FileGlobalCacheOptions();

        // Assert
        sut.Should().BeAssignableTo<FileCacheOptions>();
    }

    [Fact]
    public void DefaultConstructor_ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalCacheOptions();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyBaseClassProperties()
    {
        // Arrange
        var original = new FileCacheOptions
        {
            TtlSeconds = 300,
            Region = "MyRegion",
            Header = "X-Cache-Key",
            EnableContentHashing = true
        };

        // Act
        var sut = new FileGlobalCacheOptions(original);

        // Assert
        sut.TtlSeconds.Should().Be(original.TtlSeconds);
        sut.Region.Should().Be(original.Region);
        sut.Header.Should().Be(original.Header);
        sut.EnableContentHashing.Should().Be(original.EnableContentHashing);
    }

    [Fact]
    public void TtlConstructor_ShouldSetTtlSeconds()
    {
        // Act
        var sut = new FileGlobalCacheOptions(120);

        // Assert
        sut.TtlSeconds.Should().Be(120);
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalCacheOptions();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalCacheOptions();

        // Act
        sut.RouteKeys = new HashSet<string> { "route-1", "route-2" };

        // Assert
        sut.RouteKeys.Should().HaveCount(2);
        sut.RouteKeys.Should().Contain("route-1");
        sut.RouteKeys.Should().Contain("route-2");
    }

    [Fact]
    public void RouteKeys_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalCacheOptions();
        var keys = new HashSet<string> { "key1" };

        // Act
        sut.RouteKeys = keys;

        // Assert
        sut.RouteKeys.Should().BeSameAs(keys);
    }

    [Fact]
    public void IRouteGroup_RouteKeys_ShouldReturnCorrectValue()
    {
        // Arrange
        var sut = new FileGlobalCacheOptions
        {
            RouteKeys = new HashSet<string> { "cache-key" }
        };

        // Act
        IRouteGroup routeGroup = sut;

        // Assert
        routeGroup.RouteKeys.Should().Contain("cache-key");
    }

    [Fact]
    public void ShouldInheritTtlSecondsProperty()
    {
        // Arrange
        var sut = new FileGlobalCacheOptions();

        // Act
        sut.TtlSeconds = 600;

        // Assert
        sut.TtlSeconds.Should().Be(600);
    }

    [Fact]
    public void ShouldInheritRegionProperty()
    {
        // Arrange
        var sut = new FileGlobalCacheOptions();

        // Act
        sut.Region = "GlobalRegion";

        // Assert
        sut.Region.Should().Be("GlobalRegion");
    }

    [Fact]
    public void ShouldInheritHeaderProperty()
    {
        // Arrange
        var sut = new FileGlobalCacheOptions();

        // Act
        sut.Header = "X-Global-Cache";

        // Assert
        sut.Header.Should().Be("X-Global-Cache");
    }

    [Fact]
    public void ShouldInheritEnableContentHashingProperty()
    {
        // Arrange
        var sut = new FileGlobalCacheOptions();

        // Act
        sut.EnableContentHashing = true;

        // Assert
        sut.EnableContentHashing.Should().BeTrue();
    }
}
