using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileServiceDiscoveryProviderTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetSchemeToNull()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.Scheme.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetHostToNull()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.Host.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetPortToZero()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.Port.Should().Be(0);
    }

    [Fact]
    public void DefaultConstructor_ShouldSetTypeToNull()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.Type.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetTokenToNull()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.Token.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetConfigurationKeyToNull()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.ConfigurationKey.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetPollingIntervalToZero()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.PollingInterval.Should().Be(0);
    }

    [Fact]
    public void DefaultConstructor_ShouldSetNamespaceToNull()
    {
        // Act
        var sut = new FileServiceDiscoveryProvider();

        // Assert
        sut.Namespace.Should().BeNull();
    }

    [Fact]
    public void Scheme_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Scheme = "https";

        // Assert
        sut.Scheme.Should().Be("https");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    public void Scheme_ShouldSupportCommonSchemes(string scheme)
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Scheme = scheme;

        // Assert
        sut.Scheme.Should().Be(scheme);
    }

    [Fact]
    public void Host_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Host = "consul.example.com";

        // Assert
        sut.Host.Should().Be("consul.example.com");
    }

    [Fact]
    public void Host_ShouldSupportIPAddress()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Host = "192.168.1.100";

        // Assert
        sut.Host.Should().Be("192.168.1.100");
    }

    [Fact]
    public void Port_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Port = 8500;

        // Assert
        sut.Port.Should().Be(8500);
    }

    [Fact]
    public void Type_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Type = "Consul";

        // Assert
        sut.Type.Should().Be("Consul");
    }

    [Theory]
    [InlineData("Consul")]
    [InlineData("Eureka")]
    [InlineData("Kubernetes")]
    [InlineData("PollConsul")]
    public void Type_ShouldSupportKnownProviderTypes(string type)
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Type = type;

        // Assert
        sut.Type.Should().Be(type);
    }

    [Fact]
    public void Token_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Token = "my-consul-token";

        // Assert
        sut.Token.Should().Be("my-consul-token");
    }

    [Fact]
    public void ConfigurationKey_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.ConfigurationKey = "MyServiceConfig";

        // Assert
        sut.ConfigurationKey.Should().Be("MyServiceConfig");
    }

    [Fact]
    public void PollingInterval_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.PollingInterval = 5000;

        // Assert
        sut.PollingInterval.Should().Be(5000);
    }

    [Fact]
    public void Namespace_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Namespace = "my-namespace";

        // Assert
        sut.Namespace.Should().Be("my-namespace");
    }

    [Fact]
    public void AllProperties_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileServiceDiscoveryProvider();

        // Act
        sut.Scheme = "https";
        sut.Host = "consul.local";
        sut.Port = 8500;
        sut.Type = "Consul";
        sut.Token = "secret-token";
        sut.ConfigurationKey = "config";
        sut.PollingInterval = 10000;
        sut.Namespace = "production";

        // Assert
        sut.Scheme.Should().Be("https");
        sut.Host.Should().Be("consul.local");
        sut.Port.Should().Be(8500);
        sut.Type.Should().Be("Consul");
        sut.Token.Should().Be("secret-token");
        sut.ConfigurationKey.Should().Be("config");
        sut.PollingInterval.Should().Be(10000);
        sut.Namespace.Should().Be("production");
    }
}
