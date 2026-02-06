using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Cache;

/// <summary>
/// Tests for <see cref="CacheOptions"/>.
/// </summary>
public class CacheOptionsTests
{
    #region Constructor Tests - Default

    [Fact]
    public void DefaultConstructor_ShouldCreateWithDefaults()
    {
        // Arrange & Act
        var options = new CacheOptions(null, null, null, null);

        // Assert
        options.TtlSeconds.Should().Be(CacheOptions.NoSeconds);
        options.Region.Should().BeNull();
        options.Header.Should().Be(CacheOptions.Oc_Cache_Control);
        options.EnableContentHashing.Should().BeFalse();
    }

    #endregion

    #region Constructor Tests - Parameterized

    [Fact]
    public void Constructor_WithTtlSeconds_ShouldSetTtlSeconds()
    {
        // Arrange
        const int expectedTtl = 60;

        // Act
        var options = new CacheOptions(expectedTtl, "region", null, null);

        // Assert
        options.TtlSeconds.Should().Be(expectedTtl);
    }

    [Fact]
    public void Constructor_WithNullTtlSeconds_ShouldUseNoSeconds()
    {
        // Arrange & Act
        var options = new CacheOptions(null, "region", null, null);

        // Assert
        options.TtlSeconds.Should().Be(CacheOptions.NoSeconds);
    }

    [Fact]
    public void Constructor_WithRegion_ShouldSetRegion()
    {
        // Arrange
        const string expectedRegion = "custom-region";

        // Act
        var options = new CacheOptions(60, expectedRegion, null, null);

        // Assert
        options.Region.Should().Be(expectedRegion);
    }

    [Fact]
    public void Constructor_WithNullRegion_ShouldSetNullRegion()
    {
        // Arrange & Act
        var options = new CacheOptions(60, null, null, null);

        // Assert
        options.Region.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithHeader_ShouldSetHeader()
    {
        // Arrange
        const string expectedHeader = "X-Custom-Header";

        // Act
        var options = new CacheOptions(60, "region", expectedHeader, null);

        // Assert
        options.Header.Should().Be(expectedHeader);
    }

    [Fact]
    public void Constructor_WithNullHeader_ShouldUseOcCacheControl()
    {
        // Arrange & Act
        var options = new CacheOptions(60, "region", null, null);

        // Assert
        options.Header.Should().Be(CacheOptions.Oc_Cache_Control);
    }

    [Fact]
    public void Constructor_WithEmptyHeader_ShouldUseOcCacheControl()
    {
        // Arrange & Act
        var options = new CacheOptions(60, "region", "", null);

        // Assert
        options.Header.Should().Be(CacheOptions.Oc_Cache_Control);
    }

    [Fact]
    public void Constructor_WithWhitespaceHeader_ShouldUseOcCacheControl()
    {
        // Arrange & Act
        var options = new CacheOptions(60, "region", "   ", null);

        // Assert
        options.Header.Should().Be(CacheOptions.Oc_Cache_Control);
    }

    [Fact]
    public void Constructor_WithEnableContentHashingTrue_ShouldSetEnableContentHashing()
    {
        // Arrange & Act
        var options = new CacheOptions(60, "region", null, true);

        // Assert
        options.EnableContentHashing.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithEnableContentHashingFalse_ShouldSetEnableContentHashing()
    {
        // Arrange & Act
        var options = new CacheOptions(60, "region", null, false);

        // Assert
        options.EnableContentHashing.Should().BeFalse();
    }

    [Fact]
    public void Constructor_WithNullEnableContentHashing_ShouldDefaultToFalse()
    {
        // Arrange & Act
        var options = new CacheOptions(60, "region", null, null);

        // Assert
        options.EnableContentHashing.Should().BeFalse();
    }

    #endregion

    #region Constructor Tests - FileCacheOptions

    [Fact]
    public void Constructor_FromFileCacheOptions_ShouldCopyValues()
    {
        // Arrange
        var fileCacheOptions = new FileCacheOptions
        {
            TtlSeconds = 120,
            Region = "file-region",
            Header = "X-File-Header",
            EnableContentHashing = true
        };

        // Act
        var options = new CacheOptions(fileCacheOptions, "default-region");

        // Assert
        options.TtlSeconds.Should().Be(120);
        options.Region.Should().Be("file-region");
        options.Header.Should().Be("X-File-Header");
        options.EnableContentHashing.Should().BeTrue();
    }

    [Fact]
    public void Constructor_FromFileCacheOptions_EmptyRegion_ShouldUseDefaultRegion()
    {
        // Arrange
        var fileCacheOptions = new FileCacheOptions
        {
            TtlSeconds = 60,
            Region = "",
            Header = null,
            EnableContentHashing = false
        };

        // Act
        var options = new CacheOptions(fileCacheOptions, "default-region");

        // Assert
        options.Region.Should().Be("default-region");
    }

    [Fact]
    public void Constructor_FromFileCacheOptions_NullRegion_ShouldUseDefaultRegion()
    {
        // Arrange
        var fileCacheOptions = new FileCacheOptions
        {
            TtlSeconds = 60,
            Region = null,
            Header = null,
            EnableContentHashing = null
        };

        // Act
        var options = new CacheOptions(fileCacheOptions, "default-region");

        // Assert
        options.Region.Should().Be("default-region");
    }

    [Fact]
    public void Constructor_FromFileCacheOptions_WhitespaceRegion_ShouldUseDefaultRegion()
    {
        // Arrange
        var fileCacheOptions = new FileCacheOptions
        {
            TtlSeconds = 60,
            Region = "   ",
            Header = null,
            EnableContentHashing = null
        };

        // Act
        var options = new CacheOptions(fileCacheOptions, "default-region");

        // Assert
        options.Region.Should().Be("default-region");
    }

    [Fact]
    public void Constructor_FromFileCacheOptions_NullEnableContentHashing_ShouldDefaultToFalse()
    {
        // Arrange
        var fileCacheOptions = new FileCacheOptions
        {
            TtlSeconds = 60,
            Region = "region",
            Header = null,
            EnableContentHashing = null
        };

        // Act
        var options = new CacheOptions(fileCacheOptions, "default-region");

        // Assert
        options.EnableContentHashing.Should().BeFalse();
    }

    #endregion

    #region UseCache Property Tests

    [Fact]
    public void UseCache_WhenTtlIsPositive_ShouldReturnTrue()
    {
        // Arrange
        var options = new CacheOptions(60, "region", null, null);

        // Act
        var useCache = options.UseCache;

        // Assert
        useCache.Should().BeTrue();
    }

    [Fact]
    public void UseCache_WhenTtlIsZero_ShouldReturnFalse()
    {
        // Arrange
        var options = new CacheOptions(0, "region", null, null);

        // Act
        var useCache = options.UseCache;

        // Assert
        useCache.Should().BeFalse();
    }

    [Fact]
    public void UseCache_WhenTtlIsNull_ShouldReturnFalse()
    {
        // Arrange
        var options = new CacheOptions(null, "region", null, null);

        // Act
        var useCache = options.UseCache;

        // Assert
        useCache.Should().BeFalse();
    }

    [Fact]
    public void UseCache_WhenTtlIsNegative_ShouldReturnFalse()
    {
        // Arrange
        var options = new CacheOptions(-1, "region", null, null);

        // Act
        var useCache = options.UseCache;

        // Assert
        useCache.Should().BeFalse();
    }

    [Fact]
    public void UseCache_WhenTtlIsOne_ShouldReturnTrue()
    {
        // Arrange
        var options = new CacheOptions(1, "region", null, null);

        // Act
        var useCache = options.UseCache;

        // Assert
        useCache.Should().BeTrue();
    }

    #endregion

    #region Constants Tests

    [Fact]
    public void NoSeconds_ShouldBeZero()
    {
        // Assert
        CacheOptions.NoSeconds.Should().Be(0);
    }

    [Fact]
    public void Oc_Cache_Control_ShouldBeCorrectValue()
    {
        // Assert
        CacheOptions.Oc_Cache_Control.Should().Be("OC-Cache-Control");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithVeryLargeTtl_ShouldStoreLargeTtl()
    {
        // Arrange
        const int largeTtl = int.MaxValue;

        // Act
        var options = new CacheOptions(largeTtl, "region", null, null);

        // Assert
        options.TtlSeconds.Should().Be(largeTtl);
        options.UseCache.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithVerySmallTtl_ShouldStoreSmallTtl()
    {
        // Arrange
        const int smallTtl = 1;

        // Act
        var options = new CacheOptions(smallTtl, "region", null, null);

        // Assert
        options.TtlSeconds.Should().Be(smallTtl);
        options.UseCache.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithSpecialCharactersInRegion_ShouldStoreRegion()
    {
        // Arrange
        const string specialRegion = "region/with:special@chars#123";

        // Act
        var options = new CacheOptions(60, specialRegion, null, null);

        // Assert
        options.Region.Should().Be(specialRegion);
    }

    [Fact]
    public void Constructor_WithSpecialCharactersInHeader_ShouldStoreHeader()
    {
        // Arrange
        const string specialHeader = "X-Special-Header_123";

        // Act
        var options = new CacheOptions(60, "region", specialHeader, null);

        // Assert
        options.Header.Should().Be(specialHeader);
    }

    [Fact]
    public void Constructor_AllNullParameters_ShouldUseDefaults()
    {
        // Arrange & Act
        var options = new CacheOptions(null, null, null, null);

        // Assert
        options.TtlSeconds.Should().Be(0);
        options.Region.Should().BeNull();
        options.Header.Should().Be(CacheOptions.Oc_Cache_Control);
        options.EnableContentHashing.Should().BeFalse();
        options.UseCache.Should().BeFalse();
    }

    #endregion
}
