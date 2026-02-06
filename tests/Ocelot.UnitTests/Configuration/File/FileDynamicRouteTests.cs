using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileDynamicRouteTests
{
    [Fact]
    public void Should_InheritFromFileRouteBase()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.Should().BeAssignableTo<FileRouteBase>();
    }

    [Fact]
    public void Should_ImplementIRouteGrouping()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.Should().BeAssignableTo<IRouteGrouping>();
    }

    [Fact]
    public void Should_ImplementIRouteRateLimiting()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.Should().BeAssignableTo<IRouteRateLimiting>();
    }

    [Fact]
    public void RateLimitRule_ShouldBeNullByDefault()
    {
        // Arrange & Act
#pragma warning disable CS0618 // RateLimitRule is obsolete
        var sut = new FileDynamicRoute();

        // Assert
        sut.RateLimitRule.Should().BeNull();
#pragma warning restore CS0618
    }

    [Fact]
    public void RateLimitRule_ShouldStoreAndRetrieveValue()
    {
        // Arrange
#pragma warning disable CS0618 // RateLimitRule is obsolete
        var sut = new FileDynamicRoute();
        var rateLimitRule = new FileRateLimitByHeaderRule { Limit = 100 };

        // Act
        sut.RateLimitRule = rateLimitRule;

        // Assert
        sut.RateLimitRule.Should().BeSameAs(rateLimitRule);
#pragma warning restore CS0618
    }

    // Test inherited properties from FileRouteBase
    [Fact]
    public void ServiceName_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.ServiceName.Should().BeNull();
    }

    [Fact]
    public void ServiceName_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();

        // Act
        sut.ServiceName = "TestService";

        // Assert
        sut.ServiceName.Should().Be("TestService");
    }

    [Fact]
    public void ServiceNamespace_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.ServiceNamespace.Should().BeNull();
    }

    [Fact]
    public void ServiceNamespace_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();

        // Act
        sut.ServiceNamespace = "TestNamespace";

        // Assert
        sut.ServiceNamespace.Should().Be("TestNamespace");
    }

    [Fact]
    public void Key_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.Key.Should().BeNull();
    }

    [Fact]
    public void Key_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();

        // Act
        sut.Key = "route-key";

        // Assert
        sut.Key.Should().Be("route-key");
    }

    [Fact]
    public void DownstreamScheme_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.DownstreamScheme.Should().BeNull();
    }

    [Fact]
    public void DownstreamScheme_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();

        // Act
        sut.DownstreamScheme = "https";

        // Assert
        sut.DownstreamScheme.Should().Be("https");
    }

    [Fact]
    public void AuthenticationOptions_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.AuthenticationOptions.Should().BeNull();
    }

    [Fact]
    public void AuthenticationOptions_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();
        var authOptions = new FileAuthenticationOptions("Bearer");

        // Act
        sut.AuthenticationOptions = authOptions;

        // Assert
        sut.AuthenticationOptions.Should().BeSameAs(authOptions);
    }

    [Fact]
    public void CacheOptions_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.CacheOptions.Should().BeNull();
    }

    [Fact]
    public void CacheOptions_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();
        var cacheOptions = new FileCacheOptions(60);

        // Act
        sut.CacheOptions = cacheOptions;

        // Assert
        sut.CacheOptions.Should().BeSameAs(cacheOptions);
    }

    [Fact]
    public void Timeout_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.Timeout.Should().BeNull();
    }

    [Fact]
    public void Timeout_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();

        // Act
        sut.Timeout = 30;

        // Assert
        sut.Timeout.Should().Be(30);
    }

    [Fact]
    public void RateLimitOptions_ShouldBeNullByDefault()
    {
        // Arrange & Act
        var sut = new FileDynamicRoute();

        // Assert
        sut.RateLimitOptions.Should().BeNull();
    }

    [Fact]
    public void RateLimitOptions_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileDynamicRoute();
        var rateLimitOptions = new FileRateLimitByHeaderRule { Limit = 100 };

        // Act
        sut.RateLimitOptions = rateLimitOptions;

        // Assert
        sut.RateLimitOptions.Should().BeSameAs(rateLimitOptions);
    }

    [Fact]
    public void IRouteRateLimiting_RateLimitOptions_ShouldReturnCorrectValue()
    {
        // Arrange
        var rateLimitOptions = new FileRateLimitByHeaderRule { Limit = 100 };
        IRouteRateLimiting sut = new FileDynamicRoute { RateLimitOptions = rateLimitOptions };

        // Assert
        sut.RateLimitOptions.Should().BeSameAs(rateLimitOptions);
    }

    [Fact]
    public void IRouteGrouping_Key_ShouldReturnCorrectValue()
    {
        // Arrange
        IRouteGrouping sut = new FileDynamicRoute { Key = "dynamic-route-key" };

        // Assert
        sut.Key.Should().Be("dynamic-route-key");
    }
}
