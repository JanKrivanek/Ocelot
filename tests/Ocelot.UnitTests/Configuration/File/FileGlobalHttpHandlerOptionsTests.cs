using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalHttpHandlerOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalHttpHandlerOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileHttpHandlerOptions()
    {
        // Arrange & Act
        var sut = new FileGlobalHttpHandlerOptions();

        // Assert
        sut.Should().BeAssignableTo<FileHttpHandlerOptions>();
    }

    [Fact]
    public void DefaultConstructor_ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalHttpHandlerOptions();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyBaseClassProperties()
    {
        // Arrange
        var original = new FileHttpHandlerOptions
        {
            AllowAutoRedirect = true,
            MaxConnectionsPerServer = 100,
            PooledConnectionLifetimeSeconds = 120,
            UseCookieContainer = false,
            UseProxy = true,
            UseTracing = true
        };

        // Act
        var sut = new FileGlobalHttpHandlerOptions(original);

        // Assert
        sut.AllowAutoRedirect.Should().Be(original.AllowAutoRedirect);
        sut.MaxConnectionsPerServer.Should().Be(original.MaxConnectionsPerServer);
        sut.PooledConnectionLifetimeSeconds.Should().Be(original.PooledConnectionLifetimeSeconds);
        sut.UseCookieContainer.Should().Be(original.UseCookieContainer);
        sut.UseProxy.Should().Be(original.UseProxy);
        sut.UseTracing.Should().Be(original.UseTracing);
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalHttpHandlerOptions();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();

        // Act
        sut.RouteKeys = new HashSet<string> { "handler-1", "handler-2" };

        // Assert
        sut.RouteKeys.Should().HaveCount(2);
        sut.RouteKeys.Should().Contain("handler-1");
        sut.RouteKeys.Should().Contain("handler-2");
    }

    [Fact]
    public void RouteKeys_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();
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
        var sut = new FileGlobalHttpHandlerOptions
        {
            RouteKeys = new HashSet<string> { "handler-key" }
        };

        // Act
        IRouteGroup routeGroup = sut;

        // Assert
        routeGroup.RouteKeys.Should().Contain("handler-key");
    }

    [Fact]
    public void ShouldInheritAllowAutoRedirectProperty()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();

        // Act
        sut.AllowAutoRedirect = true;

        // Assert
        sut.AllowAutoRedirect.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritMaxConnectionsPerServerProperty()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();

        // Act
        sut.MaxConnectionsPerServer = 200;

        // Assert
        sut.MaxConnectionsPerServer.Should().Be(200);
    }

    [Fact]
    public void ShouldInheritPooledConnectionLifetimeSecondsProperty()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();

        // Act
        sut.PooledConnectionLifetimeSeconds = 300;

        // Assert
        sut.PooledConnectionLifetimeSeconds.Should().Be(300);
    }

    [Fact]
    public void ShouldInheritUseCookieContainerProperty()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();

        // Act
        sut.UseCookieContainer = true;

        // Assert
        sut.UseCookieContainer.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritUseProxyProperty()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();

        // Act
        sut.UseProxy = true;

        // Assert
        sut.UseProxy.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritUseTracingProperty()
    {
        // Arrange
        var sut = new FileGlobalHttpHandlerOptions();

        // Act
        sut.UseTracing = true;

        // Assert
        sut.UseTracing.Should().BeTrue();
    }
}
