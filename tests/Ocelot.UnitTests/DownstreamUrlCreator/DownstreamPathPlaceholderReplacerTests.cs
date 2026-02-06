using FluentAssertions;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.DownstreamUrlCreator;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.DownstreamUrlCreator;

/// <summary>
/// Tests for <see cref="DownstreamPathPlaceholderReplacer"/>.
/// </summary>
public class DownstreamPathPlaceholderReplacerTests
{
    private readonly DownstreamPathPlaceholderReplacer _replacer;

    public DownstreamPathPlaceholderReplacerTests()
    {
        _replacer = new DownstreamPathPlaceholderReplacer();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Arrange & Act
        var replacer = new DownstreamPathPlaceholderReplacer();

        // Assert
        replacer.Should().NotBeNull();
    }

    #endregion

    #region Replace - No Placeholders Tests

    [Fact]
    public void Replace_WithNoPlaceholders_ShouldReturnOriginalPath()
    {
        // Arrange
        var template = "/api/test";
        var placeholders = new List<PlaceholderNameAndValue>();

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Should().NotBeNull();
        result.Value.Should().Be("/api/test");
    }

    [Fact]
    public void Replace_WithEmptyTemplate_ShouldReturnEmptyPath()
    {
        // Arrange
        var template = "";
        var placeholders = new List<PlaceholderNameAndValue>();

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("");
    }

    [Fact]
    public void Replace_WithRootPath_ShouldReturnRootPath()
    {
        // Arrange
        var template = "/";
        var placeholders = new List<PlaceholderNameAndValue>();

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/");
    }

    #endregion

    #region Replace - Single Placeholder Tests

    [Fact]
    public void Replace_WithSinglePlaceholder_ShouldReplacePlaceholder()
    {
        // Arrange
        var template = "/api/{id}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/123");
    }

    [Fact]
    public void Replace_WithPlaceholderAtStart_ShouldReplace()
    {
        // Arrange
        var template = "/{service}/api";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{service}", "users")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/users/api");
    }

    [Fact]
    public void Replace_WithPlaceholderAtEnd_ShouldReplace()
    {
        // Arrange
        var template = "/api/resources/{resourceId}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{resourceId}", "456")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/resources/456");
    }

    #endregion

    #region Replace - Multiple Placeholders Tests

    [Fact]
    public void Replace_WithMultiplePlaceholders_ShouldReplaceAll()
    {
        // Arrange
        var template = "/api/users/{userId}/orders/{orderId}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{userId}", "user-1"),
            new PlaceholderNameAndValue("{orderId}", "order-42")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/users/user-1/orders/order-42");
    }

    [Fact]
    public void Replace_WithThreePlaceholders_ShouldReplaceAll()
    {
        // Arrange
        var template = "/api/{org}/{project}/{item}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{org}", "acme"),
            new PlaceholderNameAndValue("{project}", "alpha"),
            new PlaceholderNameAndValue("{item}", "123")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/acme/alpha/123");
    }

    [Fact]
    public void Replace_WithConsecutivePlaceholders_ShouldReplaceAll()
    {
        // Arrange
        var template = "/{a}/{b}/{c}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{a}", "1"),
            new PlaceholderNameAndValue("{b}", "2"),
            new PlaceholderNameAndValue("{c}", "3")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/1/2/3");
    }

    #endregion

    #region Replace - Special Values Tests

    [Fact]
    public void Replace_WithEmptyValue_ShouldReplaceWithEmpty()
    {
        // Arrange
        var template = "/api/{param}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{param}", "")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/");
    }

    [Fact]
    public void Replace_WithSpecialCharactersInValue_ShouldReplace()
    {
        // Arrange
        var template = "/api/{param}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{param}", "test-value_123")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/test-value_123");
    }

    [Fact]
    public void Replace_WithGuidValue_ShouldReplace()
    {
        // Arrange
        var guid = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";
        var template = "/api/items/{itemId}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{itemId}", guid)
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be($"/api/items/{guid}");
    }

    [Fact]
    public void Replace_WithSlashInValue_ShouldPreserveSlash()
    {
        // Arrange
        var template = "/api/{path}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{path}", "some/nested/path")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/some/nested/path");
    }

    [Fact]
    public void Replace_WithEncodedValue_ShouldPreserveEncoding()
    {
        // Arrange
        var template = "/api/{param}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{param}", "hello%20world")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/hello%20world");
    }

    #endregion

    #region Replace - Query String Tests

    [Fact]
    public void Replace_WithQueryStringInTemplate_ShouldReplacePlaceholders()
    {
        // Arrange
        var template = "/api/test?id={id}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/test?id=123");
    }

    [Fact]
    public void Replace_WithMultipleQueryPlaceholders_ShouldReplaceAll()
    {
        // Arrange
        var template = "/api/test?id={id}&name={name}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123"),
            new PlaceholderNameAndValue("{name}", "test")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/test?id=123&name=test");
    }

    [Fact]
    public void Replace_WithBothPathAndQueryPlaceholders_ShouldReplaceAll()
    {
        // Arrange
        var template = "/api/users/{userId}?format={format}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{userId}", "user-1"),
            new PlaceholderNameAndValue("{format}", "json")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/users/user-1?format=json");
    }

    #endregion

    #region Replace - Same Placeholder Multiple Times Tests

    [Fact]
    public void Replace_WithSamePlaceholderMultipleTimes_ShouldReplaceAll()
    {
        // Arrange
        var template = "/api/{id}/items/{id}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/123/items/123");
    }

    #endregion

    #region Replace - Unused Placeholders Tests

    [Fact]
    public void Replace_WithExtraPlaceholders_ShouldIgnoreUnused()
    {
        // Arrange
        var template = "/api/{id}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123"),
            new PlaceholderNameAndValue("{unused}", "value") // This placeholder is not in template
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/123");
    }

    [Fact]
    public void Replace_WithMissingPlaceholder_ShouldLeavePlaceholderInPath()
    {
        // Arrange
        var template = "/api/{id}";
        var placeholders = new List<PlaceholderNameAndValue>(); // No placeholders provided

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/{id}");
    }

    #endregion

    #region Replace - Return Type Tests

    [Fact]
    public void Replace_ShouldReturnDownstreamPath()
    {
        // Arrange
        var template = "/api/test";
        var placeholders = new List<PlaceholderNameAndValue>();

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Should().BeOfType<DownstreamPath>();
    }

    [Fact]
    public void Replace_DownstreamPath_ShouldHaveValueProperty()
    {
        // Arrange
        var template = "/api/{id}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "test")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().NotBeNull();
    }

    #endregion

    #region Replace - Complex Scenarios Tests

    [Fact]
    public void Replace_WithComplexPath_ShouldReplaceCorrectly()
    {
        // Arrange
        var template = "/api/v1/organizations/{orgId}/projects/{projectId}/tasks/{taskId}/comments/{commentId}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{orgId}", "org-acme"),
            new PlaceholderNameAndValue("{projectId}", "proj-alpha"),
            new PlaceholderNameAndValue("{taskId}", "task-1"),
            new PlaceholderNameAndValue("{commentId}", "comment-99")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/v1/organizations/org-acme/projects/proj-alpha/tasks/task-1/comments/comment-99");
    }

    [Fact]
    public void Replace_WithHeaderPlaceholders_ShouldReplaceCorrectly()
    {
        // Arrange
        var template = "/api/{tenant}/resources";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{tenant}", "acme-corp") // This would come from header
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/acme-corp/resources");
    }

    #endregion

    #region Replace - Order of Placeholders Tests

    [Fact]
    public void Replace_WithPlaceholdersInDifferentOrder_ShouldStillReplaceCorrectly()
    {
        // Arrange
        var template = "/api/{first}/{second}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{second}", "2"),
            new PlaceholderNameAndValue("{first}", "1")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/1/2");
    }

    #endregion

    #region Replace - Long Values Tests

    [Fact]
    public void Replace_WithVeryLongValue_ShouldHandle()
    {
        // Arrange
        var longValue = new string('a', 10000);
        var template = "/api/{param}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{param}", longValue)
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be($"/api/{longValue}");
        result.Value.Length.Should().Be(5 + longValue.Length); // "/api/" + longValue
    }

    #endregion

    #region Replace - Numeric Values Tests

    [Fact]
    public void Replace_WithIntegerValue_ShouldReplace()
    {
        // Arrange
        var template = "/api/items/{id}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "42")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/items/42");
    }

    [Fact]
    public void Replace_WithDecimalValue_ShouldReplace()
    {
        // Arrange
        var template = "/api/price/{price}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{price}", "19.99")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/price/19.99");
    }

    [Fact]
    public void Replace_WithNegativeValue_ShouldReplace()
    {
        // Arrange
        var template = "/api/offset/{offset}";
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{offset}", "-10")
        };

        // Act
        var result = _replacer.Replace(template, placeholders);

        // Assert
        result.Value.Should().Be("/api/offset/-10");
    }

    #endregion
}
