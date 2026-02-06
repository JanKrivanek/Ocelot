using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalAuthenticationOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalAuthenticationOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileAuthenticationOptions()
    {
        // Arrange & Act
        var sut = new FileGlobalAuthenticationOptions();

        // Assert
        sut.Should().BeAssignableTo<FileAuthenticationOptions>();
    }

    [Fact]
    public void DefaultConstructor_ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalAuthenticationOptions();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void AuthSchemeConstructor_ShouldSetAuthenticationProviderKeys()
    {
        // Act
        var sut = new FileGlobalAuthenticationOptions("Bearer");

        // Assert
        sut.AuthenticationProviderKeys.Should().NotBeNull();
        sut.AuthenticationProviderKeys.Should().HaveCount(1);
        sut.AuthenticationProviderKeys.Should().Contain("Bearer");
    }

    [Fact]
    public void CopyConstructor_ShouldCopyBaseClassProperties()
    {
        // Arrange
        var original = new FileAuthenticationOptions
        {
            AllowAnonymous = true,
            AllowedScopes = new List<string> { "read", "write" },
            AuthenticationProviderKeys = new[] { "Bearer", "OAuth" }
        };

        // Act
        var sut = new FileGlobalAuthenticationOptions(original);

        // Assert
        sut.AllowAnonymous.Should().Be(original.AllowAnonymous);
        sut.AllowedScopes.Should().BeEquivalentTo(original.AllowedScopes);
        sut.AuthenticationProviderKeys.Should().BeEquivalentTo(original.AuthenticationProviderKeys);
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalAuthenticationOptions();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalAuthenticationOptions();

        // Act
        sut.RouteKeys = new HashSet<string> { "route-1", "route-2", "route-3" };

        // Assert
        sut.RouteKeys.Should().HaveCount(3);
        sut.RouteKeys.Should().Contain("route-1");
        sut.RouteKeys.Should().Contain("route-2");
        sut.RouteKeys.Should().Contain("route-3");
    }

    [Fact]
    public void RouteKeys_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalAuthenticationOptions();
        var keys = new HashSet<string> { "key1", "key2" };

        // Act
        sut.RouteKeys = keys;

        // Assert
        sut.RouteKeys.Should().BeSameAs(keys);
    }

    [Fact]
    public void IRouteGroup_RouteKeys_ShouldReturnCorrectValue()
    {
        // Arrange
        var sut = new FileGlobalAuthenticationOptions
        {
            RouteKeys = new HashSet<string> { "route-key" }
        };

        // Act
        IRouteGroup routeGroup = sut;

        // Assert
        routeGroup.RouteKeys.Should().Contain("route-key");
    }

    [Fact]
    public void ShouldInheritHasSchemeProperty()
    {
        // Arrange
        var sut = new FileGlobalAuthenticationOptions
        {
            AuthenticationProviderKeys = new[] { "Bearer" }
        };

        // Assert
        sut.HasScheme.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritHasScopeProperty()
    {
        // Arrange
        var sut = new FileGlobalAuthenticationOptions
        {
            AllowedScopes = new List<string> { "api.read" }
        };

        // Assert
        sut.HasScope.Should().BeTrue();
    }
}
