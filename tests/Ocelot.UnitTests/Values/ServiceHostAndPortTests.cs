using FluentAssertions;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Values;

/// <summary>
/// Tests for the <see cref="ServiceHostAndPort"/> class.
/// </summary>
public class ServiceHostAndPortTests
{
    #region Constructor Tests - Two Parameter

    [Fact]
    public void Constructor_WithHostAndPort_ShouldStoreValues()
    {
        // Arrange
        const string host = "localhost";
        const int port = 8080;

        // Act
        var hostAndPort = new ServiceHostAndPort(host, port);

        // Assert
        hostAndPort.DownstreamHost.Should().Be(host);
        hostAndPort.DownstreamPort.Should().Be(port);
    }

    [Fact]
    public void Constructor_WithHostHavingTrailingSlash_ShouldTrimSlash()
    {
        // Arrange
        const string host = "localhost/";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080);

        // Assert
        hostAndPort.DownstreamHost.Should().Be("localhost");
    }

    [Fact]
    public void Constructor_WithHostHavingLeadingSlash_ShouldTrimSlash()
    {
        // Arrange
        const string host = "/localhost";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080);

        // Assert
        hostAndPort.DownstreamHost.Should().Be("localhost");
    }

    [Fact]
    public void Constructor_WithHostHavingBothSlashes_ShouldTrimBothSlashes()
    {
        // Arrange
        const string host = "/localhost/";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080);

        // Assert
        hostAndPort.DownstreamHost.Should().Be("localhost");
    }

    [Fact]
    public void Constructor_WithNullHost_ShouldStoreNull()
    {
        // Arrange
        string host = null;

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080);

        // Assert
        hostAndPort.DownstreamHost.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyHost_ShouldStoreEmptyString()
    {
        // Arrange
        const string host = "";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080);

        // Assert
        hostAndPort.DownstreamHost.Should().Be(string.Empty);
    }

    [Fact]
    public void Constructor_WithZeroPort_ShouldStoreZero()
    {
        // Arrange & Act
        var hostAndPort = new ServiceHostAndPort("localhost", 0);

        // Assert
        hostAndPort.DownstreamPort.Should().Be(0);
    }

    [Fact]
    public void Constructor_TwoParams_Scheme_ShouldBeNull()
    {
        // Arrange & Act
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Assert
        hostAndPort.Scheme.Should().BeNull();
    }

    #endregion

    #region Constructor Tests - Three Parameter

    [Fact]
    public void Constructor_WithHostPortAndScheme_ShouldStoreAllValues()
    {
        // Arrange
        const string host = "localhost";
        const int port = 443;
        const string scheme = "https";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, port, scheme);

        // Assert
        hostAndPort.DownstreamHost.Should().Be(host);
        hostAndPort.DownstreamPort.Should().Be(port);
        hostAndPort.Scheme.Should().Be(scheme);
    }

    [Fact]
    public void Constructor_WithScheme_ShouldAlsoTrimHostSlashes()
    {
        // Arrange
        const string host = "/api.example.com/";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080, "http");

        // Assert
        hostAndPort.DownstreamHost.Should().Be("api.example.com");
    }

    [Fact]
    public void Constructor_WithNullScheme_ShouldStoreNull()
    {
        // Arrange & Act
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, null);

        // Assert
        hostAndPort.Scheme.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyScheme_ShouldStoreEmptyString()
    {
        // Arrange & Act
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "");

        // Assert
        hostAndPort.Scheme.Should().Be(string.Empty);
    }

    #endregion

    #region Constructor Tests - Copy Constructor

    [Fact]
    public void Constructor_CopyFromAnother_ShouldCopyAllValues()
    {
        // Arrange
        var original = new ServiceHostAndPort("example.com", 443, "https");

        // Act
        var copy = new ServiceHostAndPort(original);

        // Assert
        copy.DownstreamHost.Should().Be(original.DownstreamHost);
        copy.DownstreamPort.Should().Be(original.DownstreamPort);
        copy.Scheme.Should().Be(original.Scheme);
    }

    [Fact]
    public void Constructor_CopyFromAnother_WithNullScheme_ShouldCopyNullScheme()
    {
        // Arrange
        var original = new ServiceHostAndPort("example.com", 80);

        // Act
        var copy = new ServiceHostAndPort(original);

        // Assert
        copy.Scheme.Should().BeNull();
    }

    [Fact]
    public void Constructor_CopyFromAnother_ShouldCreateIndependentInstance()
    {
        // Arrange
        var original = new ServiceHostAndPort("example.com", 443, "https");

        // Act
        var copy = new ServiceHostAndPort(original);

        // Assert - They should be equal but not the same reference
        copy.Should().Be(original);
        copy.Should().NotBeSameAs(original);
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_WithAllValues_ShouldReturnFormattedString()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort.ToString();

        // Assert
        result.Should().Be("http:localhost:8080");
    }

    [Fact]
    public void ToString_WithNullScheme_ShouldReturnStringWithNullScheme()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080);

        // Act
        var result = hostAndPort.ToString();

        // Assert
        result.Should().Be(":localhost:8080");
    }

    [Fact]
    public void ToString_WithNullHost_ShouldReturnStringWithNullHost()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort(null, 8080, "http");

        // Act
        var result = hostAndPort.ToString();

        // Assert
        result.Should().Be("http::8080");
    }

    [Fact]
    public void ToString_WithZeroPort_ShouldReturnStringWithZeroPort()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 0, "http");

        // Act
        var result = hostAndPort.ToString();

        // Assert
        result.Should().Be("http:localhost:0");
    }

    #endregion

    #region GetHashCode Tests

    [Fact]
    public void GetHashCode_ForSameValues_ShouldReturnSameHashCode()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var hash1 = hostAndPort1.GetHashCode();
        var hash2 = hostAndPort2.GetHashCode();

        // Assert
        hash1.Should().Be(hash2);
    }

    [Fact]
    public void GetHashCode_ForDifferentHost_ShouldReturnDifferentHashCode()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("remotehost", 8080, "http");

        // Act
        var hash1 = hostAndPort1.GetHashCode();
        var hash2 = hostAndPort2.GetHashCode();

        // Assert
        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void GetHashCode_ForDifferentPort_ShouldReturnDifferentHashCode()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 9090, "http");

        // Act
        var hash1 = hostAndPort1.GetHashCode();
        var hash2 = hostAndPort2.GetHashCode();

        // Assert
        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void GetHashCode_ForDifferentScheme_ShouldReturnDifferentHashCode()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "https");

        // Act
        var hash1 = hostAndPort1.GetHashCode();
        var hash2 = hostAndPort2.GetHashCode();

        // Assert
        hash1.Should().NotBe(hash2);
    }

    #endregion

    #region Equals(ServiceHostAndPort) Tests - IEquatable

    [Fact]
    public void Equals_WithSameValues_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort1.Equals(hostAndPort2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentHost_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("remotehost", 8080, "http");

        // Act
        var result = hostAndPort1.Equals(hostAndPort2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentPort_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 9090, "http");

        // Act
        var result = hostAndPort1.Equals(hostAndPort2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Equals_WithDifferentScheme_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "https");

        // Act
        var result = hostAndPort1.Equals(hostAndPort2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Equals_WithNull_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort.Equals((ServiceHostAndPort)null);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Equals_WithSameReference_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort.Equals(hostAndPort);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region Equals(object) Tests - Object.Equals Override

    [Fact]
    public void EqualsObject_WithSameValues_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        object hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort1.Equals(hostAndPort2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void EqualsObject_WithNull_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort.Equals((object)null);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EqualsObject_WithDifferentType_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "http");
        object differentObject = "localhost:8080";

        // Act
        var result = hostAndPort.Equals(differentObject);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EqualsObject_WithSameReference_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort.Equals((object)hostAndPort);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region Equality Operator (==) Tests

    [Fact]
    public void EqualityOperator_WithSameValues_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort1 == hostAndPort2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_WithDifferentValues_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 9090, "http");

        // Act
        var result = hostAndPort1 == hostAndPort2;

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_WithLeftNull_ShouldReturnFalse()
    {
        // Arrange
        ServiceHostAndPort hostAndPort1 = null;
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort1 == hostAndPort2;

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_WithRightNull_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        ServiceHostAndPort hostAndPort2 = null;

        // Act
        var result = hostAndPort1 == hostAndPort2;

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void EqualityOperator_WithBothNull_ShouldReturnTrue()
    {
        // Arrange
        ServiceHostAndPort hostAndPort1 = null;
        ServiceHostAndPort hostAndPort2 = null;

        // Act
        var result = hostAndPort1 == hostAndPort2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void EqualityOperator_WithSameReference_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
#pragma warning disable CS1718 // Comparison made to same variable
        var result = hostAndPort == hostAndPort;
#pragma warning restore CS1718

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region Inequality Operator (!=) Tests

    [Fact]
    public void InequalityOperator_WithSameValues_ShouldReturnFalse()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort1 != hostAndPort2;

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void InequalityOperator_WithDifferentValues_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 9090, "http");

        // Act
        var result = hostAndPort1 != hostAndPort2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void InequalityOperator_WithLeftNull_ShouldReturnTrue()
    {
        // Arrange
        ServiceHostAndPort hostAndPort1 = null;
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act
        var result = hostAndPort1 != hostAndPort2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void InequalityOperator_WithRightNull_ShouldReturnTrue()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        ServiceHostAndPort hostAndPort2 = null;

        // Act
        var result = hostAndPort1 != hostAndPort2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void InequalityOperator_WithBothNull_ShouldReturnFalse()
    {
        // Arrange
        ServiceHostAndPort hostAndPort1 = null;
        ServiceHostAndPort hostAndPort2 = null;

        // Act
        var result = hostAndPort1 != hostAndPort2;

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Property Tests

    [Fact]
    public void DownstreamHost_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(ServiceHostAndPort).GetProperty(nameof(ServiceHostAndPort.DownstreamHost));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void DownstreamPort_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(ServiceHostAndPort).GetProperty(nameof(ServiceHostAndPort.DownstreamPort));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Scheme_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(ServiceHostAndPort).GetProperty(nameof(ServiceHostAndPort.Scheme));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    #endregion

    #region Edge Case Tests

    [Theory]
    [InlineData("192.168.1.1", 80, "http")]
    [InlineData("10.0.0.1", 443, "https")]
    [InlineData("api.example.com", 8080, "http")]
    [InlineData("service.default.svc.cluster.local", 5000, "grpc")]
    public void Constructor_WithVariousValidInputs_ShouldStoreCorrectly(string host, int port, string scheme)
    {
        // Act
        var hostAndPort = new ServiceHostAndPort(host, port, scheme);

        // Assert
        hostAndPort.DownstreamHost.Should().Be(host);
        hostAndPort.DownstreamPort.Should().Be(port);
        hostAndPort.Scheme.Should().Be(scheme);
    }

    [Fact]
    public void Constructor_WithMaxPort_ShouldStore()
    {
        // Arrange
        const int maxPort = 65535;

        // Act
        var hostAndPort = new ServiceHostAndPort("localhost", maxPort);

        // Assert
        hostAndPort.DownstreamPort.Should().Be(maxPort);
    }

    [Fact]
    public void Constructor_WithNegativePort_ShouldStore()
    {
        // Arrange - while not a valid port, the class doesn't validate
        const int negativePort = -1;

        // Act
        var hostAndPort = new ServiceHostAndPort("localhost", negativePort);

        // Assert
        hostAndPort.DownstreamPort.Should().Be(negativePort);
    }

    [Fact]
    public void Constructor_WithHostOnlySlash_ShouldTrimToEmpty()
    {
        // Arrange
        const string host = "/";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080);

        // Assert
        hostAndPort.DownstreamHost.Should().Be(string.Empty);
    }

    [Fact]
    public void Constructor_WithHostMultipleSlashes_ShouldTrimAllLeadingAndTrailingSlashes()
    {
        // Arrange
        const string host = "//localhost//";

        // Act
        var hostAndPort = new ServiceHostAndPort(host, 8080);

        // Assert
        // Trim('/') removes ALL leading and trailing '/' characters
        hostAndPort.DownstreamHost.Should().Be("localhost");
    }

    [Fact]
    public void Equality_WithNullSchemes_ShouldBeEqual()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080);
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080);

        // Act & Assert
        (hostAndPort1 == hostAndPort2).Should().BeTrue();
        hostAndPort1.Equals(hostAndPort2).Should().BeTrue();
    }

    [Fact]
    public void Equality_WithOneNullScheme_ShouldNotBeEqual()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080);
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        // Act & Assert
        (hostAndPort1 == hostAndPort2).Should().BeFalse();
        hostAndPort1.Equals(hostAndPort2).Should().BeFalse();
    }

    #endregion

    #region Dictionary/HashSet Usage Tests

    [Fact]
    public void HashSet_ShouldCorrectlyIdentifyDuplicates()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort3 = new ServiceHostAndPort("localhost", 9090, "http");

        var hashSet = new HashSet<ServiceHostAndPort>();

        // Act
        hashSet.Add(hostAndPort1);
        hashSet.Add(hostAndPort2); // Duplicate
        hashSet.Add(hostAndPort3);

        // Assert
        hashSet.Should().HaveCount(2);
    }

    [Fact]
    public void Dictionary_ShouldWorkAsKey()
    {
        // Arrange
        var hostAndPort1 = new ServiceHostAndPort("localhost", 8080, "http");
        var hostAndPort2 = new ServiceHostAndPort("localhost", 8080, "http");

        var dictionary = new Dictionary<ServiceHostAndPort, string>
        {
            { hostAndPort1, "Service1" }
        };

        // Act & Assert - Should be able to retrieve using an equal key
        dictionary.Should().ContainKey(hostAndPort2);
        dictionary[hostAndPort2].Should().Be("Service1");
    }

    #endregion
}
