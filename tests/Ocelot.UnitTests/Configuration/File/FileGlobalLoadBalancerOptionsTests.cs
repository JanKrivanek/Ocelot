using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalLoadBalancerOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalLoadBalancerOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileLoadBalancerOptions()
    {
        // Arrange & Act
        var sut = new FileGlobalLoadBalancerOptions();

        // Assert
        sut.Should().BeAssignableTo<FileLoadBalancerOptions>();
    }

    [Fact]
    public void DefaultConstructor_ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalLoadBalancerOptions();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void TypeConstructor_ShouldSetType()
    {
        // Act
        var sut = new FileGlobalLoadBalancerOptions("RoundRobin");

        // Assert
        sut.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalLoadBalancerOptions();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalLoadBalancerOptions();

        // Act
        sut.RouteKeys = new HashSet<string> { "lb-1", "lb-2" };

        // Assert
        sut.RouteKeys.Should().HaveCount(2);
        sut.RouteKeys.Should().Contain("lb-1");
        sut.RouteKeys.Should().Contain("lb-2");
    }

    [Fact]
    public void RouteKeys_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalLoadBalancerOptions();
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
        var sut = new FileGlobalLoadBalancerOptions
        {
            RouteKeys = new HashSet<string> { "lb-key" }
        };

        // Act
        IRouteGroup routeGroup = sut;

        // Assert
        routeGroup.RouteKeys.Should().Contain("lb-key");
    }

    [Fact]
    public void ShouldInheritTypeProperty()
    {
        // Arrange
        var sut = new FileGlobalLoadBalancerOptions();

        // Act
        sut.Type = "LeastConnection";

        // Assert
        sut.Type.Should().Be("LeastConnection");
    }

    [Fact]
    public void ShouldInheritKeyProperty()
    {
        // Arrange
        var sut = new FileGlobalLoadBalancerOptions();

        // Act
        sut.Key = "session-key";

        // Assert
        sut.Key.Should().Be("session-key");
    }

    [Fact]
    public void ShouldInheritExpiryProperty()
    {
        // Arrange
        var sut = new FileGlobalLoadBalancerOptions();

        // Act
        sut.Expiry = 60000;

        // Assert
        sut.Expiry.Should().Be(60000);
    }

    [Theory]
    [InlineData("RoundRobin")]
    [InlineData("LeastConnection")]
    [InlineData("CookieSticky")]
    [InlineData("NoLoadBalancer")]
    public void TypeConstructor_ShouldSupportCommonTypes(string type)
    {
        // Act
        var sut = new FileGlobalLoadBalancerOptions(type);

        // Assert
        sut.Type.Should().Be(type);
    }
}
