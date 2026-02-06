using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration;

public class QoSOptionsTests
{
    #region Default Constructor Tests

    [Fact]
    public void DefaultConstructor_ShouldCreateInstanceWithNullProperties()
    {
        // Arrange & Act
        var options = new QoSOptions();

        // Assert
        options.BreakDuration.Should().BeNull();
        options.MinimumThroughput.Should().BeNull();
        options.FailureRatio.Should().BeNull();
        options.SamplingDuration.Should().BeNull();
        options.Timeout.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldHaveUseQosFalse()
    {
        // Arrange & Act
        var options = new QoSOptions();

        // Assert
        options.UseQos.Should().BeFalse();
    }

    #endregion

    #region Constructor(int? timeout) Tests

    [Fact]
    public void TimeoutConstructor_WithValue_ShouldSetTimeoutProperty()
    {
        // Arrange & Act
        var options = new QoSOptions(5000);

        // Assert
        options.Timeout.Should().Be(5000);
    }

    [Fact]
    public void TimeoutConstructor_WithNull_ShouldSetNullTimeout()
    {
        // Arrange & Act
        var options = new QoSOptions((int?)null);

        // Assert
        options.Timeout.Should().BeNull();
    }

    [Fact]
    public void TimeoutConstructor_ShouldLeaveOtherPropertiesNull()
    {
        // Arrange & Act
        var options = new QoSOptions(3000);

        // Assert
        options.BreakDuration.Should().BeNull();
        options.MinimumThroughput.Should().BeNull();
        options.FailureRatio.Should().BeNull();
        options.SamplingDuration.Should().BeNull();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    [InlineData(30000)]
    [InlineData(int.MaxValue)]
    public void TimeoutConstructor_WithVariousValues_ShouldSetCorrectly(int timeout)
    {
        // Arrange & Act
        var options = new QoSOptions(timeout);

        // Assert
        options.Timeout.Should().Be(timeout);
    }

    #endregion

    #region Constructor(int? exceptions, int? breakMs) Tests

    [Fact]
    public void ExceptionsAndBreakConstructor_WithValues_ShouldSetProperties()
    {
        // Arrange & Act
        var options = new QoSOptions(5, 10000);

        // Assert
        options.MinimumThroughput.Should().Be(5);
        options.BreakDuration.Should().Be(10000);
    }

    [Fact]
    public void ExceptionsAndBreakConstructor_WithNulls_ShouldSetNullProperties()
    {
        // Arrange & Act
        var options = new QoSOptions((int?)null, (int?)null);

        // Assert
        options.MinimumThroughput.Should().BeNull();
        options.BreakDuration.Should().BeNull();
    }

    [Fact]
    public void ExceptionsAndBreakConstructor_ShouldLeaveOtherPropertiesNull()
    {
        // Arrange & Act
        var options = new QoSOptions(3, 5000);

        // Assert
        options.Timeout.Should().BeNull();
        options.FailureRatio.Should().BeNull();
        options.SamplingDuration.Should().BeNull();
    }

    #endregion

    #region Copy Constructor Tests

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new QoSOptions
        {
            BreakDuration = 5000,
            MinimumThroughput = 10,
            FailureRatio = 0.5,
            SamplingDuration = 30000,
            Timeout = 15000
        };

        // Act
        var copy = new QoSOptions(original);

        // Assert
        copy.BreakDuration.Should().Be(original.BreakDuration);
        copy.MinimumThroughput.Should().Be(original.MinimumThroughput);
        copy.FailureRatio.Should().Be(original.FailureRatio);
        copy.SamplingDuration.Should().Be(original.SamplingDuration);
        copy.Timeout.Should().Be(original.Timeout);
    }

    [Fact]
    public void CopyConstructor_WithAllNullProperties_ShouldCopyNulls()
    {
        // Arrange
        var original = new QoSOptions();

        // Act
        var copy = new QoSOptions(original);

        // Assert
        copy.BreakDuration.Should().BeNull();
        copy.MinimumThroughput.Should().BeNull();
        copy.FailureRatio.Should().BeNull();
        copy.SamplingDuration.Should().BeNull();
        copy.Timeout.Should().BeNull();
    }

    [Fact]
    public void CopyConstructor_ShouldCreateIndependentCopy()
    {
        // Arrange
        var original = new QoSOptions
        {
            BreakDuration = 5000,
            Timeout = 10000
        };

        // Act
        var copy = new QoSOptions(original);

        // Assert - verifying they are not the same instance
        copy.Should().NotBeSameAs(original);
        copy.BreakDuration.Should().Be(original.BreakDuration);
    }

    #endregion

    #region Constructor(FileQoSOptions) Tests

    [Fact]
    public void FileQoSOptionsConstructor_ShouldMapAllProperties()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            BreakDuration = 8000,
            MinimumThroughput = 7,
            FailureRatio = 0.8,
            SamplingDuration = 45000,
            Timeout = 20000
        };

        // Act
        var options = new QoSOptions(fileOptions);

        // Assert
        options.BreakDuration.Should().Be(8000);
        options.MinimumThroughput.Should().Be(7);
        options.FailureRatio.Should().Be(0.8);
        options.SamplingDuration.Should().Be(45000);
        options.Timeout.Should().Be(20000);
    }

    [Fact]
    public void FileQoSOptionsConstructor_WithDeprecatedProperties_ShouldUseDeprecatedValues()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
#pragma warning disable CS0618 // Type or member is obsolete
            DurationOfBreak = 3000,
            ExceptionsAllowedBeforeBreaking = 5,
            TimeoutValue = 12000
#pragma warning restore CS0618
        };

        // Act
        var options = new QoSOptions(fileOptions);

        // Assert
        options.BreakDuration.Should().Be(3000);
        options.MinimumThroughput.Should().Be(5);
        options.Timeout.Should().Be(12000);
    }

    [Fact]
    public void FileQoSOptionsConstructor_DeprecatedTakesPrecedenceOverNew()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            BreakDuration = 8000,
            Timeout = 20000,
#pragma warning disable CS0618 // Type or member is obsolete
            DurationOfBreak = 3000, // deprecated should win
            TimeoutValue = 12000    // deprecated should win
#pragma warning restore CS0618
        };

        // Act
        var options = new QoSOptions(fileOptions);

        // Assert
        options.BreakDuration.Should().Be(3000); // deprecated wins
        options.Timeout.Should().Be(12000);      // deprecated wins
    }

    [Fact]
    public void FileQoSOptionsConstructor_WithOnlyNewProperties_ShouldUseNewValues()
    {
        // Arrange
        var fileOptions = new FileQoSOptions
        {
            BreakDuration = 8000,
            MinimumThroughput = 7,
            Timeout = 20000
        };

        // Act
        var options = new QoSOptions(fileOptions);

        // Assert
        options.BreakDuration.Should().Be(8000);
        options.MinimumThroughput.Should().Be(7);
        options.Timeout.Should().Be(20000);
    }

    #endregion

    #region UseQos Property Tests

    [Fact]
    public void UseQos_WithPositiveTimeout_ShouldBeTrue()
    {
        // Arrange
        var options = new QoSOptions { Timeout = 5000 };

        // Assert
        options.UseQos.Should().BeTrue();
    }

    [Fact]
    public void UseQos_WithZeroTimeout_ShouldBeFalse()
    {
        // Arrange
        var options = new QoSOptions { Timeout = 0 };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithNegativeTimeout_ShouldBeFalse()
    {
        // Arrange
        var options = new QoSOptions { Timeout = -1 };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithNullTimeout_ShouldBeFalse()
    {
        // Arrange
        var options = new QoSOptions { Timeout = null };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithPositiveMinimumThroughput_ShouldBeTrue()
    {
        // Arrange
        var options = new QoSOptions { MinimumThroughput = 5 };

        // Assert
        options.UseQos.Should().BeTrue();
    }

    [Fact]
    public void UseQos_WithZeroMinimumThroughput_ShouldBeFalse()
    {
        // Arrange
        var options = new QoSOptions { MinimumThroughput = 0 };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithNegativeMinimumThroughput_ShouldBeFalse()
    {
        // Arrange
        var options = new QoSOptions { MinimumThroughput = -1 };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithNullMinimumThroughput_ShouldBeFalse()
    {
        // Arrange
        var options = new QoSOptions { MinimumThroughput = null };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithBothPositive_ShouldBeTrue()
    {
        // Arrange
        var options = new QoSOptions
        {
            Timeout = 5000,
            MinimumThroughput = 5
        };

        // Assert
        options.UseQos.Should().BeTrue();
    }

    [Fact]
    public void UseQos_WithOnlyFailureRatio_ShouldBeFalse()
    {
        // Arrange - FailureRatio alone doesn't enable QoS
        var options = new QoSOptions { FailureRatio = 0.5 };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithOnlyBreakDuration_ShouldBeFalse()
    {
        // Arrange - BreakDuration alone doesn't enable QoS
        var options = new QoSOptions { BreakDuration = 5000 };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    [Fact]
    public void UseQos_WithOnlySamplingDuration_ShouldBeFalse()
    {
        // Arrange - SamplingDuration alone doesn't enable QoS
        var options = new QoSOptions { SamplingDuration = 30000 };

        // Assert
        options.UseQos.Should().BeFalse();
    }

    #endregion

    #region Property Init Tests

    [Fact]
    public void BreakDuration_CanBeSetViaInit()
    {
        // Arrange & Act
        var options = new QoSOptions { BreakDuration = 5000 };

        // Assert
        options.BreakDuration.Should().Be(5000);
    }

    [Fact]
    public void MinimumThroughput_CanBeSetViaInit()
    {
        // Arrange & Act
        var options = new QoSOptions { MinimumThroughput = 10 };

        // Assert
        options.MinimumThroughput.Should().Be(10);
    }

    [Fact]
    public void FailureRatio_CanBeSetViaInit()
    {
        // Arrange & Act
        var options = new QoSOptions { FailureRatio = 0.75 };

        // Assert
        options.FailureRatio.Should().Be(0.75);
    }

    [Fact]
    public void SamplingDuration_CanBeSetViaInit()
    {
        // Arrange & Act
        var options = new QoSOptions { SamplingDuration = 60000 };

        // Assert
        options.SamplingDuration.Should().Be(60000);
    }

    [Fact]
    public void Timeout_CanBeSetViaInit()
    {
        // Arrange & Act
        var options = new QoSOptions { Timeout = 30000 };

        // Assert
        options.Timeout.Should().Be(30000);
    }

    #endregion

    #region Edge Case Tests

    [Fact]
    public void AllProperties_CanBeSetToMaxValues()
    {
        // Arrange & Act
        var options = new QoSOptions
        {
            BreakDuration = int.MaxValue,
            MinimumThroughput = int.MaxValue,
            FailureRatio = double.MaxValue,
            SamplingDuration = int.MaxValue,
            Timeout = int.MaxValue
        };

        // Assert
        options.BreakDuration.Should().Be(int.MaxValue);
        options.MinimumThroughput.Should().Be(int.MaxValue);
        options.FailureRatio.Should().Be(double.MaxValue);
        options.SamplingDuration.Should().Be(int.MaxValue);
        options.Timeout.Should().Be(int.MaxValue);
    }

    [Fact]
    public void AllProperties_CanBeSetToMinValues()
    {
        // Arrange & Act
        var options = new QoSOptions
        {
            BreakDuration = int.MinValue,
            MinimumThroughput = int.MinValue,
            FailureRatio = double.MinValue,
            SamplingDuration = int.MinValue,
            Timeout = int.MinValue
        };

        // Assert
        options.BreakDuration.Should().Be(int.MinValue);
        options.MinimumThroughput.Should().Be(int.MinValue);
        options.FailureRatio.Should().Be(double.MinValue);
        options.SamplingDuration.Should().Be(int.MinValue);
        options.Timeout.Should().Be(int.MinValue);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void FailureRatio_TypicalValues_ShouldBeSet(double ratio)
    {
        // Arrange & Act
        var options = new QoSOptions { FailureRatio = ratio };

        // Assert
        options.FailureRatio.Should().Be(ratio);
    }

    #endregion
}
