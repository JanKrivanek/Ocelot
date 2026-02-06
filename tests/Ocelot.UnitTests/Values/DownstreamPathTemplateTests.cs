using FluentAssertions;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Values;

/// <summary>
/// Tests for the <see cref="DownstreamPathTemplate"/> class.
/// </summary>
public class DownstreamPathTemplateTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidTemplate_ShouldStoreValue()
    {
        // Arrange
        const string template = "/api/products/{productId}";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be(template);
    }

    [Fact]
    public void Constructor_WithEmptyTemplate_ShouldStoreEmptyString()
    {
        // Arrange
        const string template = "";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be(string.Empty);
    }

    [Fact]
    public void Constructor_WithNullTemplate_ShouldStoreNull()
    {
        // Arrange
        string template = null;

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithWhitespaceTemplate_ShouldStoreWhitespace()
    {
        // Arrange
        const string template = "   ";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be("   ");
    }

    #endregion

    #region Value Property Tests

    [Theory]
    [InlineData("/api/v1/{userId}")]
    [InlineData("/products/{id}/details")]
    [InlineData("/orders/{orderId}/items/{itemId}")]
    [InlineData("/")]
    [InlineData("{everything}")]
    public void Value_WithVariousTemplates_ShouldReturnExactTemplate(string template)
    {
        // Arrange
        var pathTemplate = new DownstreamPathTemplate(template);

        // Act
        var result = pathTemplate.Value;

        // Assert
        result.Should().Be(template);
    }

    [Fact]
    public void Value_ShouldBeReadOnly()
    {
        // Arrange
        var pathTemplate = new DownstreamPathTemplate("/api/{id}");

        // Act & Assert - Property should only have a getter
        var propertyInfo = typeof(DownstreamPathTemplate).GetProperty(nameof(DownstreamPathTemplate.Value));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Value_WithMultiplePlaceholders_ShouldPreservePlaceholders()
    {
        // Arrange
        const string template = "/api/{version}/users/{userId}/orders/{orderId}";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be(template);
    }

    [Fact]
    public void Value_WithCatchAllPlaceholder_ShouldPreservePlaceholder()
    {
        // Arrange
        const string template = "/api/{everything}";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be(template);
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_WithValidTemplate_ShouldReturnValue()
    {
        // Arrange
        const string template = "/api/products/{id}";
        var pathTemplate = new DownstreamPathTemplate(template);

        // Act
        var result = pathTemplate.ToString();

        // Assert
        result.Should().Be(template);
    }

    [Fact]
    public void ToString_WithEmptyTemplate_ShouldReturnEmptyString()
    {
        // Arrange
        var pathTemplate = new DownstreamPathTemplate("");

        // Act
        var result = pathTemplate.ToString();

        // Assert
        result.Should().Be(string.Empty);
    }

    [Fact]
    public void ToString_WithNullTemplate_ShouldReturnEmptyString()
    {
        // Arrange
        var pathTemplate = new DownstreamPathTemplate(null);

        // Act
        var result = pathTemplate.ToString();

        // Assert
        result.Should().Be(string.Empty);
    }

    [Theory]
    [InlineData("/api/v1")]
    [InlineData("/products/{productId}")]
    [InlineData("/users/{id}/profile")]
    public void ToString_WithVariousTemplates_ShouldReturnExactValue(string template)
    {
        // Arrange
        var pathTemplate = new DownstreamPathTemplate(template);

        // Act
        var result = pathTemplate.ToString();

        // Assert
        result.Should().Be(template);
    }

    [Fact]
    public void ToString_ShouldBeSameAsValue_WhenValueIsNotNull()
    {
        // Arrange
        const string template = "/api/test/{param}";
        var pathTemplate = new DownstreamPathTemplate(template);

        // Act & Assert
        pathTemplate.ToString().Should().Be(pathTemplate.Value);
    }

    #endregion

    #region Multiple Instance Tests

    [Fact]
    public void TwoInstances_WithSameTemplate_ShouldHaveEqualValues()
    {
        // Arrange
        const string template = "/api/test/{id}";
        var template1 = new DownstreamPathTemplate(template);
        var template2 = new DownstreamPathTemplate(template);

        // Act & Assert
        template1.Value.Should().Be(template2.Value);
        template1.ToString().Should().Be(template2.ToString());
    }

    [Fact]
    public void TwoInstances_WithDifferentTemplates_ShouldHaveDifferentValues()
    {
        // Arrange
        var template1 = new DownstreamPathTemplate("/api/v1/{id}");
        var template2 = new DownstreamPathTemplate("/api/v2/{id}");

        // Act & Assert
        template1.Value.Should().NotBe(template2.Value);
        template1.ToString().Should().NotBe(template2.ToString());
    }

    #endregion

    #region Edge Case Tests

    [Fact]
    public void Constructor_WithSpecialCharacters_ShouldPreserveCharacters()
    {
        // Arrange
        const string template = "/api/search?q={query}&page={page}";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be(template);
        pathTemplate.ToString().Should().Be(template);
    }

    [Fact]
    public void Constructor_WithEncodedCharacters_ShouldPreserveEncoding()
    {
        // Arrange
        const string template = "/api/items/{name%20encoded}";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be(template);
    }

    [Fact]
    public void Constructor_WithUnicodeCharacters_ShouldPreserveUnicode()
    {
        // Arrange
        const string template = "/api/café/{名前}";

        // Act
        var pathTemplate = new DownstreamPathTemplate(template);

        // Assert
        pathTemplate.Value.Should().Be(template);
        pathTemplate.ToString().Should().Be(template);
    }

    #endregion
}
