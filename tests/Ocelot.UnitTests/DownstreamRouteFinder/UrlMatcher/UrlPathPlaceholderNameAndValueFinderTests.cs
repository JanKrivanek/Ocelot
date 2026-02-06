using FluentAssertions;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Xunit;

namespace Ocelot.UnitTests.DownstreamRouteFinder.UrlMatcher;

/// <summary>
/// Tests for <see cref="UrlPathPlaceholderNameAndValueFinder"/>.
/// </summary>
public class UrlPathPlaceholderNameAndValueFinderTests
{
    private readonly UrlPathPlaceholderNameAndValueFinder _finder;

    public UrlPathPlaceholderNameAndValueFinderTests()
    {
        _finder = new UrlPathPlaceholderNameAndValueFinder();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Arrange & Act
        var finder = new UrlPathPlaceholderNameAndValueFinder();

        // Assert
        finder.Should().NotBeNull();
    }

    #endregion

    #region Find - No Placeholders Tests

    [Fact]
    public void Find_WithNoPlaceholders_ShouldReturnEmptyList()
    {
        // Arrange
        var path = "/api/test";
        var query = "";
        var pathTemplate = "/api/test";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().BeEmpty();
    }

    [Fact]
    public void Find_WithNoPlaceholders_WithQuery_ShouldReturnEmptyList()
    {
        // Arrange
        var path = "/api/test";
        var query = "?name=value";
        var pathTemplate = "/api/test";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeEmpty();
    }

    #endregion

    #region Find - Single Placeholder Tests

    [Fact]
    public void Find_WithSinglePlaceholder_ShouldExtractValue()
    {
        // Arrange
        var path = "/api/123";
        var query = "";
        var pathTemplate = "/api/{id}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(1);
        result.Data[0].Name.Should().Be("{id}");
        result.Data[0].Value.Should().Be("123");
    }

    [Fact]
    public void Find_WithPlaceholderAtStart_ShouldExtractValue()
    {
        // Arrange
        var path = "/myservice/api";
        var query = "";
        var pathTemplate = "/{service}/api";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{service}" && p.Value == "myservice");
    }

    [Fact]
    public void Find_WithPlaceholderAtEnd_ShouldExtractValue()
    {
        // Arrange
        var path = "/api/test/value";
        var query = "";
        var pathTemplate = "/api/test/{param}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{param}" && p.Value == "value");
    }

    #endregion

    #region Find - Multiple Placeholders Tests

    [Fact]
    public void Find_WithMultiplePlaceholders_ShouldExtractAllValues()
    {
        // Arrange
        var path = "/api/users/123/orders/456";
        var query = "";
        var pathTemplate = "/api/users/{userId}/orders/{orderId}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(2);
        result.Data.Should().Contain(p => p.Name == "{userId}" && p.Value == "123");
        result.Data.Should().Contain(p => p.Name == "{orderId}" && p.Value == "456");
    }

    [Fact]
    public void Find_WithConsecutivePlaceholders_ShouldExtractAllValues()
    {
        // Arrange
        var path = "/api/type1/type2/resource";
        var query = "";
        var pathTemplate = "/api/{type1}/{type2}/resource";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(2);
        result.Data.Should().Contain(p => p.Name == "{type1}" && p.Value == "type1");
        result.Data.Should().Contain(p => p.Name == "{type2}" && p.Value == "type2");
    }

    [Fact]
    public void Find_WithThreePlaceholders_ShouldExtractAllValues()
    {
        // Arrange
        var path = "/api/org/team/user";
        var query = "";
        var pathTemplate = "/api/{org}/{team}/{user}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(3);
        result.Data.Should().Contain(p => p.Name == "{org}" && p.Value == "org");
        result.Data.Should().Contain(p => p.Name == "{team}" && p.Value == "team");
        result.Data.Should().Contain(p => p.Name == "{user}" && p.Value == "user");
    }

    #endregion

    #region Find - Query String Placeholder Tests

    [Fact]
    public void Find_WithQueryPlaceholder_ShouldExtractQueryValue()
    {
        // Arrange
        var path = "/api/test";
        var query = "?name=value";
        var pathTemplate = "/api/test?{query}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        // This is a catch-all query scenario - returns empty value for the placeholder
        result.Data.Should().HaveCount(1);
        result.Data[0].Name.Should().Be("{query}");
        result.Data[0].Value.Should().Be(string.Empty);
    }

    [Fact]
    public void Find_WithCatchAllQuery_ShouldReturnEmptyPlaceholderValue()
    {
        // Arrange
        var path = "/api/test";
        var query = "?any=query&params=here";
        var pathTemplate = "/api/test?{catchAll}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{catchAll}" && p.Value == string.Empty);
    }

    #endregion

    #region Find - Special Characters Tests

    [Fact]
    public void Find_WithSpecialCharactersInPath_ShouldExtractCorrectly()
    {
        // Arrange
        var path = "/api/test-value_123";
        var query = "";
        var pathTemplate = "/api/{param}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{param}" && p.Value == "test-value_123");
    }

    [Fact]
    public void Find_WithDotInPath_ShouldExtractCorrectly()
    {
        // Arrange
        var path = "/api/v1.0";
        var query = "";
        var pathTemplate = "/api/{version}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{version}" && p.Value == "v1.0");
    }

    [Fact]
    public void Find_WithEncodedValue_ShouldExtractEncodedValue()
    {
        // Arrange
        var path = "/api/hello%20world";
        var query = "";
        var pathTemplate = "/api/{param}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{param}" && p.Value == "hello%20world");
    }

    #endregion

    #region Find - Empty/Null Values Tests

    [Fact]
    public void Find_WithEmptyPath_ShouldReturnEmptyList()
    {
        // Arrange
        var path = "";
        var query = "";
        var pathTemplate = "";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeEmpty();
    }

    [Fact]
    public void Find_WithRootPath_ShouldReturnEmptyList()
    {
        // Arrange
        var path = "/";
        var query = "";
        var pathTemplate = "/";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeEmpty();
    }

    #endregion

    #region Find - Case Sensitivity Tests

    [Theory]
    [InlineData("/API/TEST/123", "/api/test/{id}", "123")]
    [InlineData("/Api/Test/123", "/API/TEST/{id}", "123")]
    public void Find_WithDifferentCases_ShouldMatchCaseInsensitively(
        string path, string template, string expectedValue)
    {
        // Arrange & Act
        var result = _finder.Find(path, "", template);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{id}" && p.Value == expectedValue);
    }

    #endregion

    #region Find - Catch-All Path Tests

    [Fact]
    public void Find_WithCatchAllPath_ShouldExtractEntireRemainingPath()
    {
        // Arrange
        var path = "/api/test/some/long/path";
        var query = "";
        var pathTemplate = "/api/test/{everything}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{everything}" && p.Value == "some/long/path");
    }

    [Fact]
    public void Find_WithCatchAllPathAndTrailingSlash_ShouldExtractPath()
    {
        // Arrange
        var path = "/api/catch-all-path/";
        var query = "";
        var pathTemplate = "/api/{catchall}/";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{catchall}" && p.Value == "catch-all-path");
    }

    #endregion

    #region Find - Query And Path Placeholder Tests

    [Fact]
    public void Find_WithBothPathAndQueryPlaceholders_ShouldExtractBoth()
    {
        // Arrange
        var path = "/api/users/123";
        var query = "?format=json";
        var pathTemplate = "/api/users/{id}?format={format}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(2);
        result.Data.Should().Contain(p => p.Name == "{id}" && p.Value == "123");
        result.Data.Should().Contain(p => p.Name == "{format}" && p.Value == "json");
    }

    #endregion

    #region Find - Complex Patterns Tests

    [Fact]
    public void Find_WithComplexPattern_ShouldExtractAllPlaceholders()
    {
        // Arrange
        var path = "/v2/orgs/acme/projects/myproject/tasks/task-1";
        var query = "";
        var pathTemplate = "/v2/orgs/{org}/projects/{project}/tasks/{taskId}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(3);
        result.Data.Should().Contain(p => p.Name == "{org}" && p.Value == "acme");
        result.Data.Should().Contain(p => p.Name == "{project}" && p.Value == "myproject");
        result.Data.Should().Contain(p => p.Name == "{taskId}" && p.Value == "task-1");
    }

    [Fact]
    public void Find_WithMixedStaticAndDynamicSegments_ShouldExtractPlaceholders()
    {
        // Arrange
        var path = "/api/v1/users/admin/permissions/read";
        var query = "";
        var pathTemplate = "/api/v1/users/{role}/permissions/{permission}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(2);
        result.Data.Should().Contain(p => p.Name == "{role}" && p.Value == "admin");
        result.Data.Should().Contain(p => p.Name == "{permission}" && p.Value == "read");
    }

    #endregion

    #region Find - Numeric and GUID Values Tests

    [Fact]
    public void Find_WithGuidValue_ShouldExtractGuid()
    {
        // Arrange
        var guid = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";
        var path = $"/api/items/{guid}";
        var query = "";
        var pathTemplate = "/api/items/{itemId}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{itemId}" && p.Value == guid);
    }

    [Fact]
    public void Find_WithLargeNumericValue_ShouldExtractValue()
    {
        // Arrange
        var path = "/api/items/9223372036854775807";
        var query = "";
        var pathTemplate = "/api/items/{id}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().ContainSingle(p => p.Name == "{id}" && p.Value == "9223372036854775807");
    }

    #endregion

    #region Find - Return Type Tests

    [Fact]
    public void Find_ShouldReturnOkResponse()
    {
        // Arrange
        var path = "/api/test";
        var query = "";
        var pathTemplate = "/api/test";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
    }

    [Fact]
    public void Find_PlaceholderNameAndValue_ShouldHaveCorrectFormat()
    {
        // Arrange
        var path = "/api/123";
        var query = "";
        var pathTemplate = "/api/{id}";

        // Act
        var result = _finder.Find(path, query, pathTemplate);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data[0].Name.Should().StartWith("{");
        result.Data[0].Name.Should().EndWith("}");
    }

    #endregion
}
