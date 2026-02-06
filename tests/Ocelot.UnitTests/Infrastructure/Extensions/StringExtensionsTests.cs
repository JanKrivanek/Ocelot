using FluentAssertions;
using Ocelot.Infrastructure.Extensions;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.Extensions;

/// <summary>
/// Tests for the StringExtensions class.
/// </summary>
public class StringExtensionsTests
{
    #region IsEmpty Tests

    [Fact]
    public void IsEmpty_WithNull_ShouldReturnTrue()
    {
        // Arrange
        string str = null;

        // Act
        var result = str.IsEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_WithEmptyString_ShouldReturnTrue()
    {
        // Arrange
        var str = string.Empty;

        // Act
        var result = str.IsEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_WithWhitespace_ShouldReturnTrue()
    {
        // Arrange
        var str = "   ";

        // Act
        var result = str.IsEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_WithTabs_ShouldReturnTrue()
    {
        // Arrange
        var str = "\t\t";

        // Act
        var result = str.IsEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_WithNewLines_ShouldReturnTrue()
    {
        // Arrange
        var str = "\n\r\n";

        // Act
        var result = str.IsEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_WithNonEmptyString_ShouldReturnFalse()
    {
        // Arrange
        var str = "hello";

        // Act
        var result = str.IsEmpty();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsEmpty_WithWhitespaceAndText_ShouldReturnFalse()
    {
        // Arrange
        var str = "  hello  ";

        // Act
        var result = str.IsEmpty();

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region IsNotEmpty Tests

    [Fact]
    public void IsNotEmpty_WithNull_ShouldReturnFalse()
    {
        // Arrange
        string str = null;

        // Act
        var result = str.IsNotEmpty();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsNotEmpty_WithEmptyString_ShouldReturnFalse()
    {
        // Arrange
        var str = string.Empty;

        // Act
        var result = str.IsNotEmpty();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsNotEmpty_WithWhitespace_ShouldReturnFalse()
    {
        // Arrange
        var str = "   ";

        // Act
        var result = str.IsNotEmpty();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsNotEmpty_WithNonEmptyString_ShouldReturnTrue()
    {
        // Arrange
        var str = "hello";

        // Act
        var result = str.IsNotEmpty();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsNotEmpty_IsOppositeOfIsEmpty()
    {
        // Arrange
        var testStrings = new[] { null, "", "   ", "\t", "hello", "  hello  " };

        // Act & Assert
        foreach (var str in testStrings)
        {
            str.IsNotEmpty().Should().Be(!str.IsEmpty());
        }
    }

    #endregion

    #region IfEmpty Tests

    [Fact]
    public void IfEmpty_WithNull_ShouldReturnDefault()
    {
        // Arrange
        string str = null;

        // Act
        var result = str.IfEmpty("default");

        // Assert
        result.Should().Be("default");
    }

    [Fact]
    public void IfEmpty_WithEmptyString_ShouldReturnDefault()
    {
        // Arrange
        var str = string.Empty;

        // Act
        var result = str.IfEmpty("default");

        // Assert
        result.Should().Be("default");
    }

    [Fact]
    public void IfEmpty_WithWhitespace_ShouldReturnDefault()
    {
        // Arrange
        var str = "   ";

        // Act
        var result = str.IfEmpty("default");

        // Assert
        result.Should().Be("default");
    }

    [Fact]
    public void IfEmpty_WithNonEmptyString_ShouldReturnOriginal()
    {
        // Arrange
        var str = "original";

        // Act
        var result = str.IfEmpty("default");

        // Assert
        result.Should().Be("original");
    }

    [Fact]
    public void IfEmpty_WithNullDefault_ShouldReturnNull()
    {
        // Arrange
        string str = null;

        // Act
        var result = str.IfEmpty(null);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region TrimPrefix Tests

    [Fact]
    public void TrimPrefix_WithMatchingPrefix_ShouldRemovePrefix()
    {
        // Arrange
        var str = "prefixvalue";

        // Act
        var result = str.TrimPrefix("prefix");

        // Assert
        result.Should().Be("value");
    }

    [Fact]
    public void TrimPrefix_WithNoMatchingPrefix_ShouldReturnOriginal()
    {
        // Arrange
        var str = "value";

        // Act
        var result = str.TrimPrefix("prefix");

        // Assert
        result.Should().Be("value");
    }

    [Fact]
    public void TrimPrefix_WithMultipleOccurrences_ShouldRemoveAll()
    {
        // Arrange
        var str = "///path/to/file";

        // Act
        var result = str.TrimPrefix("/");

        // Assert
        result.Should().Be("path/to/file");
    }

    [Fact]
    public void TrimPrefix_WithNullSource_ShouldReturnNull()
    {
        // Arrange
        string str = null;

        // Act
        var result = str.TrimPrefix("prefix");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void TrimPrefix_WithEmptyPrefix_ShouldReturnOriginal()
    {
        // Arrange
        var str = "value";

        // Act
        var result = str.TrimPrefix("");

        // Assert
        result.Should().Be("value");
    }

    [Fact]
    public void TrimPrefix_WithNullPrefix_ShouldReturnOriginal()
    {
        // Arrange
        var str = "value";

        // Act
        var result = str.TrimPrefix(null);

        // Assert
        result.Should().Be("value");
    }

    [Fact]
    public void TrimPrefix_CaseSensitive_ShouldNotRemoveDifferentCase()
    {
        // Arrange
        var str = "PREFIXvalue";

        // Act
        var result = str.TrimPrefix("prefix"); // Default is Ordinal (case-sensitive)

        // Assert
        result.Should().Be("PREFIXvalue");
    }

    [Fact]
    public void TrimPrefix_CaseInsensitive_ShouldRemoveDifferentCase()
    {
        // Arrange
        var str = "PREFIXvalue";

        // Act
        var result = str.TrimPrefix("prefix", StringComparison.OrdinalIgnoreCase);

        // Assert
        result.Should().Be("value");
    }

    [Fact]
    public void TrimPrefix_WithEntireStringAsPrefix_ShouldReturnEmpty()
    {
        // Arrange
        var str = "prefixprefix";

        // Act
        var result = str.TrimPrefix("prefix");

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void TrimPrefix_WithPrefixLongerThanString_ShouldReturnOriginal()
    {
        // Arrange
        var str = "ab";

        // Act
        var result = str.TrimPrefix("abc");

        // Assert
        result.Should().Be("ab");
    }

    #endregion

    #region Slash Constant Tests

    [Fact]
    public void Slash_ShouldBeForwardSlash()
    {
        // Assert
        StringExtensions.Slash.Should().Be('/');
    }

    #endregion

    #region LastCharAsForwardSlash Tests

    [Fact]
    public void LastCharAsForwardSlash_WithoutTrailingSlash_ShouldAddSlash()
    {
        // Arrange
        var str = "path/to/directory";

        // Act
        var result = str.LastCharAsForwardSlash();

        // Assert
        result.Should().Be("path/to/directory/");
    }

    [Fact]
    public void LastCharAsForwardSlash_WithTrailingSlash_ShouldReturnOriginal()
    {
        // Arrange
        var str = "path/to/directory/";

        // Act
        var result = str.LastCharAsForwardSlash();

        // Assert
        result.Should().Be("path/to/directory/");
    }

    [Fact]
    public void LastCharAsForwardSlash_WithEmptyString_ShouldAddSlash()
    {
        // Arrange
        var str = "";

        // Act
        var result = str.LastCharAsForwardSlash();

        // Assert
        result.Should().Be("/");
    }

    [Fact]
    public void LastCharAsForwardSlash_WithOnlySlash_ShouldReturnSlash()
    {
        // Arrange
        var str = "/";

        // Act
        var result = str.LastCharAsForwardSlash();

        // Assert
        result.Should().Be("/");
    }

    [Fact]
    public void LastCharAsForwardSlash_WithBackslash_ShouldAddForwardSlash()
    {
        // Arrange
        var str = "path\\to\\directory";

        // Act
        var result = str.LastCharAsForwardSlash();

        // Assert
        result.Should().Be("path\\to\\directory/");
    }

    [Fact]
    public void LastCharAsForwardSlash_WithUrl_ShouldWork()
    {
        // Arrange
        var str = "https://api.example.com/v1";

        // Act
        var result = str.LastCharAsForwardSlash();

        // Assert
        result.Should().Be("https://api.example.com/v1/");
    }

    #endregion

    #region Plural Tests (int)

    [Fact]
    public void Plural_IntCount_WithOne_ShouldReturnEmpty()
    {
        // Arrange
        int count = 1;

        // Act
        var result = count.Plural();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Plural_IntCount_WithZero_ShouldReturnS()
    {
        // Arrange
        int count = 0;

        // Act
        var result = count.Plural();

        // Assert
        result.Should().Be("s");
    }

    [Fact]
    public void Plural_IntCount_WithTwo_ShouldReturnS()
    {
        // Arrange
        int count = 2;

        // Act
        var result = count.Plural();

        // Assert
        result.Should().Be("s");
    }

    [Fact]
    public void Plural_IntCount_WithNegative_ShouldReturnS()
    {
        // Arrange
        int count = -1;

        // Act
        var result = count.Plural();

        // Assert
        result.Should().Be("s");
    }

    [Fact]
    public void Plural_IntCount_WithLargeNumber_ShouldReturnS()
    {
        // Arrange
        int count = 1000000;

        // Act
        var result = count.Plural();

        // Assert
        result.Should().Be("s");
    }

    #endregion

    #region Plural Tests (string, int)

    [Fact]
    public void Plural_StringCount_WithOne_ShouldReturnOriginal()
    {
        // Arrange
        var word = "item";
        int count = 1;

        // Act
        var result = word.Plural(count);

        // Assert
        result.Should().Be("item");
    }

    [Fact]
    public void Plural_StringCount_WithZero_ShouldReturnWithS()
    {
        // Arrange
        var word = "item";
        int count = 0;

        // Act
        var result = word.Plural(count);

        // Assert
        result.Should().Be("items");
    }

    [Fact]
    public void Plural_StringCount_WithTwo_ShouldReturnWithS()
    {
        // Arrange
        var word = "item";
        int count = 2;

        // Act
        var result = word.Plural(count);

        // Assert
        result.Should().Be("items");
    }

    [Fact]
    public void Plural_StringCount_WithNegative_ShouldReturnWithS()
    {
        // Arrange
        var word = "error";
        int count = -5;

        // Act
        var result = word.Plural(count);

        // Assert
        result.Should().Be("errors");
    }

    [Fact]
    public void Plural_StringCount_WithEmptyString_ShouldReturnJustS()
    {
        // Arrange
        var word = "";
        int count = 2;

        // Act
        var result = word.Plural(count);

        // Assert
        result.Should().Be("s");
    }

    [Fact]
    public void Plural_UsageExample_ShouldWork()
    {
        // Example usage: "5 item(s)" formatted as "5 items"
        // Arrange
        int count = 5;
        var message = $"{count} {"item".Plural(count)}";

        // Act & Assert
        message.Should().Be("5 items");
    }

    [Fact]
    public void Plural_UsageExampleSingular_ShouldWork()
    {
        // Example usage: "1 item(s)" formatted as "1 item"
        // Arrange
        int count = 1;
        var message = $"{count} {"item".Plural(count)}";

        // Act & Assert
        message.Should().Be("1 item");
    }

    #endregion
}
