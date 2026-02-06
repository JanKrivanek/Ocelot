using FluentAssertions;
using Ocelot.Values;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.Values;

/// <summary>
/// Tests for the <see cref="UpstreamPathTemplate"/> class.
/// </summary>
public class UpstreamPathTemplateTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithAllParameters_ShouldStoreAllValues()
    {
        // Arrange
        const string template = "^/api/users/.*$";
        const int priority = 1;
        const bool containsQueryString = true;
        const string originalValue = "/api/users/{id}";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, priority, containsQueryString, originalValue);

        // Assert
        pathTemplate.Template.Should().Be(template);
        pathTemplate.Priority.Should().Be(priority);
        pathTemplate.ContainsQueryString.Should().BeTrue();
        pathTemplate.OriginalValue.Should().Be(originalValue);
    }

    [Fact]
    public void Constructor_WithNullTemplate_ShouldStoreNull()
    {
        // Arrange
        string template = null;

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, 0, false, "original");

        // Assert
        pathTemplate.Template.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyTemplate_ShouldStoreEmptyString()
    {
        // Arrange
        const string template = "";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, 0, false, "original");

        // Assert
        pathTemplate.Template.Should().Be(string.Empty);
    }

    [Fact]
    public void Constructor_WithNullOriginalValue_ShouldStoreNull()
    {
        // Arrange
        string originalValue = null;

        // Act
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, originalValue);

        // Assert
        pathTemplate.OriginalValue.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithZeroPriority_ShouldStoreZero()
    {
        // Arrange & Act
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, "original");

        // Assert
        pathTemplate.Priority.Should().Be(0);
    }

    [Fact]
    public void Constructor_WithNegativePriority_ShouldStoreNegativeValue()
    {
        // Arrange & Act
        var pathTemplate = new UpstreamPathTemplate("template", -1, false, "original");

        // Assert
        pathTemplate.Priority.Should().Be(-1);
    }

    [Fact]
    public void Constructor_WithContainsQueryStringTrue_ShouldStoreTrue()
    {
        // Arrange & Act
        var pathTemplate = new UpstreamPathTemplate("template", 0, true, "original");

        // Assert
        pathTemplate.ContainsQueryString.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithContainsQueryStringFalse_ShouldStoreFalse()
    {
        // Arrange & Act
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, "original");

        // Assert
        pathTemplate.ContainsQueryString.Should().BeFalse();
    }

    #endregion

    #region Pattern Property Tests

    [Fact]
    public void Pattern_WhenSetWithValidRegex_ShouldReturnSetValue()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, "original");
        var regex = new Regex("^/api/.*$");

        // Act
        pathTemplate.Pattern = regex;

        // Assert
        pathTemplate.Pattern.Should().BeSameAs(regex);
    }

    [Fact]
    public void Pattern_WhenSetWithNull_ShouldReturnFallbackPattern()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, "original");

        // Act
        pathTemplate.Pattern = null;

        // Assert
        pathTemplate.Pattern.Should().NotBeNull();
        pathTemplate.Pattern.ToString().Should().Be("$^");
    }

    [Fact]
    public void Pattern_WhenTemplateIsNull_ShouldReturnFallbackPattern()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate(null, 0, false, "original");
        var regex = new Regex("^/api/.*$");

        // Act
        pathTemplate.Pattern = regex;

        // Assert
        pathTemplate.Pattern.Should().NotBeNull();
        pathTemplate.Pattern.ToString().Should().Be("$^");
    }

    [Fact]
    public void Pattern_WhenTemplateIsNullAndPatternIsNull_ShouldReturnFallbackPattern()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate(null, 0, false, "original");

        // Act
        pathTemplate.Pattern = null;

        // Assert
        pathTemplate.Pattern.Should().NotBeNull();
        pathTemplate.Pattern.ToString().Should().Be("$^");
    }

    [Fact]
    public void Pattern_WhenTemplateHasValueAndPatternSet_ShouldReturnSetPattern()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate("^/api$", 0, false, "/api");
        var regex = new Regex("^/api$");

        // Act
        pathTemplate.Pattern = regex;

        // Assert
        pathTemplate.Pattern.Should().BeSameAs(regex);
    }

    [Fact]
    public void Pattern_InitialValue_ShouldBeNull()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, "original");

        // Act
        var pattern = pathTemplate.Pattern;

        // Assert
        pattern.Should().BeNull();
    }

    [Fact]
    public void Pattern_FallbackPattern_ShouldMatchEmptyString()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate(null, 0, false, "original");
        pathTemplate.Pattern = null; // Will use fallback

        // Act & Assert - "$^" pattern with Singleline matches empty string
        // This is because in Singleline mode, $ matches end of string and ^ matches start,
        // and for an empty string, the position is both at start and end simultaneously
        pathTemplate.Pattern.IsMatch("").Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api").Should().BeFalse();
        pathTemplate.Pattern.IsMatch("anything").Should().BeFalse();
    }

    #endregion

    #region Property Read-Only Tests

    [Fact]
    public void Template_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamPathTemplate).GetProperty(nameof(UpstreamPathTemplate.Template));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Priority_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamPathTemplate).GetProperty(nameof(UpstreamPathTemplate.Priority));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void ContainsQueryString_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamPathTemplate).GetProperty(nameof(UpstreamPathTemplate.ContainsQueryString));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void OriginalValue_ShouldBeReadOnly()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamPathTemplate).GetProperty(nameof(UpstreamPathTemplate.OriginalValue));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().BeNull();
    }

    [Fact]
    public void Pattern_ShouldHaveGetterAndSetter()
    {
        // Arrange & Assert
        var propertyInfo = typeof(UpstreamPathTemplate).GetProperty(nameof(UpstreamPathTemplate.Pattern));
        propertyInfo.Should().NotBeNull();
        propertyInfo.GetMethod.Should().NotBeNull();
        propertyInfo.SetMethod.Should().NotBeNull();
    }

    #endregion

    #region Real-world Scenario Tests

    [Fact]
    public void Constructor_ForStaticPath_ShouldStoreCorrectly()
    {
        // Arrange
        const string template = "^/api/health$";
        const int priority = 0;
        const bool containsQueryString = false;
        const string originalValue = "/api/health";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, priority, containsQueryString, originalValue);
        pathTemplate.Pattern = new Regex(template);

        // Assert
        pathTemplate.Pattern.IsMatch("/api/health").Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api/health/").Should().BeFalse();
    }

    [Fact]
    public void Constructor_ForPathWithPlaceholder_ShouldStoreCorrectly()
    {
        // Arrange
        const string template = @"^/api/users/(?<id>\d+)$";
        const int priority = 1;
        const bool containsQueryString = false;
        const string originalValue = "/api/users/{id}";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, priority, containsQueryString, originalValue);
        pathTemplate.Pattern = new Regex(template);

        // Assert
        pathTemplate.Pattern.IsMatch("/api/users/123").Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api/users/abc").Should().BeFalse();
        pathTemplate.Pattern.Match("/api/users/456").Groups["id"].Value.Should().Be("456");
    }

    [Fact]
    public void Constructor_ForPathWithQueryString_ShouldStoreCorrectly()
    {
        // Arrange
        const string template = @"^/api/search\?q=(.+)$";
        const int priority = 2;
        const bool containsQueryString = true;
        const string originalValue = "/api/search?q={query}";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, priority, containsQueryString, originalValue);
        pathTemplate.Pattern = new Regex(template);

        // Assert
        pathTemplate.ContainsQueryString.Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api/search?q=test").Should().BeTrue();
    }

    [Fact]
    public void Constructor_ForCatchAllPath_ShouldStoreCorrectly()
    {
        // Arrange
        const string template = @"^/api/(?<everything>.*)$";
        const int priority = 100; // Low priority (catch-all)
        const bool containsQueryString = false;
        const string originalValue = "/api/{everything}";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, priority, containsQueryString, originalValue);
        pathTemplate.Pattern = new Regex(template);

        // Assert
        pathTemplate.Pattern.IsMatch("/api/").Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api/users/123/orders").Should().BeTrue();
        pathTemplate.Pattern.Match("/api/anything/here").Groups["everything"].Value.Should().Be("anything/here");
    }

    [Fact]
    public void PriorityOrdering_HigherPriorityShouldBePreferred()
    {
        // Arrange - Multiple templates with different priorities
        var specificRoute = new UpstreamPathTemplate("^/api/users/admin$", 0, false, "/api/users/admin");
        var parameterRoute = new UpstreamPathTemplate("^/api/users/\\d+$", 1, false, "/api/users/{id}");
        var catchAllRoute = new UpstreamPathTemplate("^/api/.*$", 2, false, "/api/{everything}");

        // Assert - Lower priority number = higher priority
        specificRoute.Priority.Should().BeLessThan(parameterRoute.Priority);
        parameterRoute.Priority.Should().BeLessThan(catchAllRoute.Priority);
    }

    #endregion

    #region Edge Case Tests

    [Theory]
    [InlineData("^/api/v1/users$", 0)]
    [InlineData("^/api/v[1-9]/users$", 1)]
    [InlineData("^/api/.*/users$", 2)]
    public void Constructor_WithVariousPriorities_ShouldStoreCorrectly(string template, int priority)
    {
        // Act
        var pathTemplate = new UpstreamPathTemplate(template, priority, false, "original");

        // Assert
        pathTemplate.Priority.Should().Be(priority);
    }

    [Fact]
    public void Constructor_WithMaxIntPriority_ShouldStore()
    {
        // Arrange & Act
        var pathTemplate = new UpstreamPathTemplate("template", int.MaxValue, false, "original");

        // Assert
        pathTemplate.Priority.Should().Be(int.MaxValue);
    }

    [Fact]
    public void Constructor_WithMinIntPriority_ShouldStore()
    {
        // Arrange & Act
        var pathTemplate = new UpstreamPathTemplate("template", int.MinValue, false, "original");

        // Assert
        pathTemplate.Priority.Should().Be(int.MinValue);
    }

    [Fact]
    public void Constructor_WithSpecialCharactersInTemplate_ShouldPreserve()
    {
        // Arrange
        const string template = @"^/api/items/\[special\]$";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, 0, false, "/api/items/[special]");
        pathTemplate.Pattern = new Regex(template);

        // Assert
        pathTemplate.Template.Should().Be(template);
        pathTemplate.Pattern.IsMatch("/api/items/[special]").Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithUnicodeInTemplate_ShouldPreserve()
    {
        // Arrange
        const string template = "^/api/日本語/.*$";
        const string originalValue = "/api/日本語/{path}";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, 0, false, originalValue);
        pathTemplate.Pattern = new Regex(template);

        // Assert
        pathTemplate.Template.Should().Be(template);
        pathTemplate.OriginalValue.Should().Be(originalValue);
        pathTemplate.Pattern.IsMatch("/api/日本語/test").Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithWhitespaceInTemplate_ShouldPreserve()
    {
        // Arrange
        const string template = "   ";

        // Act
        var pathTemplate = new UpstreamPathTemplate(template, 0, false, "original");

        // Assert
        pathTemplate.Template.Should().Be("   ");
    }

    [Fact]
    public void Pattern_SetMultipleTimes_ShouldUpdateValue()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, "original");
        var regex1 = new Regex("^/api/v1$");
        var regex2 = new Regex("^/api/v2$");

        // Act
        pathTemplate.Pattern = regex1;
        var firstPattern = pathTemplate.Pattern;
        pathTemplate.Pattern = regex2;
        var secondPattern = pathTemplate.Pattern;

        // Assert
        firstPattern.ToString().Should().Be("^/api/v1$");
        secondPattern.ToString().Should().Be("^/api/v2$");
    }

    [Fact]
    public void Pattern_SetThenSetNull_ShouldReturnFallback()
    {
        // Arrange
        var pathTemplate = new UpstreamPathTemplate("template", 0, false, "original");
        var regex = new Regex("^/api$");

        // Act
        pathTemplate.Pattern = regex;
        pathTemplate.Pattern = null;

        // Assert
        pathTemplate.Pattern.ToString().Should().Be("$^");
    }

    #endregion

    #region Multiple Instance Tests

    [Fact]
    public void TwoInstances_WithSameValues_ShouldHaveEqualProperties()
    {
        // Arrange
        const string template = "^/api/test$";
        const int priority = 5;
        const bool containsQueryString = true;
        const string originalValue = "/api/test";

        var pathTemplate1 = new UpstreamPathTemplate(template, priority, containsQueryString, originalValue);
        var pathTemplate2 = new UpstreamPathTemplate(template, priority, containsQueryString, originalValue);

        // Act & Assert
        pathTemplate1.Template.Should().Be(pathTemplate2.Template);
        pathTemplate1.Priority.Should().Be(pathTemplate2.Priority);
        pathTemplate1.ContainsQueryString.Should().Be(pathTemplate2.ContainsQueryString);
        pathTemplate1.OriginalValue.Should().Be(pathTemplate2.OriginalValue);
    }

    [Fact]
    public void TwoInstances_WithDifferentPriorities_ShouldHaveDifferentPriorities()
    {
        // Arrange
        var pathTemplate1 = new UpstreamPathTemplate("template", 1, false, "original");
        var pathTemplate2 = new UpstreamPathTemplate("template", 2, false, "original");

        // Act & Assert
        pathTemplate1.Priority.Should().NotBe(pathTemplate2.Priority);
    }

    #endregion

    #region Integration with Pattern Usage

    [Fact]
    public void FullWorkflow_CreateTemplateSetPatternMatchPath()
    {
        // Arrange
        const string originalPath = "/api/products/{productId}/reviews/{reviewId}";
        const string regexTemplate = @"^/api/products/(?<productId>\d+)/reviews/(?<reviewId>\d+)$";

        var pathTemplate = new UpstreamPathTemplate(regexTemplate, 1, false, originalPath);
        pathTemplate.Pattern = new Regex(regexTemplate);

        // Act
        var testPath = "/api/products/123/reviews/456";
        var match = pathTemplate.Pattern.Match(testPath);

        // Assert
        match.Success.Should().BeTrue();
        match.Groups["productId"].Value.Should().Be("123");
        match.Groups["reviewId"].Value.Should().Be("456");
    }

    [Fact]
    public void FullWorkflow_CatchAllWithQueryString()
    {
        // Arrange
        const string originalPath = "/api/{version}/{rest}?{query}";
        const string regexTemplate = @"^/api/v\d+/.*$";

        var pathTemplate = new UpstreamPathTemplate(regexTemplate, 10, true, originalPath);
        pathTemplate.Pattern = new Regex(regexTemplate);

        // Assert
        pathTemplate.ContainsQueryString.Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api/v1/users").Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api/v2/orders/123").Should().BeTrue();
        pathTemplate.Pattern.IsMatch("/api/latest/test").Should().BeFalse();
    }

    #endregion
}
