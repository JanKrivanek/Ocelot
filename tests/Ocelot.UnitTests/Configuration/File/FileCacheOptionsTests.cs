using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileCacheOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileCacheOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetTtlSecondsToNull()
    {
        // Act
        var sut = new FileCacheOptions();

        // Assert
        sut.TtlSeconds.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetRegionToNull()
    {
        // Act
        var sut = new FileCacheOptions();

        // Assert
        sut.Region.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetHeaderToNull()
    {
        // Act
        var sut = new FileCacheOptions();

        // Assert
        sut.Header.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetEnableContentHashingToNull()
    {
        // Act
        var sut = new FileCacheOptions();

        // Assert
        sut.EnableContentHashing.Should().BeNull();
    }

    [Fact]
    public void TtlConstructor_ShouldSetTtlSeconds()
    {
        // Act
        var sut = new FileCacheOptions(60);

        // Assert
        sut.TtlSeconds.Should().Be(60);
    }

    [Fact]
    public void TtlConstructor_ShouldNotSetOtherProperties()
    {
        // Act
        var sut = new FileCacheOptions(60);

        // Assert
        sut.Region.Should().BeNull();
        sut.Header.Should().BeNull();
        sut.EnableContentHashing.Should().BeNull();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileCacheOptions
        {
            TtlSeconds = 120,
            Region = "TestRegion",
            Header = "X-Cache",
            EnableContentHashing = true
        };

        // Act
        var copy = new FileCacheOptions(original);

        // Assert
        copy.TtlSeconds.Should().Be(120);
        copy.Region.Should().Be("TestRegion");
        copy.Header.Should().Be("X-Cache");
        copy.EnableContentHashing.Should().BeTrue();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyNullValues()
    {
        // Arrange
        var original = new FileCacheOptions
        {
            TtlSeconds = null,
            Region = null,
            Header = null,
            EnableContentHashing = null
        };

        // Act
        var copy = new FileCacheOptions(original);

        // Assert
        copy.TtlSeconds.Should().BeNull();
        copy.Region.Should().BeNull();
        copy.Header.Should().BeNull();
        copy.EnableContentHashing.Should().BeNull();
    }

    [Fact]
    public void TtlSeconds_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileCacheOptions();

        // Act
        sut.TtlSeconds = 300;

        // Assert
        sut.TtlSeconds.Should().Be(300);
    }

    [Fact]
    public void TtlSeconds_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileCacheOptions { TtlSeconds = 60 };

        // Act
        sut.TtlSeconds = null;

        // Assert
        sut.TtlSeconds.Should().BeNull();
    }

    [Fact]
    public void TtlSeconds_ShouldSupportZero()
    {
        // Arrange
        var sut = new FileCacheOptions();

        // Act
        sut.TtlSeconds = 0;

        // Assert
        sut.TtlSeconds.Should().Be(0);
    }

    [Fact]
    public void Region_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileCacheOptions();

        // Act
        sut.Region = "MyRegion";

        // Assert
        sut.Region.Should().Be("MyRegion");
    }

    [Fact]
    public void Region_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileCacheOptions { Region = "Test" };

        // Act
        sut.Region = null;

        // Assert
        sut.Region.Should().BeNull();
    }

    [Fact]
    public void Region_ShouldSupportEmptyString()
    {
        // Arrange
        var sut = new FileCacheOptions();

        // Act
        sut.Region = string.Empty;

        // Assert
        sut.Region.Should().BeEmpty();
    }

    [Fact]
    public void Header_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileCacheOptions();

        // Act
        sut.Header = "X-Custom-Cache-Key";

        // Assert
        sut.Header.Should().Be("X-Custom-Cache-Key");
    }

    [Fact]
    public void Header_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileCacheOptions { Header = "Test" };

        // Act
        sut.Header = null;

        // Assert
        sut.Header.Should().BeNull();
    }

    [Fact]
    public void EnableContentHashing_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileCacheOptions();

        // Act
        sut.EnableContentHashing = true;

        // Assert
        sut.EnableContentHashing.Should().BeTrue();
    }

    [Fact]
    public void EnableContentHashing_ShouldSupportFalse()
    {
        // Arrange
        var sut = new FileCacheOptions();

        // Act
        sut.EnableContentHashing = false;

        // Assert
        sut.EnableContentHashing.Should().BeFalse();
    }

    [Fact]
    public void EnableContentHashing_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileCacheOptions { EnableContentHashing = true };

        // Act
        sut.EnableContentHashing = null;

        // Assert
        sut.EnableContentHashing.Should().BeNull();
    }
}
