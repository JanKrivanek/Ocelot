using FluentAssertions;
using Ocelot.Infrastructure.Extensions;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.Extensions;

/// <summary>
/// Tests for the IEnumerableExtensions class.
/// </summary>
public class IEnumerableExtensionsTests
{
    #region ToHttpMethods Tests

    [Fact]
    public void ToHttpMethods_WithValidMethods_ShouldReturnHashSet()
    {
        // Arrange
        var methods = new[] { "GET", "POST", "PUT" };

        // Act
        var result = methods.ToHttpMethods();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(new HttpMethod("GET"));
        result.Should().Contain(new HttpMethod("POST"));
        result.Should().Contain(new HttpMethod("PUT"));
    }

    [Fact]
    public void ToHttpMethods_WithNullCollection_ShouldReturnEmptyHashSet()
    {
        // Arrange
        IEnumerable<string> methods = null;

        // Act
        var result = methods.ToHttpMethods();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToHttpMethods_WithEmptyCollection_ShouldReturnEmptyHashSet()
    {
        // Arrange
        var methods = Array.Empty<string>();

        // Act
        var result = methods.ToHttpMethods();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToHttpMethods_ShouldTrimWhitespace()
    {
        // Arrange
        var methods = new[] { "  GET  ", "POST", "  PUT" };

        // Act
        var result = methods.ToHttpMethods();

        // Assert
        result.Should().Contain(new HttpMethod("GET"));
        result.Should().Contain(new HttpMethod("POST"));
        result.Should().Contain(new HttpMethod("PUT"));
    }

    [Fact]
    public void ToHttpMethods_WithDuplicates_ShouldReturnUniqueHashSet()
    {
        // Arrange
        var methods = new[] { "GET", "GET", "POST", "POST" };

        // Act
        var result = methods.ToHttpMethods();

        // Assert
        result.Should().HaveCount(2); // HashSet removes duplicates
    }

    [Fact]
    public void ToHttpMethods_ShouldPreserveCase()
    {
        // Arrange
        var methods = new[] { "get", "GET", "Get" };

        // Act
        var result = methods.ToHttpMethods();

        // Assert
        // HttpMethod uses case-insensitive comparison, so all are equal
        result.Should().HaveCount(1);
    }

    [Fact]
    public void ToHttpMethods_WithAllCommonMethods_ShouldWork()
    {
        // Arrange
        var methods = new[] { "GET", "POST", "PUT", "DELETE", "PATCH", "OPTIONS", "HEAD" };

        // Act
        var result = methods.ToHttpMethods();

        // Assert
        result.Should().HaveCount(7);
    }

    #endregion

    #region Csv Tests

    [Fact]
    public void Csv_WithMultipleStrings_ShouldJoinWithComma()
    {
        // Arrange
        var values = new[] { "a", "b", "c" };

        // Act
        var result = values.Csv();

        // Assert
        result.Should().Be("a,b,c");
    }

    [Fact]
    public void Csv_WithSingleValue_ShouldReturnSingleValue()
    {
        // Arrange
        var values = new[] { "only" };

        // Act
        var result = values.Csv();

        // Assert
        result.Should().Be("only");
    }

    [Fact]
    public void Csv_WithEmptyCollection_ShouldReturnEmptyString()
    {
        // Arrange
        var values = Array.Empty<string>();

        // Act
        var result = values.Csv();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Csv_WithNullCollection_ShouldReturnEmptyString()
    {
        // Arrange
        IEnumerable<string> values = null;

        // Act
        var result = values.Csv();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Csv_WithIntegers_ShouldJoinCorrectly()
    {
        // Arrange
        var values = new[] { 1, 2, 3, 4, 5 };

        // Act
        var result = values.Csv();

        // Assert
        result.Should().Be("1,2,3,4,5");
    }

    [Fact]
    public void Csv_WithObjects_ShouldUseToString()
    {
        // Arrange
        var values = new[]
        {
            new TestObject { Name = "First" },
            new TestObject { Name = "Second" }
        };

        // Act
        var result = values.Csv();

        // Assert
        result.Should().Be("TestObject:First,TestObject:Second");
    }

    [Fact]
    public void Csv_PreservesOrder()
    {
        // Arrange
        var values = new[] { "z", "a", "m" };

        // Act
        var result = values.Csv();

        // Assert
        result.Should().Be("z,a,m");
    }

    [Fact]
    public void Csv_WithEmptyStrings_ShouldIncludeThem()
    {
        // Arrange
        var values = new[] { "a", "", "b" };

        // Act
        var result = values.Csv();

        // Assert
        result.Should().Be("a,,b");
    }

    #endregion

    #region NotNull Tests

    [Fact]
    public void NotNull_WithCollection_ShouldReturnSameCollection()
    {
        // Arrange
        var collection = new[] { 1, 2, 3 };

        // Act
        var result = collection.NotNull();

        // Assert
        result.Should().BeEquivalentTo(collection);
    }

    [Fact]
    public void NotNull_WithNullCollection_ShouldReturnEmptyEnumerable()
    {
        // Arrange
        IEnumerable<int> collection = null;

        // Act
        var result = collection.NotNull();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void NotNull_WithEmptyCollection_ShouldReturnEmptyEnumerable()
    {
        // Arrange
        var collection = Array.Empty<string>();

        // Act
        var result = collection.NotNull();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void NotNull_ShouldBeEnumerable()
    {
        // Arrange
        IEnumerable<int> collection = null;

        // Act
        var result = collection.NotNull().ToList();

        // Assert
        result.Should().BeOfType<List<int>>();
    }

    [Fact]
    public void NotNull_WithReferenceType_ShouldWork()
    {
        // Arrange
        IEnumerable<string> collection = null;

        // Act
        var result = collection.NotNull();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void NotNull_ShouldBeChainable()
    {
        // Arrange
        IEnumerable<int> collection = null;

        // Act
        var result = collection.NotNull().Where(x => x > 0).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region Helper Classes

    private class TestObject
    {
        public string Name { get; set; }
        public override string ToString() => $"TestObject:{Name}";
    }

    #endregion
}
