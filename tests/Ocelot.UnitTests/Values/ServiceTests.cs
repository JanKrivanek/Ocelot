using FluentAssertions;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Values;

/// <summary>
/// Tests for the <see cref="Service"/> class.
/// </summary>
public class ServiceTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithAllParameters_ShouldStoreAllValues()
    {
        // Arrange
        const string name = "my-service";
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        const string id = "service-123";
        const string version = "1.0.0";
        var tags = new List<string> { "tag1", "tag2", "tag3" };

        // Act
        var service = new Service(name, hostAndPort, id, version, tags);

        // Assert
        service.Name.Should().Be(name);
        service.HostAndPort.Should().Be(hostAndPort);
        service.Id.Should().Be(id);
        service.Version.Should().Be(version);
        service.Tags.Should().BeEquivalentTo(tags);
    }

    [Fact]
    public void Constructor_WithNullName_ShouldStoreNull()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string> { "tag1" };

        // Act
        var service = new Service(null, hostAndPort, "id", "1.0", tags);

        // Assert
        service.Name.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullId_ShouldStoreNull()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string> { "tag1" };

        // Act
        var service = new Service("name", hostAndPort, null, "1.0", tags);

        // Assert
        service.Id.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullVersion_ShouldStoreNull()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string> { "tag1" };

        // Act
        var service = new Service("name", hostAndPort, "id", null, tags);

        // Assert
        service.Version.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullTags_ShouldStoreNull()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        var service = new Service("name", hostAndPort, "id", "1.0", null);

        // Assert
        service.Tags.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullHostAndPort_ShouldStoreNull()
    {
        // Arrange
        var tags = new List<string> { "tag1" };

        // Act
        var service = new Service("name", null, "id", "1.0", tags);

        // Assert
        service.HostAndPort.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyTags_ShouldStoreEmptyCollection()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string>();

        // Act
        var service = new Service("name", hostAndPort, "id", "1.0", tags);

        // Assert
        service.Tags.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithEmptyStrings_ShouldStoreEmptyStrings()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string>();

        // Act
        var service = new Service("", hostAndPort, "", "", tags);

        // Assert
        service.Name.Should().Be(string.Empty);
        service.Id.Should().Be(string.Empty);
        service.Version.Should().Be(string.Empty);
    }

    #endregion

    #region Property Tests

    [Fact]
    public void Name_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(Service).GetProperty(nameof(Service.Name));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void HostAndPort_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(Service).GetProperty(nameof(Service.HostAndPort));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Id_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(Service).GetProperty(nameof(Service.Id));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Version_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(Service).GetProperty(nameof(Service.Version));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Tags_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(Service).GetProperty(nameof(Service.Tags));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    #endregion

    #region Real-world Scenario Tests

    [Fact]
    public void Constructor_WithConsulStyleServiceData_ShouldStoreAllValues()
    {
        // Arrange - simulating data that might come from Consul service discovery
        const string name = "user-service";
        var hostAndPort = new ServiceHostAndPort("10.0.0.1", 5000, "http");
        const string id = "user-service-1";
        const string version = "v2";
        var tags = new List<string> { "production", "primary", "us-east-1" };

        // Act
        var service = new Service(name, hostAndPort, id, version, tags);

        // Assert
        service.Name.Should().Be(name);
        service.HostAndPort.DownstreamHost.Should().Be("10.0.0.1");
        service.HostAndPort.DownstreamPort.Should().Be(5000);
        service.HostAndPort.Scheme.Should().Be("http");
        service.Id.Should().Be(id);
        service.Version.Should().Be(version);
        service.Tags.Should().HaveCount(3);
    }

    [Fact]
    public void Constructor_WithKubernetesStyleServiceData_ShouldStoreAllValues()
    {
        // Arrange - simulating data that might come from Kubernetes service discovery
        const string name = "api-gateway";
        var hostAndPort = new ServiceHostAndPort("api-gateway.default.svc.cluster.local", 443, "https");
        const string id = "pod-xyz-123";
        const string version = "latest";
        var tags = new List<string> { "kubernetes", "namespace:default" };

        // Act
        var service = new Service(name, hostAndPort, id, version, tags);

        // Assert
        service.Name.Should().Be(name);
        service.HostAndPort.DownstreamHost.Should().Be("api-gateway.default.svc.cluster.local");
        service.HostAndPort.DownstreamPort.Should().Be(443);
        service.Id.Should().Be(id);
        service.Tags.Should().Contain("kubernetes");
    }

    [Fact]
    public void Constructor_WithEurekaStyleServiceData_ShouldStoreAllValues()
    {
        // Arrange - simulating data that might come from Eureka service discovery
        const string name = "PAYMENT-SERVICE";
        var hostAndPort = new ServiceHostAndPort("payment.example.com", 8443, "https");
        const string id = "payment-service:payment.example.com:8443";
        const string version = "2.1.0";
        var tags = new List<string> { "UP", "secure" };

        // Act
        var service = new Service(name, hostAndPort, id, version, tags);

        // Assert
        service.Name.Should().Be(name);
        service.HostAndPort.Scheme.Should().Be("https");
        service.Id.Should().Contain("payment");
        service.Version.Should().Be("2.1.0");
    }

    #endregion

    #region Edge Case Tests

    [Fact]
    public void Constructor_WithTagsAsArray_ShouldAcceptIEnumerable()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        string[] tags = { "tag1", "tag2", "tag3" };

        // Act
        var service = new Service("name", hostAndPort, "id", "1.0", tags);

        // Assert
        service.Tags.Should().BeEquivalentTo(tags);
    }

    [Fact]
    public void Constructor_WithTagsContainingEmptyStrings_ShouldPreserveEmptyStrings()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string> { "tag1", "", "tag3" };

        // Act
        var service = new Service("name", hostAndPort, "id", "1.0", tags);

        // Assert
        service.Tags.Should().Contain(string.Empty);
    }

    [Fact]
    public void Constructor_WithTagsContainingNulls_ShouldPreserveNulls()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string> { "tag1", null, "tag3" };

        // Act
        var service = new Service("name", hostAndPort, "id", "1.0", tags);

        // Assert
        service.Tags.Should().Contain((string)null);
    }

    [Fact]
    public void Constructor_WithSpecialCharactersInName_ShouldPreserveCharacters()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        const string name = "my-service_v2.0@production";

        // Act
        var service = new Service(name, hostAndPort, "id", "1.0", new List<string>());

        // Assert
        service.Name.Should().Be(name);
    }

    [Fact]
    public void Constructor_WithUnicodeCharacters_ShouldPreserveUnicode()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        const string name = "サービス名";
        const string version = "версия-1.0";

        // Act
        var service = new Service(name, hostAndPort, "id", version, new List<string>());

        // Assert
        service.Name.Should().Be(name);
        service.Version.Should().Be(version);
    }

    [Fact]
    public void Constructor_WithWhitespaceValues_ShouldPreserveWhitespace()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        const string name = "  service  ";
        const string id = "  id  ";

        // Act
        var service = new Service(name, hostAndPort, id, "1.0", new List<string>());

        // Assert
        service.Name.Should().Be("  service  ");
        service.Id.Should().Be("  id  ");
    }

    #endregion

    #region Multiple Instance Tests

    [Fact]
    public void TwoInstances_WithSameData_ShouldHaveEqualPropertyValues()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080);
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080);
        var tags1 = new List<string> { "tag1", "tag2" };
        var tags2 = new List<string> { "tag1", "tag2" };

        var service1 = new Service("name", hostAndPort1, "id", "1.0", tags1);
        var service2 = new Service("name", hostAndPort2, "id", "1.0", tags2);

        // Act & Assert
        service1.Name.Should().Be(service2.Name);
        service1.Id.Should().Be(service2.Id);
        service1.Version.Should().Be(service2.Version);
        service1.Tags.Should().BeEquivalentTo(service2.Tags);
        service1.HostAndPort.Should().Be(service2.HostAndPort);
    }

    [Fact]
    public void TwoInstances_WithDifferentNames_ShouldHaveDifferentNames()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);
        var tags = new List<string> { "tag1" };

        var service1 = new Service("service-1", hostAndPort, "id", "1.0", tags);
        var service2 = new Service("service-2", hostAndPort, "id", "1.0", tags);

        // Act & Assert
        service1.Name.Should().NotBe(service2.Name);
    }

    #endregion
}
