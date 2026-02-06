using FluentAssertions;
using Ocelot.Infrastructure.Extensions;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.Extensions;

/// <summary>
/// Tests for the Int32Extensions class.
/// </summary>
public class Int32ExtensionsTests
{
    #region Ensure Tests

    [Fact]
    public void Ensure_ValueAboveLow_ShouldReturnValue()
    {
        // Arrange
        int value = 10;

        // Act
        var result = value.Ensure(5);

        // Assert
        result.Should().Be(10);
    }

    [Fact]
    public void Ensure_ValueEqualToLow_ShouldReturnValue()
    {
        // Arrange
        int value = 5;

        // Act
        var result = value.Ensure(5);

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public void Ensure_ValueBelowLow_ShouldReturnLow()
    {
        // Arrange
        int value = 3;

        // Act
        var result = value.Ensure(5);

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public void Ensure_WithDefaultLow_ShouldUseZero()
    {
        // Arrange
        int value = -5;

        // Act
        var result = value.Ensure();

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public void Ensure_NegativeValue_WithDefaultLow_ShouldReturnZero()
    {
        // Arrange
        int value = -100;

        // Act
        var result = value.Ensure();

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public void Ensure_ZeroValue_WithDefaultLow_ShouldReturnZero()
    {
        // Arrange
        int value = 0;

        // Act
        var result = value.Ensure();

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public void Ensure_PositiveValue_WithDefaultLow_ShouldReturnValue()
    {
        // Arrange
        int value = 42;

        // Act
        var result = value.Ensure();

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void Ensure_WithNegativeLow_ShouldWork()
    {
        // Arrange
        int value = -10;

        // Act
        var result = value.Ensure(-5);

        // Assert
        result.Should().Be(-5);
    }

    [Fact]
    public void Ensure_MaxInt_ShouldReturnMaxInt()
    {
        // Arrange
        int value = int.MaxValue;

        // Act
        var result = value.Ensure(0);

        // Assert
        result.Should().Be(int.MaxValue);
    }

    [Fact]
    public void Ensure_MinInt_ShouldReturnLow()
    {
        // Arrange
        int value = int.MinValue;

        // Act
        var result = value.Ensure(0);

        // Assert
        result.Should().Be(0);
    }

    #endregion

    #region Positive Tests (int)

    [Fact]
    public void Positive_Int_WithPositiveValue_ShouldReturnValue()
    {
        // Arrange
        int value = 42;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void Positive_Int_WithZero_ShouldReturnOne()
    {
        // Arrange
        int value = 0;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public void Positive_Int_WithNegativeValue_ShouldReturnOne()
    {
        // Arrange
        int value = -10;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public void Positive_Int_WithOne_ShouldReturnOne()
    {
        // Arrange
        int value = 1;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public void Positive_Int_WithMinValue_ShouldReturnOne()
    {
        // Arrange
        int value = int.MinValue;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(1);
    }

    #endregion

    #region Positive Tests (int?)

    [Fact]
    public void Positive_NullableInt_WithNull_ShouldReturnNull()
    {
        // Arrange
        int? value = null;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Positive_NullableInt_WithPositiveValue_ShouldReturnValue()
    {
        // Arrange
        int? value = 42;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void Positive_NullableInt_WithZero_ShouldReturnDefault()
    {
        // Arrange
        int? value = 0;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(1); // Default is 1
    }

    [Fact]
    public void Positive_NullableInt_WithNegativeValue_ShouldReturnDefault()
    {
        // Arrange
        int? value = -10;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(1); // Default is 1
    }

    [Fact]
    public void Positive_NullableInt_WithCustomDefault_ShouldReturnCustomDefault()
    {
        // Arrange
        int? value = 0;

        // Act
        var result = value.Positive(42);

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void Positive_NullableInt_WithNegativeAndCustomDefault_ShouldReturnCustomDefault()
    {
        // Arrange
        int? value = -5;

        // Act
        var result = value.Positive(100);

        // Assert
        result.Should().Be(100);
    }

    [Fact]
    public void Positive_NullableInt_WithPositiveValueAndCustomDefault_ShouldReturnValue()
    {
        // Arrange
        int? value = 10;

        // Act
        var result = value.Positive(100);

        // Assert
        result.Should().Be(10);
    }

    [Fact]
    public void Positive_NullableInt_WithOne_ShouldReturnOne()
    {
        // Arrange
        int? value = 1;

        // Act
        var result = value.Positive();

        // Assert
        result.Should().Be(1);
    }

    [Fact]
    public void Positive_NullableInt_WithNullAndCustomDefault_ShouldReturnNull()
    {
        // Arrange
        int? value = null;

        // Act
        var result = value.Positive(100);

        // Assert
        result.Should().BeNull(); // null + custom default = still null
    }

    #endregion
}
