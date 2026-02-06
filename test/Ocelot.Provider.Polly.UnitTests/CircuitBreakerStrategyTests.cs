using FluentAssertions;
using Xunit;

namespace Ocelot.Provider.Polly.UnitTests;

public class CircuitBreakerStrategyTests
{
    #region BreakDuration Tests

    [Theory]
    [InlineData(501)]
    [InlineData(1000)]
    [InlineData(5000)]
    [InlineData(30000)]
    [InlineData(86_399_999)]
    public void IsValidBreakDuration_WithValidValue_ShouldReturnTrue(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidBreakDuration();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(499)]
    [InlineData(500)] // LowBreakDuration boundary - exclusive
    public void IsValidBreakDuration_WithValueAtOrBelowMin_ShouldReturnFalse(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidBreakDuration();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(86_400_000)] // HighBreakDuration boundary - exclusive
    [InlineData(86_400_001)]
    [InlineData(100_000_000)]
    public void IsValidBreakDuration_WithValueAtOrAboveMax_ShouldReturnFalse(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidBreakDuration();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void BreakDuration_WithValidValue_ShouldReturnSameValue()
    {
        // Arrange
        const int validValue = 5000;

        // Act
        var result = CircuitBreakerStrategy.BreakDuration(validValue);

        // Assert
        result.Should().Be(validValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(500)]
    [InlineData(86_400_000)]
    public void BreakDuration_WithInvalidValue_ShouldReturnDefaultValue(int invalidValue)
    {
        // Act
        var result = CircuitBreakerStrategy.BreakDuration(invalidValue);

        // Assert
        result.Should().Be(CircuitBreakerStrategy.DefaultBreakDuration);
    }

    [Fact]
    public void DefaultBreakDuration_ShouldBe5000Milliseconds()
    {
        // Assert
        CircuitBreakerStrategy.DefaultBreakDuration.Should().Be(5_000);
    }

    [Fact]
    public void LowBreakDuration_ShouldBe500Milliseconds()
    {
        // Assert
        CircuitBreakerStrategy.LowBreakDuration.Should().Be(500);
    }

    [Fact]
    public void HighBreakDuration_ShouldBe24HoursInMilliseconds()
    {
        // Assert
        CircuitBreakerStrategy.HighBreakDuration.Should().Be(86_400_000);
    }

    #endregion

    #region MinimumThroughput Tests

    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(1000)]
    public void IsValidMinimumThroughput_WithValidValue_ShouldReturnTrue(int failures)
    {
        // Act
        var result = failures.IsValidMinimumThroughput();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void IsValidMinimumThroughput_WithValueBelowThreshold_ShouldReturnFalse(int failures)
    {
        // Act
        var result = failures.IsValidMinimumThroughput();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void MinimumThroughput_WithValidValue_ShouldReturnSameValue()
    {
        // Arrange
        const int validValue = 50;

        // Act
        var result = CircuitBreakerStrategy.MinimumThroughput(validValue);

        // Assert
        result.Should().Be(validValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-1)]
    public void MinimumThroughput_WithInvalidValue_ShouldReturnDefaultValue(int invalidValue)
    {
        // Act
        var result = CircuitBreakerStrategy.MinimumThroughput(invalidValue);

        // Assert
        result.Should().Be(CircuitBreakerStrategy.DefaultMinimumThroughput);
    }

    [Fact]
    public void DefaultMinimumThroughput_ShouldBe100()
    {
        // Assert
        CircuitBreakerStrategy.DefaultMinimumThroughput.Should().Be(100);
    }

    [Fact]
    public void LowMinimumThroughput_ShouldBe2()
    {
        // Assert
        CircuitBreakerStrategy.LowMinimumThroughput.Should().Be(2);
    }

    #endregion

    #region FailureRatio Tests

    [Theory]
    [InlineData(0.01)]
    [InlineData(0.1)]
    [InlineData(0.5)]
    [InlineData(0.99)]
    public void IsValidFailureRatio_WithValidValue_ShouldReturnTrue(double ratio)
    {
        // Act
        var result = ratio.IsValidFailureRatio();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(0.0)] // LowFailureRatio boundary - exclusive
    [InlineData(-0.1)]
    [InlineData(-1.0)]
    public void IsValidFailureRatio_WithValueAtOrBelowMin_ShouldReturnFalse(double ratio)
    {
        // Act
        var result = ratio.IsValidFailureRatio();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(1.0)] // HighFailureRatio boundary - exclusive
    [InlineData(1.1)]
    [InlineData(2.0)]
    public void IsValidFailureRatio_WithValueAtOrAboveMax_ShouldReturnFalse(double ratio)
    {
        // Act
        var result = ratio.IsValidFailureRatio();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void FailureRatio_WithValidValue_ShouldReturnSameValue()
    {
        // Arrange
        const double validValue = 0.5;

        // Act
        var result = CircuitBreakerStrategy.FailureRatio(validValue);

        // Assert
        result.Should().Be(validValue);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-0.1)]
    public void FailureRatio_WithInvalidValue_ShouldReturnDefaultValue(double invalidValue)
    {
        // Act
        var result = CircuitBreakerStrategy.FailureRatio(invalidValue);

        // Assert
        result.Should().Be(CircuitBreakerStrategy.DefaultFailureRatio);
    }

    [Fact]
    public void DefaultFailureRatio_ShouldBe0Point1()
    {
        // Assert
        CircuitBreakerStrategy.DefaultFailureRatio.Should().Be(0.1);
    }

    [Fact]
    public void LowFailureRatio_ShouldBe0()
    {
        // Assert
        CircuitBreakerStrategy.LowFailureRatio.Should().Be(0.0);
    }

    [Fact]
    public void HighFailureRatio_ShouldBe1()
    {
        // Assert
        CircuitBreakerStrategy.HighFailureRatio.Should().Be(1.0);
    }

    #endregion

    #region SamplingDuration Tests

    [Theory]
    [InlineData(501)]
    [InlineData(1000)]
    [InlineData(30000)]
    [InlineData(86_399_999)]
    public void IsValidSamplingDuration_WithValidValue_ShouldReturnTrue(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidSamplingDuration();

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(499)]
    [InlineData(500)] // LowSamplingDuration boundary - exclusive
    public void IsValidSamplingDuration_WithValueAtOrBelowMin_ShouldReturnFalse(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidSamplingDuration();

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(86_400_000)] // HighSamplingDuration boundary - exclusive
    [InlineData(86_400_001)]
    [InlineData(100_000_000)]
    public void IsValidSamplingDuration_WithValueAtOrAboveMax_ShouldReturnFalse(int milliseconds)
    {
        // Act
        var result = milliseconds.IsValidSamplingDuration();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void SamplingDuration_WithValidValue_ShouldReturnSameValue()
    {
        // Arrange
        const int validValue = 15000;

        // Act
        var result = CircuitBreakerStrategy.SamplingDuration(validValue);

        // Assert
        result.Should().Be(validValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(500)]
    [InlineData(86_400_000)]
    public void SamplingDuration_WithInvalidValue_ShouldReturnDefaultValue(int invalidValue)
    {
        // Act
        var result = CircuitBreakerStrategy.SamplingDuration(invalidValue);

        // Assert
        result.Should().Be(CircuitBreakerStrategy.DefaultSamplingDuration);
    }

    [Fact]
    public void DefaultSamplingDuration_ShouldBe30000Milliseconds()
    {
        // Assert
        CircuitBreakerStrategy.DefaultSamplingDuration.Should().Be(30_000);
    }

    [Fact]
    public void LowSamplingDuration_ShouldBe500Milliseconds()
    {
        // Assert
        CircuitBreakerStrategy.LowSamplingDuration.Should().Be(500);
    }

    [Fact]
    public void HighSamplingDuration_ShouldBe24HoursInMilliseconds()
    {
        // Assert
        CircuitBreakerStrategy.HighSamplingDuration.Should().Be(86_400_000);
    }

    #endregion

    #region Edge Cases Tests

    [Fact]
    public void BreakDuration_WithNegativeValue_ShouldReturnDefault()
    {
        // Act
        var result = CircuitBreakerStrategy.BreakDuration(-1);

        // Assert
        result.Should().Be(CircuitBreakerStrategy.DefaultBreakDuration);
    }

    [Fact]
    public void MinimumThroughput_WithExactlyLowThreshold_ShouldReturnSameValue()
    {
        // Arrange
        const int threshold = CircuitBreakerStrategy.LowMinimumThroughput;

        // Act
        var result = CircuitBreakerStrategy.MinimumThroughput(threshold);

        // Assert
        result.Should().Be(threshold);
    }

    [Fact]
    public void FailureRatio_WithVerySmallValidValue_ShouldReturnSameValue()
    {
        // Arrange
        const double smallValue = 0.001;

        // Act
        var result = CircuitBreakerStrategy.FailureRatio(smallValue);

        // Assert
        result.Should().Be(smallValue);
    }

    [Fact]
    public void FailureRatio_WithValueCloseToOne_ShouldReturnSameValue()
    {
        // Arrange
        const double nearOneValue = 0.999;

        // Act
        var result = CircuitBreakerStrategy.FailureRatio(nearOneValue);

        // Assert
        result.Should().Be(nearOneValue);
    }

    [Fact]
    public void SamplingDuration_WithNegativeValue_ShouldReturnDefault()
    {
        // Act
        var result = CircuitBreakerStrategy.SamplingDuration(-1);

        // Assert
        result.Should().Be(CircuitBreakerStrategy.DefaultSamplingDuration);
    }

    #endregion
}
