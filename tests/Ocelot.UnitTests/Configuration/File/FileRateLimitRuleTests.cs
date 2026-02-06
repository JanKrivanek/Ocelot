using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileRateLimitRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileRateLimitRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetAllPropertiesToNull()
    {
        // Act
        var sut = new FileRateLimitRule();

        // Assert
        sut.EnableRateLimiting.Should().BeNull();
        sut.EnableHeaders.Should().BeNull();
        sut.Limit.Should().BeNull();
        sut.Period.Should().BeNull();
#pragma warning disable CS0618 // PeriodTimespan is obsolete
        sut.PeriodTimespan.Should().BeNull();
#pragma warning restore CS0618
        sut.Wait.Should().BeNull();
        sut.StatusCode.Should().BeNull();
        sut.QuotaMessage.Should().BeNull();
        sut.KeyPrefix.Should().BeNull();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = CreateFullyPopulatedFileRateLimitRule();

        // Act
        var copy = new FileRateLimitRule(original);

        // Assert
        copy.EnableRateLimiting.Should().Be(original.EnableRateLimiting);
        copy.EnableHeaders.Should().Be(original.EnableHeaders);
        copy.Limit.Should().Be(original.Limit);
        copy.Period.Should().Be(original.Period);
#pragma warning disable CS0618 // PeriodTimespan is obsolete
        copy.PeriodTimespan.Should().Be(original.PeriodTimespan);
#pragma warning restore CS0618
        copy.Wait.Should().Be(original.Wait);
        copy.StatusCode.Should().Be(original.StatusCode);
        copy.QuotaMessage.Should().Be(original.QuotaMessage);
        copy.KeyPrefix.Should().Be(original.KeyPrefix);
    }

    [Fact]
    public void CopyConstructor_ShouldThrowOnNull()
    {
        // Arrange
        FileRateLimitRule original = null;

        // Act
        Action act = () => new FileRateLimitRule(original);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyNullValues()
    {
        // Arrange
        var original = new FileRateLimitRule();

        // Act
        var copy = new FileRateLimitRule(original);

        // Assert
        copy.EnableRateLimiting.Should().BeNull();
        copy.Limit.Should().BeNull();
        copy.Period.Should().BeNull();
    }

    [Fact]
    public void EnableRateLimiting_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.EnableRateLimiting = true;

        // Assert
        sut.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void EnableRateLimiting_ShouldSupportFalse()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.EnableRateLimiting = false;

        // Assert
        sut.EnableRateLimiting.Should().BeFalse();
    }

    [Fact]
    public void EnableHeaders_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.EnableHeaders = true;

        // Assert
        sut.EnableHeaders.Should().BeTrue();
    }

    [Fact]
    public void Limit_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.Limit = 1000;

        // Assert
        sut.Limit.Should().Be(1000);
    }

    [Fact]
    public void Limit_ShouldSupportLargeValues()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.Limit = long.MaxValue;

        // Assert
        sut.Limit.Should().Be(long.MaxValue);
    }

    [Fact]
    public void Period_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.Period = "1h";

        // Assert
        sut.Period.Should().Be("1h");
    }

    [Theory]
    [InlineData("1ms")]
    [InlineData("1s")]
    [InlineData("1m")]
    [InlineData("1h")]
    [InlineData("1d")]
    [InlineData("100")]
    public void Period_ShouldSupportVariousFormats(string period)
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.Period = period;

        // Assert
        sut.Period.Should().Be(period);
    }

    [Fact]
    public void PeriodTimespan_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
#pragma warning disable CS0618 // PeriodTimespan is obsolete
        sut.PeriodTimespan = 60.5;

        // Assert
        sut.PeriodTimespan.Should().Be(60.5);
#pragma warning restore CS0618
    }

    [Fact]
    public void Wait_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.Wait = "30s";

        // Assert
        sut.Wait.Should().Be("30s");
    }

    [Theory]
    [InlineData("500ms")]
    [InlineData("10s")]
    [InlineData("5m")]
    [InlineData("1h")]
    public void Wait_ShouldSupportVariousFormats(string wait)
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.Wait = wait;

        // Assert
        sut.Wait.Should().Be(wait);
    }

    [Fact]
    public void StatusCode_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.StatusCode = 429;

        // Assert
        sut.StatusCode.Should().Be(429);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(503)]
    [InlineData(200)]
    public void StatusCode_ShouldSupportVariousCodes(int statusCode)
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.StatusCode = statusCode;

        // Assert
        sut.StatusCode.Should().Be(statusCode);
    }

    [Fact]
    public void QuotaMessage_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.QuotaMessage = "Rate limit exceeded. Try again later.";

        // Assert
        sut.QuotaMessage.Should().Be("Rate limit exceeded. Try again later.");
    }

    [Fact]
    public void KeyPrefix_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitRule();

        // Act
        sut.KeyPrefix = "MyApp.RateLimiting";

        // Assert
        sut.KeyPrefix.Should().Be("MyApp.RateLimiting");
    }

    [Fact]
    public void ToString_ShouldReturnEmptyString_WhenRateLimitingDisabled()
    {
        // Arrange
        var sut = new FileRateLimitRule { EnableRateLimiting = false };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString_WhenEnabled()
    {
        // Arrange
        var sut = new FileRateLimitRule
        {
            EnableRateLimiting = true,
            EnableHeaders = true,
            Limit = 100,
            Period = "1h",
            Wait = "30s"
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("H+");
        result.Should().Contain("100");
        result.Should().Contain("1h");
        result.Should().Contain("w30s");
    }

    [Fact]
    public void ToString_ShouldShowMinusSign_WhenHeadersDisabled()
    {
        // Arrange
        var sut = new FileRateLimitRule
        {
            EnableRateLimiting = true,
            EnableHeaders = false,
            Limit = 100,
            Period = "1h"
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("H-");
    }

    [Fact]
    public void ToString_ShouldUsePeriodTimespan_WhenWaitIsEmpty()
    {
        // Arrange
#pragma warning disable CS0618 // PeriodTimespan is obsolete
        var sut = new FileRateLimitRule
        {
            EnableRateLimiting = true,
            Limit = 100,
            Period = "1h",
            PeriodTimespan = 60.0
        };
#pragma warning restore CS0618

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("w60.000s");
    }

    [Fact]
    public void ToString_ShouldShowDash_WhenWaitIsEmpty()
    {
        // Arrange
        var sut = new FileRateLimitRule
        {
            EnableRateLimiting = true,
            Limit = 100,
            Period = "1h"
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("w-");
    }

    [Fact]
    public void None_ShouldBeDash()
    {
        // Assert
        FileRateLimitRule.None.Should().Be("-");
    }

    private static FileRateLimitRule CreateFullyPopulatedFileRateLimitRule()
    {
#pragma warning disable CS0618 // PeriodTimespan is obsolete
        return new FileRateLimitRule
        {
            EnableRateLimiting = true,
            EnableHeaders = true,
            Limit = 100,
            Period = "1h",
            PeriodTimespan = 60.0,
            Wait = "30s",
            StatusCode = 429,
            QuotaMessage = "Rate limit exceeded",
            KeyPrefix = "TestPrefix"
        };
#pragma warning restore CS0618
    }
}
