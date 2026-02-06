using FluentAssertions;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Values;

/// <summary>
/// Tests for the <see cref="DownstreamPath"/> class.
/// </summary>
public class DownstreamPathTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidPath_ShouldStoreValue()
    {
        // Arrange
        const string path = "/api/products/123";

        // Act
        var downstreamPath = new DownstreamPath(path);

        // Assert
        downstreamPath.Value.Should().Be(path);
    }

    [Fact]
    public void Constructor_WithEmptyPath_ShouldStoreEmptyString()
    {
        // Arrange
        const string path = "";

        // Act
        var downstreamPath = new DownstreamPath(path);

        // Assert
        downstreamPath.Value.Should().Be(string.Empty);
    }

    [Fact]
    public void Constructor_WithNullPath_ShouldStoreNull()
    {
        // Arrange
        string path = null;

        // Act
        var downstreamPath = new DownstreamPath(path);

        // Assert
        downstreamPath.Value.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithWhitespacePath_ShouldStoreWhitespace()
    {
        // Arrange
        const string path = "   ";

        // Act
        var downstreamPath = new DownstreamPath(path);

        // Assert
        downstreamPath.Value.Should().Be("   ");
    }

    #endregion

    #region Value Property Tests

    [Theory]
    [InlineData("/api/v1/users")]
    [InlineData("/products/{id}")]
    [InlineData("/orders/2024/items")]
    [InlineData("/")]
    [InlineData("api/without/leading/slash")]
    public void Value_WithVariousPaths_ShouldReturnExactPath(string path)
    {
        // Arrange
        var downstreamPath = new DownstreamPath(path);

        // Act
        var result = downstreamPath.Value;

        // Assert
        result.Should().Be(path);
    }

    [Fact]
    public void Value_ShouldBeReadOnly()
    {
        // Arrange
        var downstreamPath = new DownstreamPath("/api/test");

        // Act & Assert - Property should only have a getter
        var propertyInfo = typeof(DownstreamPath).GetProperty(nameof(DownstreamPath.Value));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Value_WithSpecialCharacters_ShouldPreserveCharacters()
    {
        // Arrange
        const string path = "/api/search?q=test&page=1";

        // Act
        var downstreamPath = new DownstreamPath(path);

        // Assert
        downstreamPath.Value.Should().Be(path);
    }

    [Fact]
    public void Value_WithEncodedCharacters_ShouldPreserveEncoding()
    {
        // Arrange
        const string path = "/api/items/hello%20world";

        // Act
        var downstreamPath = new DownstreamPath(path);

        // Assert
        downstreamPath.Value.Should().Be(path);
    }

    [Fact]
    public void Value_WithUnicodeCharacters_ShouldPreserveUnicode()
    {
        // Arrange
        const string path = "/api/café/日本語";

        // Act
        var downstreamPath = new DownstreamPath(path);

        // Assert
        downstreamPath.Value.Should().Be(path);
    }

    #endregion

    #region Multiple Instance Tests

    [Fact]
    public void TwoInstances_WithSamePath_ShouldHaveEqualValues()
    {
        // Arrange
        const string path = "/api/test";
        var path1 = new DownstreamPath(path);
        var path2 = new DownstreamPath(path);

        // Act & Assert
        path1.Value.Should().Be(path2.Value);
    }

    [Fact]
    public void TwoInstances_WithDifferentPaths_ShouldHaveDifferentValues()
    {
        // Arrange
        var path1 = new DownstreamPath("/api/v1");
        var path2 = new DownstreamPath("/api/v2");

        // Act & Assert
        path1.Value.Should().NotBe(path2.Value);
    }

    #endregion
}
