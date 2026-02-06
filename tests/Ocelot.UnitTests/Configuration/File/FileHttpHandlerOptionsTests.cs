using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileHttpHandlerOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileHttpHandlerOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetAllPropertiesToNull()
    {
        // Act
        var sut = new FileHttpHandlerOptions();

        // Assert
        sut.AllowAutoRedirect.Should().BeNull();
        sut.MaxConnectionsPerServer.Should().BeNull();
        sut.PooledConnectionLifetimeSeconds.Should().BeNull();
        sut.UseCookieContainer.Should().BeNull();
        sut.UseProxy.Should().BeNull();
        sut.UseTracing.Should().BeNull();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileHttpHandlerOptions
        {
            AllowAutoRedirect = true,
            MaxConnectionsPerServer = 100,
            PooledConnectionLifetimeSeconds = 120,
            UseCookieContainer = false,
            UseProxy = true,
            UseTracing = false
        };

        // Act
        var copy = new FileHttpHandlerOptions(original);

        // Assert
        copy.AllowAutoRedirect.Should().Be(original.AllowAutoRedirect);
        copy.MaxConnectionsPerServer.Should().Be(original.MaxConnectionsPerServer);
        copy.PooledConnectionLifetimeSeconds.Should().Be(original.PooledConnectionLifetimeSeconds);
        copy.UseCookieContainer.Should().Be(original.UseCookieContainer);
        copy.UseProxy.Should().Be(original.UseProxy);
        copy.UseTracing.Should().Be(original.UseTracing);
    }

    [Fact]
    public void CopyConstructor_ShouldCopyNullValues()
    {
        // Arrange
        var original = new FileHttpHandlerOptions();

        // Act
        var copy = new FileHttpHandlerOptions(original);

        // Assert
        copy.AllowAutoRedirect.Should().BeNull();
        copy.MaxConnectionsPerServer.Should().BeNull();
        copy.PooledConnectionLifetimeSeconds.Should().BeNull();
        copy.UseCookieContainer.Should().BeNull();
        copy.UseProxy.Should().BeNull();
        copy.UseTracing.Should().BeNull();
    }

    [Fact]
    public void AllowAutoRedirect_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.AllowAutoRedirect = true;

        // Assert
        sut.AllowAutoRedirect.Should().BeTrue();
    }

    [Fact]
    public void AllowAutoRedirect_ShouldSupportFalse()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.AllowAutoRedirect = false;

        // Assert
        sut.AllowAutoRedirect.Should().BeFalse();
    }

    [Fact]
    public void AllowAutoRedirect_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions { AllowAutoRedirect = true };

        // Act
        sut.AllowAutoRedirect = null;

        // Assert
        sut.AllowAutoRedirect.Should().BeNull();
    }

    [Fact]
    public void MaxConnectionsPerServer_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.MaxConnectionsPerServer = 200;

        // Assert
        sut.MaxConnectionsPerServer.Should().Be(200);
    }

    [Fact]
    public void MaxConnectionsPerServer_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions { MaxConnectionsPerServer = 100 };

        // Act
        sut.MaxConnectionsPerServer = null;

        // Assert
        sut.MaxConnectionsPerServer.Should().BeNull();
    }

    [Fact]
    public void PooledConnectionLifetimeSeconds_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.PooledConnectionLifetimeSeconds = 300;

        // Assert
        sut.PooledConnectionLifetimeSeconds.Should().Be(300);
    }

    [Fact]
    public void PooledConnectionLifetimeSeconds_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions { PooledConnectionLifetimeSeconds = 60 };

        // Act
        sut.PooledConnectionLifetimeSeconds = null;

        // Assert
        sut.PooledConnectionLifetimeSeconds.Should().BeNull();
    }

    [Fact]
    public void UseCookieContainer_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.UseCookieContainer = true;

        // Assert
        sut.UseCookieContainer.Should().BeTrue();
    }

    [Fact]
    public void UseCookieContainer_ShouldSupportFalse()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.UseCookieContainer = false;

        // Assert
        sut.UseCookieContainer.Should().BeFalse();
    }

    [Fact]
    public void UseCookieContainer_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions { UseCookieContainer = true };

        // Act
        sut.UseCookieContainer = null;

        // Assert
        sut.UseCookieContainer.Should().BeNull();
    }

    [Fact]
    public void UseProxy_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.UseProxy = true;

        // Assert
        sut.UseProxy.Should().BeTrue();
    }

    [Fact]
    public void UseProxy_ShouldSupportFalse()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.UseProxy = false;

        // Assert
        sut.UseProxy.Should().BeFalse();
    }

    [Fact]
    public void UseProxy_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions { UseProxy = true };

        // Act
        sut.UseProxy = null;

        // Assert
        sut.UseProxy.Should().BeNull();
    }

    [Fact]
    public void UseTracing_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.UseTracing = true;

        // Assert
        sut.UseTracing.Should().BeTrue();
    }

    [Fact]
    public void UseTracing_ShouldSupportFalse()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions();

        // Act
        sut.UseTracing = false;

        // Assert
        sut.UseTracing.Should().BeFalse();
    }

    [Fact]
    public void UseTracing_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileHttpHandlerOptions { UseTracing = true };

        // Act
        sut.UseTracing = null;

        // Assert
        sut.UseTracing.Should().BeNull();
    }
}
