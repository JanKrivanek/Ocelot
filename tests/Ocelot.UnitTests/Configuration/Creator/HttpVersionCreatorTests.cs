using FluentAssertions;
using Ocelot.Configuration.Creator;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="HttpVersionCreator"/> class.
/// </summary>
public class HttpVersionCreatorTests
{
    private readonly HttpVersionCreator _creator;

    public HttpVersionCreatorTests()
    {
        _creator = new HttpVersionCreator();
    }

    [Theory]
    [InlineData("1.0", 1, 0)]
    [InlineData("1.1", 1, 1)]
    [InlineData("2.0", 2, 0)]
    [InlineData("3.0", 3, 0)]
    public void Create_WithValidVersion_ShouldReturnCorrectVersion(string input, int expectedMajor, int expectedMinor)
    {
        // Act
        var result = _creator.Create(input);

        // Assert
        result.Major.Should().Be(expectedMajor);
        result.Minor.Should().Be(expectedMinor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("not-a-version")]
    [InlineData("abc")]
    public void Create_WithInvalidVersion_ShouldReturnDefaultVersion(string input)
    {
        // Act
        var result = _creator.Create(input);

        // Assert
        result.Major.Should().Be(1);
        result.Minor.Should().Be(1);
    }

    [Fact]
    public void Create_WithVersionContainingExtraNumbers_ShouldParse()
    {
        // Act
        var result = _creator.Create("1.2.3.4");

        // Assert
        // Version.TryParse should handle this
        result.Should().NotBeNull();
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IVersionCreator>();
    }
}

/// <summary>
/// Tests for the <see cref="HttpVersionPolicyCreator"/> class.
/// </summary>
public class HttpVersionPolicyCreatorTests
{
    private readonly HttpVersionPolicyCreator _creator;

    public HttpVersionPolicyCreatorTests()
    {
        _creator = new HttpVersionPolicyCreator();
    }

    [Fact]
    public void Create_WithRequestVersionExact_ShouldReturnRequestVersionExact()
    {
        // Act
        var result = _creator.Create(VersionPolicies.RequestVersionExact);

        // Assert
        result.Should().Be(HttpVersionPolicy.RequestVersionExact);
    }

    [Fact]
    public void Create_WithRequestVersionOrHigher_ShouldReturnRequestVersionOrHigher()
    {
        // Act
        var result = _creator.Create(VersionPolicies.RequestVersionOrHigher);

        // Assert
        result.Should().Be(HttpVersionPolicy.RequestVersionOrHigher);
    }

    [Fact]
    public void Create_WithRequestVersionOrLower_ShouldReturnRequestVersionOrLower()
    {
        // Act
        var result = _creator.Create(VersionPolicies.RequestVersionOrLower);

        // Assert
        result.Should().Be(HttpVersionPolicy.RequestVersionOrLower);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("UnknownPolicy")]
    public void Create_WithInvalidPolicy_ShouldReturnRequestVersionOrLower(string input)
    {
        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().Be(HttpVersionPolicy.RequestVersionOrLower);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IVersionPolicyCreator>();
    }
}

/// <summary>
/// Tests for the <see cref="VersionPolicies"/> constants class.
/// </summary>
public class VersionPoliciesTests
{
    [Fact]
    public void RequestVersionExact_ShouldBeCorrectValue()
    {
        // Assert
        VersionPolicies.RequestVersionExact.Should().Be("RequestVersionExact");
    }

    [Fact]
    public void RequestVersionOrLower_ShouldBeCorrectValue()
    {
        // Assert
        VersionPolicies.RequestVersionOrLower.Should().Be("RequestVersionOrLower");
    }

    [Fact]
    public void RequestVersionOrHigher_ShouldBeCorrectValue()
    {
        // Assert
        VersionPolicies.RequestVersionOrHigher.Should().Be("RequestVersionOrHigher");
    }
}
