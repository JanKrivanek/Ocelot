using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Builder;

/// <summary>
/// Tests for the <see cref="ServiceProviderConfigurationBuilder"/> class.
/// </summary>
public class ServiceProviderConfigurationBuilderTests
{
    [Fact]
    public void Build_WithNoConfiguration_ShouldReturnDefaultConfiguration()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.Build();

        // Assert
        result.Should().NotBeNull();
        result.Scheme.Should().BeNull();
        result.Host.Should().BeNull();
        result.Port.Should().Be(0);
        result.Type.Should().BeNull();
        result.Token.Should().BeNull();
        result.ConfigurationKey.Should().BeNull();
        result.PollingInterval.Should().Be(0);
        result.Namespace.Should().BeNull();
    }

    [Fact]
    public void WithScheme_ShouldSetScheme()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithScheme("https").Build();

        // Assert
        result.Scheme.Should().Be("https");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    public void WithScheme_WithVariousSchemes_ShouldSetCorrectly(string scheme)
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithScheme(scheme).Build();

        // Assert
        result.Scheme.Should().Be(scheme);
    }

    [Fact]
    public void WithHost_ShouldSetHost()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithHost("consul.local").Build();

        // Assert
        result.Host.Should().Be("consul.local");
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    [InlineData("consul.service.consul")]
    [InlineData("eureka-server.example.com")]
    public void WithHost_WithVariousHosts_ShouldSetCorrectly(string host)
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithHost(host).Build();

        // Assert
        result.Host.Should().Be(host);
    }

    [Fact]
    public void WithPort_ShouldSetPort()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithPort(8500).Build();

        // Assert
        result.Port.Should().Be(8500);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(443)]
    [InlineData(8500)]
    [InlineData(8761)]
    [InlineData(65535)]
    public void WithPort_WithVariousPorts_ShouldSetCorrectly(int port)
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithPort(port).Build();

        // Assert
        result.Port.Should().Be(port);
    }

    [Fact]
    public void WithPort_WithZero_ShouldSetZero()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithPort(0).Build();

        // Assert
        result.Port.Should().Be(0);
    }

    [Fact]
    public void WithType_ShouldSetType()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithType("Consul").Build();

        // Assert
        result.Type.Should().Be("Consul");
    }

    [Theory]
    [InlineData("Consul")]
    [InlineData("Eureka")]
    [InlineData("Kubernetes")]
    [InlineData("Custom")]
    public void WithType_WithVariousTypes_ShouldSetCorrectly(string type)
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithType(type).Build();

        // Assert
        result.Type.Should().Be(type);
    }

    [Fact]
    public void WithToken_ShouldSetToken()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();
        const string token = "abc123-token-xyz789";

        // Act
        var result = builder.WithToken(token).Build();

        // Assert
        result.Token.Should().Be(token);
    }

    [Fact]
    public void WithToken_WithEmptyString_ShouldSetEmptyString()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithToken(string.Empty).Build();

        // Assert
        result.Token.Should().BeEmpty();
    }

    [Fact]
    public void WithToken_WithNull_ShouldSetNull()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithToken(null).Build();

        // Assert
        result.Token.Should().BeNull();
    }

    [Fact]
    public void WithConfigurationKey_ShouldSetConfigurationKey()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithConfigurationKey("my-config-key").Build();

        // Assert
        result.ConfigurationKey.Should().Be("my-config-key");
    }

    [Theory]
    [InlineData("config-1")]
    [InlineData("service-discovery")]
    [InlineData("prod-config")]
    public void WithConfigurationKey_WithVariousKeys_ShouldSetCorrectly(string key)
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithConfigurationKey(key).Build();

        // Assert
        result.ConfigurationKey.Should().Be(key);
    }

    [Fact]
    public void WithPollingInterval_ShouldSetPollingInterval()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithPollingInterval(5000).Build();

        // Assert
        result.PollingInterval.Should().Be(5000);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    [InlineData(5000)]
    [InlineData(30000)]
    [InlineData(60000)]
    public void WithPollingInterval_WithVariousIntervals_ShouldSetCorrectly(int interval)
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithPollingInterval(interval).Build();

        // Assert
        result.PollingInterval.Should().Be(interval);
    }

    [Fact]
    public void WithNamespace_ShouldSetNamespace()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithNamespace("production").Build();

        // Assert
        result.Namespace.Should().Be("production");
    }

    [Theory]
    [InlineData("default")]
    [InlineData("production")]
    [InlineData("staging")]
    [InlineData("kube-system")]
    public void WithNamespace_WithVariousNamespaces_ShouldSetCorrectly(string ns)
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithNamespace(ns).Build();

        // Assert
        result.Namespace.Should().Be(ns);
    }

    [Fact]
    public void FluentChaining_ShouldWorkCorrectly()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder
            .WithScheme("https")
            .WithHost("consul.local")
            .WithPort(8500)
            .WithType("Consul")
            .WithToken("my-token")
            .WithConfigurationKey("config-key")
            .WithPollingInterval(5000)
            .WithNamespace("default")
            .Build();

        // Assert
        result.Scheme.Should().Be("https");
        result.Host.Should().Be("consul.local");
        result.Port.Should().Be(8500);
        result.Type.Should().Be("Consul");
        result.Token.Should().Be("my-token");
        result.ConfigurationKey.Should().Be("config-key");
        result.PollingInterval.Should().Be(5000);
        result.Namespace.Should().Be("default");
    }

    [Fact]
    public void FluentChaining_ForConsulConfiguration_ShouldProduceValidConfig()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder
            .WithType("Consul")
            .WithScheme("http")
            .WithHost("localhost")
            .WithPort(8500)
            .WithToken("consul-acl-token")
            .Build();

        // Assert
        result.Type.Should().Be("Consul");
        result.Scheme.Should().Be("http");
        result.Host.Should().Be("localhost");
        result.Port.Should().Be(8500);
        result.Token.Should().Be("consul-acl-token");
    }

    [Fact]
    public void FluentChaining_ForEurekaConfiguration_ShouldProduceValidConfig()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder
            .WithType("Eureka")
            .WithScheme("http")
            .WithHost("eureka-server")
            .WithPort(8761)
            .WithPollingInterval(30000)
            .Build();

        // Assert
        result.Type.Should().Be("Eureka");
        result.Host.Should().Be("eureka-server");
        result.Port.Should().Be(8761);
        result.PollingInterval.Should().Be(30000);
    }

    [Fact]
    public void FluentChaining_ForKubernetesConfiguration_ShouldProduceValidConfig()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder
            .WithType("Kubernetes")
            .WithNamespace("production")
            .WithToken("k8s-service-account-token")
            .Build();

        // Assert
        result.Type.Should().Be("Kubernetes");
        result.Namespace.Should().Be("production");
        result.Token.Should().Be("k8s-service-account-token");
    }

    [Fact]
    public void Build_CalledMultipleTimes_ShouldReturnSeparateInstances()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder()
            .WithType("Consul")
            .WithHost("localhost");

        // Act
        var result1 = builder.Build();
        var result2 = builder.Build();

        // Assert
        result1.Should().NotBeSameAs(result2);
        result1.Type.Should().Be(result2.Type);
        result1.Host.Should().Be(result2.Host);
    }

    [Fact]
    public void BuilderMethods_ShouldReturnSameBuilderInstance()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var returnedBuilder = builder.WithType("Consul");

        // Assert
        returnedBuilder.Should().BeSameAs(builder);
    }

    [Fact]
    public void WithHost_WithEmptyString_ShouldSetEmptyString()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithHost(string.Empty).Build();

        // Assert
        result.Host.Should().BeEmpty();
    }

    [Fact]
    public void WithScheme_WithNull_ShouldSetNull()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithScheme(null).Build();

        // Assert
        result.Scheme.Should().BeNull();
    }

    [Fact]
    public void WithConfigurationKey_WithNull_ShouldSetNull()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithConfigurationKey(null).Build();

        // Assert
        result.ConfigurationKey.Should().BeNull();
    }

    [Fact]
    public void WithNamespace_WithEmptyString_ShouldSetEmptyString()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithNamespace(string.Empty).Build();

        // Assert
        result.Namespace.Should().BeEmpty();
    }

    [Fact]
    public void WithPort_WithNegativeValue_ShouldSetNegativeValue()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithPort(-1).Build();

        // Assert - builder doesn't validate, just sets the value
        result.Port.Should().Be(-1);
    }

    [Fact]
    public void WithPollingInterval_WithNegativeValue_ShouldSetNegativeValue()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithPollingInterval(-1000).Build();

        // Assert - builder doesn't validate, just sets the value
        result.PollingInterval.Should().Be(-1000);
    }

    [Fact]
    public void PartialConfiguration_ShouldLeaveOtherPropertiesDefault()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder
            .WithType("Consul")
            .Build();

        // Assert
        result.Type.Should().Be("Consul");
        result.Scheme.Should().BeNull();
        result.Host.Should().BeNull();
        result.Port.Should().Be(0);
        result.Token.Should().BeNull();
        result.ConfigurationKey.Should().BeNull();
        result.PollingInterval.Should().Be(0);
        result.Namespace.Should().BeNull();
    }

    [Fact]
    public void ChainedConfiguration_OverwritesPreviousValues()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder
            .WithHost("first-host")
            .WithHost("second-host")
            .Build();

        // Assert
        result.Host.Should().Be("second-host");
    }

    [Fact]
    public void WithHost_WithIpv6Address_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();
        const string ipv6 = "::1";

        // Act
        var result = builder.WithHost(ipv6).Build();

        // Assert
        result.Host.Should().Be(ipv6);
    }

    [Fact]
    public void WithHost_WithDnsName_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();
        const string dns = "consul.service.dc1.consul";

        // Act
        var result = builder.WithHost(dns).Build();

        // Assert
        result.Host.Should().Be(dns);
    }

    [Fact]
    public void WithType_CasePreserved_ShouldMaintainCase()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();

        // Act
        var result = builder.WithType("CONSUL").Build();

        // Assert
        result.Type.Should().Be("CONSUL");
    }

    [Fact]
    public void WithToken_WithLongToken_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();
        var longToken = new string('a', 1000);

        // Act
        var result = builder.WithToken(longToken).Build();

        // Assert
        result.Token.Should().Be(longToken);
        result.Token.Length.Should().Be(1000);
    }

    [Fact]
    public void WithNamespace_WithSpecialCharacters_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new ServiceProviderConfigurationBuilder();
        const string ns = "my-namespace_v1";

        // Act
        var result = builder.WithNamespace(ns).Build();

        // Assert
        result.Namespace.Should().Be(ns);
    }
}
