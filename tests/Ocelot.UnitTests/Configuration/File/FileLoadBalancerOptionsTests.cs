using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileLoadBalancerOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileLoadBalancerOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetAllPropertiesToNull()
    {
        // Act
        var sut = new FileLoadBalancerOptions();

        // Assert
        sut.Expiry.Should().BeNull();
        sut.Key.Should().BeNull();
        sut.Type.Should().BeNull();
    }

    [Fact]
    public void TypeConstructor_ShouldSetType()
    {
        // Act
        var sut = new FileLoadBalancerOptions("RoundRobin");

        // Assert
        sut.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void TypeConstructor_ShouldNotSetOtherProperties()
    {
        // Act
        var sut = new FileLoadBalancerOptions("LeastConnection");

        // Assert
        sut.Expiry.Should().BeNull();
        sut.Key.Should().BeNull();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileLoadBalancerOptions
        {
            Expiry = 60000,
            Key = "custom-key",
            Type = "CookieSticky"
        };

        // Act
        var copy = new FileLoadBalancerOptions(original);

        // Assert
        copy.Expiry.Should().Be(original.Expiry);
        copy.Key.Should().Be(original.Key);
        copy.Type.Should().Be(original.Type);
    }

    [Fact]
    public void CopyConstructor_ShouldCopyNullValues()
    {
        // Arrange
        var original = new FileLoadBalancerOptions();

        // Act
        var copy = new FileLoadBalancerOptions(original);

        // Assert
        copy.Expiry.Should().BeNull();
        copy.Key.Should().BeNull();
        copy.Type.Should().BeNull();
    }

    [Fact]
    public void Expiry_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions();

        // Act
        sut.Expiry = 120000;

        // Assert
        sut.Expiry.Should().Be(120000);
    }

    [Fact]
    public void Expiry_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions { Expiry = 60000 };

        // Act
        sut.Expiry = null;

        // Assert
        sut.Expiry.Should().BeNull();
    }

    [Fact]
    public void Expiry_ShouldSupportZero()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions();

        // Act
        sut.Expiry = 0;

        // Assert
        sut.Expiry.Should().Be(0);
    }

    [Fact]
    public void Key_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions();

        // Act
        sut.Key = "session-key";

        // Assert
        sut.Key.Should().Be("session-key");
    }

    [Fact]
    public void Key_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions { Key = "test" };

        // Act
        sut.Key = null;

        // Assert
        sut.Key.Should().BeNull();
    }

    [Fact]
    public void Key_ShouldSupportEmptyString()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions();

        // Act
        sut.Key = string.Empty;

        // Assert
        sut.Key.Should().BeEmpty();
    }

    [Fact]
    public void Type_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions();

        // Act
        sut.Type = "RoundRobin";

        // Assert
        sut.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void Type_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions { Type = "test" };

        // Act
        sut.Type = null;

        // Assert
        sut.Type.Should().BeNull();
    }

    [Fact]
    public void Type_ShouldSupportEmptyString()
    {
        // Arrange
        var sut = new FileLoadBalancerOptions();

        // Act
        sut.Type = string.Empty;

        // Assert
        sut.Type.Should().BeEmpty();
    }

    [Theory]
    [InlineData("RoundRobin")]
    [InlineData("LeastConnection")]
    [InlineData("CookieSticky")]
    [InlineData("NoLoadBalancer")]
    public void Type_ShouldSupportCommonLoadBalancerTypes(string type)
    {
        // Arrange
        var sut = new FileLoadBalancerOptions();

        // Act
        sut.Type = type;

        // Assert
        sut.Type.Should().Be(type);
    }
}
