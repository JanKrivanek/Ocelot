using FluentAssertions;
using Ocelot.Values;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.Values;

/// <summary>
/// Tests for the <see cref="UpstreamHeaderTemplate"/> class.
/// </summary>
public class UpstreamHeaderTemplateTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidTemplateAndOriginalValue_ShouldStoreValues()
    {
        // Arrange
        const string template = "^Bearer .+$";
        const string originalValue = "Bearer {token}";

        // Act
        var headerTemplate = new UpstreamHeaderTemplate(template, originalValue);

        // Assert
        headerTemplate.Template.Should().Be(template);
        headerTemplate.OriginalValue.Should().Be(originalValue);
    }

    [Fact]
    public void Constructor_WithValidTemplate_ShouldCreateRegexPattern()
    {
        // Arrange
        const string template = "^Bearer .+$";

        // Act
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Assert
        headerTemplate.Pattern.Should().NotBeNull();
        headerTemplate.Pattern.Should().BeOfType<Regex>();
    }

    [Fact]
    public void Constructor_WithNullTemplate_ShouldCreateFallbackPattern()
    {
        // Arrange
        string template = null;

        // Act
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Assert
        headerTemplate.Template.Should().BeNull();
        headerTemplate.Pattern.Should().NotBeNull();
        // The fallback pattern is "$^" which matches nothing
        headerTemplate.Pattern.ToString().Should().Be("$^");
    }

    [Fact]
    public void Constructor_WithEmptyTemplate_ShouldCreateEmptyPattern()
    {
        // Arrange
        const string template = "";

        // Act
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Assert
        headerTemplate.Template.Should().Be(string.Empty);
        headerTemplate.Pattern.Should().NotBeNull();
        // Empty string pattern matches empty string at any position
    }

    [Fact]
    public void Constructor_WithNullOriginalValue_ShouldStoreNull()
    {
        // Arrange
        string originalValue = null;

        // Act
        var headerTemplate = new UpstreamHeaderTemplate("template", originalValue);

        // Assert
        headerTemplate.OriginalValue.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyOriginalValue_ShouldStoreEmptyString()
    {
        // Arrange
        const string originalValue = "";

        // Act
        var headerTemplate = new UpstreamHeaderTemplate("template", originalValue);

        // Assert
        headerTemplate.OriginalValue.Should().Be(string.Empty);
    }

    [Fact]
    public void Constructor_WithBothNullValues_ShouldStoreNullsAndCreateFallbackPattern()
    {
        // Arrange & Act
        var headerTemplate = new UpstreamHeaderTemplate(null, null);

        // Assert
        headerTemplate.Template.Should().BeNull();
        headerTemplate.OriginalValue.Should().BeNull();
        headerTemplate.Pattern.Should().NotBeNull();
    }

    #endregion

    #region Pattern Tests - Regex Matching

    [Fact]
    public void Pattern_WithSimpleRegex_ShouldMatchCorrectly()
    {
        // Arrange
        const string template = "^Bearer .+$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("Bearer abc123").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("Basic abc123").Should().BeFalse();
    }

    [Fact]
    public void Pattern_WithExactMatchRegex_ShouldMatchExactly()
    {
        // Arrange
        const string template = "^application/json$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("application/json").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("application/xml").Should().BeFalse();
        headerTemplate.Pattern.IsMatch("application/json; charset=utf-8").Should().BeFalse();
    }

    [Fact]
    public void Pattern_WithWildcardRegex_ShouldMatchMultipleValues()
    {
        // Arrange
        const string template = "^application/.*$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("application/json").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("application/xml").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("text/html").Should().BeFalse();
    }

    [Fact]
    public void Pattern_WithCaseInsensitiveFlag_ShouldNotBeCaseInsensitiveByDefault()
    {
        // Arrange - Regex without IgnoreCase flag
        const string template = "^Bearer$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Act & Assert - Should be case sensitive by default
        headerTemplate.Pattern.IsMatch("Bearer").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("bearer").Should().BeFalse();
        headerTemplate.Pattern.IsMatch("BEARER").Should().BeFalse();
    }

    [Fact]
    public void Pattern_WithCaptureGroup_ShouldCaptureValue()
    {
        // Arrange
        const string template = @"^Bearer (?<token>.+)$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Act
        var match = headerTemplate.Pattern.Match("Bearer myToken123");

        // Assert
        match.Success.Should().BeTrue();
        match.Groups["token"].Value.Should().Be("myToken123");
    }

    [Fact]
    public void Pattern_WithFallbackPattern_ShouldMatchEmptyString()
    {
        // Arrange - null template creates fallback "$^" pattern
        var headerTemplate = new UpstreamHeaderTemplate(null, "original");

        // Act & Assert - "$^" pattern with Singleline matches empty string
        // This is because in Singleline mode, $ matches end of string and ^ matches start,
        // and for an empty string, the position is both at start and end simultaneously
        headerTemplate.Pattern.IsMatch("").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("anything").Should().BeFalse();
        headerTemplate.Pattern.IsMatch("Bearer token").Should().BeFalse();
    }

    [Fact]
    public void Pattern_ShouldUseSinglelineOption()
    {
        // Arrange
        const string template = "^.*$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Act & Assert - With Singleline, . matches newlines
        headerTemplate.Pattern.IsMatch("line1\nline2").Should().BeTrue();
    }

    #endregion

    #region Property Tests

    [Fact]
    public void Template_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamHeaderTemplate).GetProperty(nameof(UpstreamHeaderTemplate.Template));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void OriginalValue_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamHeaderTemplate).GetProperty(nameof(UpstreamHeaderTemplate.OriginalValue));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Pattern_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamHeaderTemplate).GetProperty(nameof(UpstreamHeaderTemplate.Pattern));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    #endregion

    #region Real-world Scenario Tests

    [Fact]
    public void Constructor_ForAuthorizationHeader_ShouldMatchBearerTokens()
    {
        // Arrange - Common scenario for routing based on Authorization header
        const string template = @"^Bearer [A-Za-z0-9-_]+\.[A-Za-z0-9-_]+\.[A-Za-z0-9-_]+$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "Bearer {jwt}");

        // Act & Assert - JWT-like format
        headerTemplate.Pattern.IsMatch("Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.dozjgNryP4J3jVmNHl0w5N_XgL0n3I9PlFUP0THsR8U")
            .Should().BeTrue();

        // Invalid - missing parts
        headerTemplate.Pattern.IsMatch("Bearer partial.token")
            .Should().BeFalse();
    }

    [Fact]
    public void Constructor_ForContentTypeHeader_ShouldMatchMediaTypes()
    {
        // Arrange
        const string template = @"^application/(json|xml)$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "application/{format}");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("application/json").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("application/xml").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("application/yaml").Should().BeFalse();
    }

    [Fact]
    public void Constructor_ForVersionHeader_ShouldMatchVersionNumbers()
    {
        // Arrange
        const string template = @"^v[1-9]\d*$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "v{version}");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("v1").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("v2").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("v10").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("v0").Should().BeFalse();
        headerTemplate.Pattern.IsMatch("version1").Should().BeFalse();
    }

    [Fact]
    public void Constructor_ForCustomHeader_ShouldMatchCustomPatterns()
    {
        // Arrange - Route based on custom tenant header
        const string template = @"^tenant-[a-z0-9]+$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "tenant-{id}");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("tenant-abc123").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("tenant-xyz").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("TENANT-abc").Should().BeFalse();
        headerTemplate.Pattern.IsMatch("other-abc123").Should().BeFalse();
    }

    [Fact]
    public void Constructor_ForAcceptHeader_ShouldMatchComplexMediaTypes()
    {
        // Arrange
        const string template = @"^application/vnd\.api\+json.*$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "application/vnd.api+json");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("application/vnd.api+json").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("application/vnd.api+json; version=1").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("application/json").Should().BeFalse();
    }

    #endregion

    #region Edge Case Tests

    [Fact]
    public void Constructor_WithSpecialRegexCharacters_ShouldHandleCorrectly()
    {
        // Arrange - Template contains escaped special characters
        const string template = @"^\[test\]$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "[test]");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("[test]").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("test").Should().BeFalse();
    }

    [Fact]
    public void Constructor_WithDotAll_ShouldMatchMultilineContent()
    {
        // Arrange - Using Singleline mode (. matches \n)
        const string template = "^start.*end$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "start{content}end");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("start\nmiddle\nend").Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithComplexPattern_ShouldCompileSuccessfully()
    {
        // Arrange
        const string template = @"^(?:(?:[A-Za-z]+):\/\/)?(?:[A-Za-z0-9.-]+)(?::\d+)?(?:\/[^\s]*)?$";
        const string originalValue = "{url}";

        // Act
        var headerTemplate = new UpstreamHeaderTemplate(template, originalValue);

        // Assert
        headerTemplate.Pattern.Should().NotBeNull();
        headerTemplate.Pattern.IsMatch("http://example.com:8080/path").Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithWhitespaceTemplate_ShouldCreatePattern()
    {
        // Arrange
        const string template = "   ";

        // Act
        var headerTemplate = new UpstreamHeaderTemplate(template, "original");

        // Assert
        headerTemplate.Template.Should().Be("   ");
        headerTemplate.Pattern.Should().NotBeNull();
        headerTemplate.Pattern.IsMatch("   ").Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithUnicodePattern_ShouldMatchUnicodeCharacters()
    {
        // Arrange
        const string template = @"^日本語.*$";
        var headerTemplate = new UpstreamHeaderTemplate(template, "日本語{value}");

        // Act & Assert
        headerTemplate.Pattern.IsMatch("日本語テスト").Should().BeTrue();
        headerTemplate.Pattern.IsMatch("English").Should().BeFalse();
    }

    #endregion

    #region Multiple Instance Tests

    [Fact]
    public void TwoInstances_WithSameTemplate_ShouldHaveDifferentPatternInstances()
    {
        // Arrange
        const string template = "^test$";
        var headerTemplate1 = new UpstreamHeaderTemplate(template, "original1");
        var headerTemplate2 = new UpstreamHeaderTemplate(template, "original2");

        // Act & Assert - Each instance creates its own Regex
        headerTemplate1.Pattern.Should().NotBeSameAs(headerTemplate2.Pattern);
        headerTemplate1.Pattern.ToString().Should().Be(headerTemplate2.Pattern.ToString());
    }

    [Fact]
    public void TwoInstances_WithSameValues_ShouldHaveEqualProperties()
    {
        // Arrange
        const string template = "^test$";
        const string original = "original";
        var headerTemplate1 = new UpstreamHeaderTemplate(template, original);
        var headerTemplate2 = new UpstreamHeaderTemplate(template, original);

        // Act & Assert
        headerTemplate1.Template.Should().Be(headerTemplate2.Template);
        headerTemplate1.OriginalValue.Should().Be(headerTemplate2.OriginalValue);
    }

    #endregion
}
