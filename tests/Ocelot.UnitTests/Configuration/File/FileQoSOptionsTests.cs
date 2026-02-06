using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileQoSOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileQoSOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetAllPropertiesToNull()
    {
        // Act
        var sut = new FileQoSOptions();

        // Assert
#pragma warning disable CS0618 // Obsolete properties
        sut.DurationOfBreak.Should().BeNull();
        sut.ExceptionsAllowedBeforeBreaking.Should().BeNull();
        sut.TimeoutValue.Should().BeNull();
#pragma warning restore CS0618
        sut.BreakDuration.Should().BeNull();
        sut.MinimumThroughput.Should().BeNull();
        sut.FailureRatio.Should().BeNull();
        sut.SamplingDuration.Should().BeNull();
        sut.Timeout.Should().BeNull();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = CreateFullyPopulatedFileQoSOptions();

        // Act
        var copy = new FileQoSOptions(original);

        // Assert
#pragma warning disable CS0618 // Obsolete properties
        copy.DurationOfBreak.Should().Be(original.DurationOfBreak);
        copy.ExceptionsAllowedBeforeBreaking.Should().Be(original.ExceptionsAllowedBeforeBreaking);
        copy.TimeoutValue.Should().Be(original.TimeoutValue);
#pragma warning restore CS0618
        copy.BreakDuration.Should().Be(original.BreakDuration);
        copy.MinimumThroughput.Should().Be(original.MinimumThroughput);
        copy.FailureRatio.Should().Be(original.FailureRatio);
        copy.SamplingDuration.Should().Be(original.SamplingDuration);
        copy.Timeout.Should().Be(original.Timeout);
    }

    [Fact]
    public void CopyConstructor_ShouldCopyNullValues()
    {
        // Arrange
        var original = new FileQoSOptions();

        // Act
        var copy = new FileQoSOptions(original);

        // Assert
        copy.BreakDuration.Should().BeNull();
        copy.MinimumThroughput.Should().BeNull();
        copy.FailureRatio.Should().BeNull();
        copy.SamplingDuration.Should().BeNull();
        copy.Timeout.Should().BeNull();
    }

    [Fact]
    public void QoSOptionsConstructor_ShouldCopyFromQoSOptions()
    {
        // Arrange
        var qosOptions = new QoSOptions
        {
            BreakDuration = 5000,
            MinimumThroughput = 10,
            FailureRatio = 0.5,
            SamplingDuration = 10000,
            Timeout = 30000
        };

        // Act
        var sut = new FileQoSOptions(qosOptions);

        // Assert
#pragma warning disable CS0618 // Obsolete properties
        sut.DurationOfBreak.Should().Be(5000);
        sut.ExceptionsAllowedBeforeBreaking.Should().Be(10);
        sut.TimeoutValue.Should().Be(30000);
#pragma warning restore CS0618
        sut.BreakDuration.Should().Be(5000);
        sut.MinimumThroughput.Should().Be(10);
        sut.FailureRatio.Should().Be(0.5);
        sut.SamplingDuration.Should().Be(10000);
        sut.Timeout.Should().Be(30000);
    }

    [Fact]
    public void DurationOfBreak_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
#pragma warning disable CS0618 // DurationOfBreak is obsolete
        sut.DurationOfBreak = 5000;

        // Assert
        sut.DurationOfBreak.Should().Be(5000);
#pragma warning restore CS0618
    }

    [Fact]
    public void BreakDuration_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.BreakDuration = 10000;

        // Assert
        sut.BreakDuration.Should().Be(10000);
    }

    [Fact]
    public void ExceptionsAllowedBeforeBreaking_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
#pragma warning disable CS0618 // ExceptionsAllowedBeforeBreaking is obsolete
        sut.ExceptionsAllowedBeforeBreaking = 5;

        // Assert
        sut.ExceptionsAllowedBeforeBreaking.Should().Be(5);
#pragma warning restore CS0618
    }

    [Fact]
    public void MinimumThroughput_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.MinimumThroughput = 10;

        // Assert
        sut.MinimumThroughput.Should().Be(10);
    }

    [Fact]
    public void FailureRatio_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.FailureRatio = 0.75;

        // Assert
        sut.FailureRatio.Should().Be(0.75);
    }

    [Fact]
    public void SamplingDuration_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.SamplingDuration = 60000;

        // Assert
        sut.SamplingDuration.Should().Be(60000);
    }

    [Fact]
    public void TimeoutValue_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
#pragma warning disable CS0618 // TimeoutValue is obsolete
        sut.TimeoutValue = 30000;

        // Assert
        sut.TimeoutValue.Should().Be(30000);
#pragma warning restore CS0618
    }

    [Fact]
    public void Timeout_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.Timeout = 15000;

        // Assert
        sut.Timeout.Should().Be(15000);
    }

    [Fact]
    public void AllProperties_ShouldSupportNull()
    {
        // Arrange
        var sut = CreateFullyPopulatedFileQoSOptions();

        // Act
#pragma warning disable CS0618 // Obsolete properties
        sut.DurationOfBreak = null;
        sut.ExceptionsAllowedBeforeBreaking = null;
        sut.TimeoutValue = null;
#pragma warning restore CS0618
        sut.BreakDuration = null;
        sut.MinimumThroughput = null;
        sut.FailureRatio = null;
        sut.SamplingDuration = null;
        sut.Timeout = null;

        // Assert
#pragma warning disable CS0618 // Obsolete properties
        sut.DurationOfBreak.Should().BeNull();
        sut.ExceptionsAllowedBeforeBreaking.Should().BeNull();
        sut.TimeoutValue.Should().BeNull();
#pragma warning restore CS0618
        sut.BreakDuration.Should().BeNull();
        sut.MinimumThroughput.Should().BeNull();
        sut.FailureRatio.Should().BeNull();
        sut.SamplingDuration.Should().BeNull();
        sut.Timeout.Should().BeNull();
    }

    [Fact]
    public void FailureRatio_ShouldSupportDecimalValues()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.FailureRatio = 0.333333;

        // Assert
        sut.FailureRatio.Should().BeApproximately(0.333333, 0.000001);
    }

    [Fact]
    public void FailureRatio_ShouldSupportZero()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.FailureRatio = 0.0;

        // Assert
        sut.FailureRatio.Should().Be(0.0);
    }

    [Fact]
    public void FailureRatio_ShouldSupportOne()
    {
        // Arrange
        var sut = new FileQoSOptions();

        // Act
        sut.FailureRatio = 1.0;

        // Assert
        sut.FailureRatio.Should().Be(1.0);
    }

    private static FileQoSOptions CreateFullyPopulatedFileQoSOptions()
    {
#pragma warning disable CS0618 // Obsolete properties
        return new FileQoSOptions
        {
            DurationOfBreak = 5000,
            BreakDuration = 5000,
            ExceptionsAllowedBeforeBreaking = 5,
            MinimumThroughput = 10,
            FailureRatio = 0.5,
            SamplingDuration = 60000,
            TimeoutValue = 30000,
            Timeout = 30000
        };
#pragma warning restore CS0618
    }
}
