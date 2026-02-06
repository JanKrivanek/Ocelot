using FluentAssertions;
using Ocelot.Infrastructure.Extensions;
using System.Text;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.Extensions;

/// <summary>
/// Tests for the StringBuilderExtensions class.
/// </summary>
public class StringBuilderExtensionsTests
{
    #region AppendNext Tests

    [Fact]
    public void AppendNext_ToEmptyBuilder_ShouldAppendWithoutSeparator()
    {
        // Arrange
        var builder = new StringBuilder();

        // Act
        builder.AppendNext("first");

        // Assert
        builder.ToString().Should().Be("first");
    }

    [Fact]
    public void AppendNext_ToNonEmptyBuilder_ShouldAppendWithDefaultSeparator()
    {
        // Arrange
        var builder = new StringBuilder("first");

        // Act
        builder.AppendNext("second");

        // Assert
        builder.ToString().Should().Be("first,second");
    }

    [Fact]
    public void AppendNext_WithCustomSeparator_ShouldUseCustomSeparator()
    {
        // Arrange
        var builder = new StringBuilder("first");

        // Act
        builder.AppendNext("second", ';');

        // Assert
        builder.ToString().Should().Be("first;second");
    }

    [Fact]
    public void AppendNext_MultipleTimes_ShouldChainCorrectly()
    {
        // Arrange
        var builder = new StringBuilder();

        // Act
        builder.AppendNext("one")
               .AppendNext("two")
               .AppendNext("three");

        // Assert
        builder.ToString().Should().Be("one,two,three");
    }

    [Fact]
    public void AppendNext_WithEmptyString_ShouldAppendEmptyWithSeparator()
    {
        // Arrange
        var builder = new StringBuilder("first");

        // Act
        builder.AppendNext("");

        // Assert
        builder.ToString().Should().Be("first,");
    }

    [Fact]
    public void AppendNext_WithSpaceSeparator_ShouldUseSpace()
    {
        // Arrange
        var builder = new StringBuilder("Hello");

        // Act
        builder.AppendNext("World", ' ');

        // Assert
        builder.ToString().Should().Be("Hello World");
    }

    [Fact]
    public void AppendNext_WithPipeSeparator_ShouldUsePipe()
    {
        // Arrange
        var builder = new StringBuilder("a");

        // Act
        builder.AppendNext("b", '|');

        // Assert
        builder.ToString().Should().Be("a|b");
    }

    [Fact]
    public void AppendNext_ShouldReturnSameBuilderInstance()
    {
        // Arrange
        var builder = new StringBuilder();

        // Act
        var result = builder.AppendNext("test");

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AppendNext_WithNullString_ShouldAppendNothing()
    {
        // Arrange
        var builder = new StringBuilder("first");

        // Act
        builder.AppendNext(null);

        // Assert
        builder.ToString().Should().Be("first,");
    }

    [Fact]
    public void AppendNext_MultipleWithDifferentSeparators_ShouldWork()
    {
        // Arrange
        var builder = new StringBuilder();

        // Act
        builder.AppendNext("a")
               .AppendNext("b", '-')
               .AppendNext("c", '|')
               .AppendNext("d", ',');

        // Assert
        builder.ToString().Should().Be("a-b|c,d");
    }

    [Fact]
    public void AppendNext_WithWhitespaceSeparator_ShouldWork()
    {
        // Arrange
        var builder = new StringBuilder("key");

        // Act
        builder.AppendNext("value", '\t');

        // Assert
        builder.ToString().Should().Be("key\tvalue");
    }

    [Fact]
    public void AppendNext_BuildingCsvString_ShouldWork()
    {
        // Arrange
        var builder = new StringBuilder();
        var items = new[] { "apple", "banana", "cherry" };

        // Act
        foreach (var item in items)
        {
            builder.AppendNext(item);
        }

        // Assert
        builder.ToString().Should().Be("apple,banana,cherry");
    }

    [Fact]
    public void AppendNext_BuildingPath_ShouldWork()
    {
        // Arrange
        var builder = new StringBuilder();
        var segments = new[] { "api", "v1", "users", "123" };

        // Act
        foreach (var segment in segments)
        {
            builder.AppendNext(segment, '/');
        }

        // Assert
        builder.ToString().Should().Be("api/v1/users/123");
    }

    [Fact]
    public void AppendNext_ToBuilderWithExistingContent_ShouldPreserveContent()
    {
        // Arrange
        var builder = new StringBuilder("existing content");

        // Act
        builder.AppendNext("new content");

        // Assert
        builder.ToString().Should().Be("existing content,new content");
    }

    [Fact]
    public void AppendNext_WithUnicodeCharacters_ShouldWork()
    {
        // Arrange
        var builder = new StringBuilder("日本語");

        // Act
        builder.AppendNext("中文");

        // Assert
        builder.ToString().Should().Be("日本語,中文");
    }

    [Fact]
    public void AppendNext_WithSpecialCharacterSeparator_ShouldWork()
    {
        // Arrange
        var builder = new StringBuilder("a");

        // Act
        builder.AppendNext("b", '→');

        // Assert
        builder.ToString().Should().Be("a→b");
    }

    #endregion
}
