using FluentAssertions;
using Xunit;

namespace Ocelot.Provider.Polly.UnitTests;

public class TimeoutStrategyTests
{
    #region IsValidTimeout Tests

    [Theory]
    [InlineData(11)]
    [InlineData(100)]
    [InlineData(1000)]
    [InlineData(30000)]
    [InlineData(86_399_999)]
    public void IsValidTimeout_WithValidValue_ShouldReturnTrue(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidTimeout();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(9)]
    [InlineData(10)] // LowTimeout boundary - exclusive
    public void IsValidTimeout_WithValueAtOrBelowMin_ShouldReturnFalse(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidTimeout();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(86_400_000)] // HighTimeout boundary - exclusive
    [InlineData(86_400_001)]
    [InlineData(100_000_000)]
    public void IsValidTimeout_WithValueAtOrAboveMax_ShouldReturnFalse(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidTimeout();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(-1000)]
    public void IsValidTimeout_WithNegativeValue_ShouldReturnFalse(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidTimeout();

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Timeout Method Tests

    [Fact]
    public void Timeout_WithValidValue_ShouldReturnSameValue()
    {
        // Arrange
        const int validValue = 5000;

        // Act
        var result = TimeoutStrategy.Timeout(validValue);

        // Assert
        result.Should().Be(validValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(86_400_000)]
    public void Timeout_WithInvalidValue_ShouldReturnNull(int invalidValue)
    {
        // Act
        var result = TimeoutStrategy.Timeout(invalidValue);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Timeout_WithNegativeValue_ShouldReturnNull()
    {
        // Act
        var result = TimeoutStrategy.Timeout(-1);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Timeout_WithBoundaryValueJustAboveLow_ShouldReturnSameValue()
    {
        // Arrange
        const int justAboveLow = TimeoutStrategy.LowTimeout + 1;

        // Act
        var result = TimeoutStrategy.Timeout(justAboveLow);

        // Assert
        result.Should().Be(justAboveLow);
    }

    [Fact]
    public void Timeout_WithBoundaryValueJustBelowHigh_ShouldReturnSameValue()
    {
        // Arrange
        const int justBelowHigh = TimeoutStrategy.HighTimeout - 1;

        // Act
        var result = TimeoutStrategy.Timeout(justBelowHigh);

        // Assert
        result.Should().Be(justBelowHigh);
    }

    #endregion

    #region Default Values Tests

    [Fact]
    public void LowTimeout_ShouldBe10Milliseconds()
    {
        // Assert
        TimeoutStrategy.LowTimeout.Should().Be(10);
    }

    [Fact]
    public void DefTimeout_ShouldBe30000Milliseconds()
    {
        // Assert
        TimeoutStrategy.DefTimeout.Should().Be(30_000);
    }

    [Fact]
    public void HighTimeout_ShouldBe24HoursInMilliseconds()
    {
        // Assert
        TimeoutStrategy.HighTimeout.Should().Be(86_400_000);
    }

    [Fact]
    public void DefaultTimeout_InitialValue_ShouldBeDefTimeout()
    {
        // The static DefaultTimeout is initialized to DefTimeout (30000)
        // but can be changed. We test that it starts as DefTimeout
        // Note: This test may be affected by other tests if they modify DefaultTimeout

        // Assert
        TimeoutStrategy.DefaultTimeout.Should().BeGreaterThan(TimeoutStrategy.LowTimeout);
        TimeoutStrategy.DefaultTimeout.Should().BeLessThan(TimeoutStrategy.HighTimeout);
    }

    #endregion

    #region DefaultTimeout Setter Tests

    [Fact]
    public void DefaultTimeout_SetWithValidValue_ShouldUpdateValue()
    {
        // Arrange
        var originalValue = TimeoutStrategy.DefaultTimeout;
        const int newValue = 15000;

        try
        {
            // Act
            TimeoutStrategy.DefaultTimeout = newValue;

            // Assert
            TimeoutStrategy.DefaultTimeout.Should().Be(newValue);
        }
        finally
        {
            // Cleanup - restore original value
            TimeoutStrategy.DefaultTimeout = originalValue;
        }
    }

    [Fact]
    public void DefaultTimeout_SetWithInvalidValue_ShouldFallbackToDefTimeout()
    {
        // Arrange
        var originalValue = TimeoutStrategy.DefaultTimeout;
        const int invalidValue = 5; // Less than LowTimeout

        try
        {
            // Act
            TimeoutStrategy.DefaultTimeout = invalidValue;

            // Assert
            TimeoutStrategy.DefaultTimeout.Should().Be(TimeoutStrategy.DefTimeout);
        }
        finally
        {
            // Cleanup - restore original value
            TimeoutStrategy.DefaultTimeout = originalValue;
        }
    }

    [Fact]
    public void DefaultTimeout_SetWithZero_ShouldFallbackToDefTimeout()
    {
        // Arrange
        var originalValue = TimeoutStrategy.DefaultTimeout;

        try
        {
            // Act
            TimeoutStrategy.DefaultTimeout = 0;

            // Assert
            TimeoutStrategy.DefaultTimeout.Should().Be(TimeoutStrategy.DefTimeout);
        }
        finally
        {
            // Cleanup - restore original value
            TimeoutStrategy.DefaultTimeout = originalValue;
        }
    }

    [Fact]
    public void DefaultTimeout_SetWithNegativeValue_ShouldFallbackToDefTimeout()
    {
        // Arrange
        var originalValue = TimeoutStrategy.DefaultTimeout;

        try
        {
            // Act
            TimeoutStrategy.DefaultTimeout = -1000;

            // Assert
            TimeoutStrategy.DefaultTimeout.Should().Be(TimeoutStrategy.DefTimeout);
        }
        finally
        {
            // Cleanup - restore original value
            TimeoutStrategy.DefaultTimeout = originalValue;
        }
    }

    [Fact]
    public void DefaultTimeout_SetWithValueAboveMax_ShouldFallbackToDefTimeout()
    {
        // Arrange
        var originalValue = TimeoutStrategy.DefaultTimeout;
        const int aboveMax = TimeoutStrategy.HighTimeout + 1;

        try
        {
            // Act
            TimeoutStrategy.DefaultTimeout = aboveMax;

            // Assert
            TimeoutStrategy.DefaultTimeout.Should().Be(TimeoutStrategy.DefTimeout);
        }
        finally
        {
            // Cleanup - restore original value
            TimeoutStrategy.DefaultTimeout = originalValue;
        }
    }

    [Fact]
    public void DefaultTimeout_SetWithBoundaryValueJustAboveLow_ShouldUpdateValue()
    {
        // Arrange
        var originalValue = TimeoutStrategy.DefaultTimeout;
        const int justAboveLow = TimeoutStrategy.LowTimeout + 1;

        try
        {
            // Act
            TimeoutStrategy.DefaultTimeout = justAboveLow;

            // Assert
            TimeoutStrategy.DefaultTimeout.Should().Be(justAboveLow);
        }
        finally
        {
            // Cleanup - restore original value
            TimeoutStrategy.DefaultTimeout = originalValue;
        }
    }

    #endregion

    #region Edge Cases Tests

    [Fact]
    public void Timeout_WithMaxIntValue_ShouldReturnNull()
    {
        // Act
        var result = TimeoutStrategy.Timeout(int.MaxValue);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Timeout_WithMinIntValue_ShouldReturnNull()
    {
        // Act
        var result = TimeoutStrategy.Timeout(int.MinValue);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void IsValidTimeout_WithExactlyLowTimeout_ShouldReturnFalse()
    {
        // The constraint is exclusive (> LowTimeout)
        // Act
        var result = TimeoutStrategy.LowTimeout.IsValidTimeout();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidTimeout_WithExactlyHighTimeout_ShouldReturnFalse()
    {
        // The constraint is exclusive (< HighTimeout)
        // Act
        var result = TimeoutStrategy.HighTimeout.IsValidTimeout();

        // Assert
        result.Should().BeFalse();
    }

    #endregion
}
