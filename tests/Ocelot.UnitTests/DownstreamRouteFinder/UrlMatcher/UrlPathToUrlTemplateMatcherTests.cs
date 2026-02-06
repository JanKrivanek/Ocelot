using FluentAssertions;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Values;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.DownstreamRouteFinder.UrlMatcher;

/// <summary>
/// Tests for <see cref="RegExUrlMatcher"/> which is the implementation of <see cref="IUrlPathToUrlTemplateMatcher"/>.
/// Named as UrlPathToUrlTemplateMatcherTests as per specification.
/// </summary>
public class UrlPathToUrlTemplateMatcherTests
{
    private readonly RegExUrlMatcher _matcher;

    public UrlPathToUrlTemplateMatcherTests()
    {
        _matcher = new RegExUrlMatcher();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Arrange & Act
        var matcher = new RegExUrlMatcher();

        // Assert
        matcher.Should().NotBeNull();
    }

    #endregion

    #region Match - Basic Matching Tests

    [Fact]
    public void Match_WithExactMatchingPath_ShouldReturnTrue()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var pathTemplate = CreatePathTemplate("^/api/test$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Should().NotBeNull();
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithNonMatchingPath_ShouldReturnFalse()
    {
        // Arrange
        var upstreamPath = "/api/other";
        var pathTemplate = CreatePathTemplate("^/api/test$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeFalse();
    }

    [Fact]
    public void Match_WithEmptyPath_ShouldMatchEmptyTemplate()
    {
        // Arrange
        var upstreamPath = "";
        var pathTemplate = CreatePathTemplate("^$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithRootPath_ShouldMatchRootTemplate()
    {
        // Arrange
        var upstreamPath = "/";
        var pathTemplate = CreatePathTemplate("^/$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    #endregion

    #region Match - Placeholder Matching Tests

    [Fact]
    public void Match_WithPlaceholderInPath_ShouldMatchAnyValue()
    {
        // Arrange
        var upstreamPath = "/api/123";
        var pathTemplate = CreatePathTemplate("^/api/[^/]+$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithMultiplePlaceholders_ShouldMatchCorrectly()
    {
        // Arrange
        var upstreamPath = "/api/users/123/orders/456";
        var pathTemplate = CreatePathTemplate("^/api/users/[^/]+/orders/[^/]+$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithCatchAllPlaceholder_ShouldMatchAnyPath()
    {
        // Arrange
        var upstreamPath = "/api/any/path/here";
        var pathTemplate = CreatePathTemplate("^/api/.*$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    #endregion

    #region Match - Query String Tests

    [Fact]
    public void Match_WithQueryStringNotInTemplate_ShouldIgnoreQueryString()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "?name=value";
        var pathTemplate = CreatePathTemplate("^/api/test$", false);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithQueryStringInTemplate_ShouldIncludeQueryString()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "?name=value";
        var pathTemplate = CreatePathTemplate(@"^/api/test\?name=value$", true);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithQueryStringInTemplateButMissingQuery_ShouldNotMatch()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "";
        var pathTemplate = CreatePathTemplate(@"^/api/test\?name=value$", true);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeFalse();
    }

    [Fact]
    public void Match_WithQueryStringPlaceholder_ShouldMatchAnyQueryValue()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "?name=anything";
        var pathTemplate = CreatePathTemplate(@"^/api/test\?name=.+$", true);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithMultipleQueryParameters_ShouldMatchAll()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "?name=value&other=test";
        var pathTemplate = CreatePathTemplate(@"^/api/test\?name=value&other=test$", true);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    #endregion

    #region Match - Case Sensitivity Tests

    [Theory]
    [InlineData("/api/test", "^/api/test$", true)]
    [InlineData("/API/TEST", "^(?i)/api/test$", true)]
    [InlineData("/Api/Test", "^(?i)/api/test$", true)]
    public void Match_WithCaseVariations_ShouldMatchAccordingToPattern(
        string upstreamPath, string pattern, bool expectedMatch)
    {
        // Arrange
        var pathTemplate = CreatePathTemplate(pattern, false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().Be(expectedMatch);
    }

    #endregion

    #region Match - Special Characters Tests

    [Theory]
    [InlineData("/api/test-path", @"^/api/test\-path$", true)]
    [InlineData("/api/test.path", @"^/api/test\.path$", true)]
    [InlineData("/api/test_path", @"^/api/test_path$", true)]
    public void Match_WithSpecialCharacters_ShouldMatchCorrectly(
        string upstreamPath, string pattern, bool expectedMatch)
    {
        // Arrange
        var pathTemplate = CreatePathTemplate(pattern, false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().Be(expectedMatch);
    }

    [Fact]
    public void Match_WithEncodedCharacters_ShouldMatchCorrectly()
    {
        // Arrange
        var upstreamPath = "/api/test%20path";
        var pathTemplate = CreatePathTemplate(@"^/api/test%20path$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    #endregion

    #region Match - Path Segments Tests

    [Fact]
    public void Match_WithNestedPath_ShouldMatchExactSegments()
    {
        // Arrange
        var upstreamPath = "/api/v1/users/123/profile";
        var pathTemplate = CreatePathTemplate("^/api/v1/users/[^/]+/profile$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithExtraSegment_ShouldNotMatch()
    {
        // Arrange
        var upstreamPath = "/api/test/extra";
        var pathTemplate = CreatePathTemplate("^/api/test$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeFalse();
    }

    [Fact]
    public void Match_WithMissingSegment_ShouldNotMatch()
    {
        // Arrange
        var upstreamPath = "/api";
        var pathTemplate = CreatePathTemplate("^/api/test$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeFalse();
    }

    [Fact]
    public void Match_WithTrailingSlash_ShouldMatchIfTemplateAllows()
    {
        // Arrange
        var upstreamPath = "/api/test/";
        var pathTemplate = CreatePathTemplate("^/api/test/?$", false);

        // Act
        var result = _matcher.Match(upstreamPath, "", pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    #endregion

    #region Match - Complex Patterns Tests

    [Fact]
    public void Match_WithOptionalSegment_ShouldMatchBothCases()
    {
        // Arrange
        var patternWithOptional = CreatePathTemplate("^/api/test(/optional)?$", false);

        // Act
        var resultWithOptional = _matcher.Match("/api/test/optional", "", patternWithOptional);
        var resultWithoutOptional = _matcher.Match("/api/test", "", patternWithOptional);

        // Assert
        resultWithOptional.Match.Should().BeTrue();
        resultWithoutOptional.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WithAlternatives_ShouldMatchAnyAlternative()
    {
        // Arrange
        var patternWithAlternatives = CreatePathTemplate("^/api/(users|customers)$", false);

        // Act
        var resultUsers = _matcher.Match("/api/users", "", patternWithAlternatives);
        var resultCustomers = _matcher.Match("/api/customers", "", patternWithAlternatives);
        var resultOther = _matcher.Match("/api/other", "", patternWithAlternatives);

        // Assert
        resultUsers.Match.Should().BeTrue();
        resultCustomers.Match.Should().BeTrue();
        resultOther.Match.Should().BeFalse();
    }

    #endregion

    #region Match - ContainsQueryString Flag Tests

    [Fact]
    public void Match_WhenContainsQueryStringFalse_ShouldMatchPathOnly()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "?ignored=value";
        var pathTemplate = CreatePathTemplate("^/api/test$", false);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WhenContainsQueryStringTrue_ShouldMatchPathAndQuery()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "?required=value";
        var pathTemplate = CreatePathTemplate(@"^/api/test\?required=value$", true);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeTrue();
    }

    [Fact]
    public void Match_WhenContainsQueryStringTrue_WithDifferentQuery_ShouldNotMatch()
    {
        // Arrange
        var upstreamPath = "/api/test";
        var upstreamQuery = "?different=value";
        var pathTemplate = CreatePathTemplate(@"^/api/test\?required=value$", true);

        // Act
        var result = _matcher.Match(upstreamPath, upstreamQuery, pathTemplate);

        // Assert
        result.Match.Should().BeFalse();
    }

    #endregion

    #region Helper Methods

    private static UpstreamPathTemplate CreatePathTemplate(string pattern, bool containsQueryString)
    {
        var template = new UpstreamPathTemplate(pattern, 1, containsQueryString, pattern);
        template.Pattern = new Regex(pattern);
        return template;
    }

    #endregion
}
