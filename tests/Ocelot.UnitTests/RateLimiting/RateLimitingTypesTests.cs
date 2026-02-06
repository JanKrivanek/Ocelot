using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Errors;
using Ocelot.RateLimiting;
using System.Globalization;
using Xunit;

namespace Ocelot.UnitTests.RateLimiting;

/// <summary>
/// Tests for <see cref="RateLimitCounter"/>.
/// </summary>
public class RateLimitCounterTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithDateTime_ShouldSetStartedAtAndTotal1()
    {
        // Arrange
        var startedAt = DateTime.UtcNow;

        // Act
        var counter = new RateLimitCounter(startedAt);

        // Assert
        counter.StartedAt.Should().Be(startedAt);
        counter.Total.Should().Be(1);
        counter.ExceededAt.Should().BeNull();
    }

    [Fact]
    public void Constructor_Full_ShouldSetAllProperties()
    {
        // Arrange
        var startedAt = DateTime.UtcNow;
        var exceededAt = DateTime.UtcNow.AddSeconds(5);
        long totalRequests = 100;

        // Act
        var counter = new RateLimitCounter(startedAt, exceededAt, totalRequests);

        // Assert
        counter.StartedAt.Should().Be(startedAt);
        counter.ExceededAt.Should().Be(exceededAt);
        counter.Total.Should().Be(totalRequests);
    }

    [Fact]
    public void Constructor_Full_WithNullExceededAt_ShouldSetNullExceededAt()
    {
        // Arrange
        var startedAt = DateTime.UtcNow;

        // Act
        var counter = new RateLimitCounter(startedAt, null, 50);

        // Assert
        counter.ExceededAt.Should().BeNull();
    }

    #endregion

    #region Mutable Fields Tests

    [Fact]
    public void Total_ShouldBeMutable()
    {
        // Arrange
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };

        // Act
        counter.Total = 100;

        // Assert
        counter.Total.Should().Be(100);
    }

    [Fact]
    public void ExceededAt_ShouldBeMutable()
    {
        // Arrange
        var counter = new RateLimitCounter(DateTime.UtcNow);
        var exceededAt = DateTime.UtcNow.AddSeconds(10);

        // Act
        counter.ExceededAt = exceededAt;

        // Assert
        counter.ExceededAt.Should().Be(exceededAt);
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_WithoutExceededAt_ShouldReturnFormattedString()
    {
        // Arrange
        var startedAt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);
        var counter = new RateLimitCounter(startedAt) { Total = 5 };

        // Act
        var result = counter.ToString();

        // Assert
        result.Should().Contain("5");
        result.Should().Contain(startedAt.ToString("O", CultureInfo.InvariantCulture));
        result.Should().NotContain("+");
    }

    [Fact]
    public void ToString_WithExceededAt_ShouldIncludeDuration()
    {
        // Arrange
        var startedAt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);
        var exceededAt = startedAt.AddSeconds(5);
        var counter = new RateLimitCounter(startedAt, exceededAt, 10);

        // Act
        var result = counter.ToString();

        // Assert
        result.Should().Contain("10");
        result.Should().Contain("+");
    }

    #endregion

    #region Struct Behavior Tests

    [Fact]
    public void Counter_IsValueType()
    {
        // Assert
        typeof(RateLimitCounter).IsValueType.Should().BeTrue();
    }

    [Fact]
    public void Counter_DefaultValue_ShouldHaveDefaultDateTimeAndZeroTotal()
    {
        // Arrange
        RateLimitCounter counter = default;

        // Assert
        counter.StartedAt.Should().Be(default(DateTime));
        counter.Total.Should().Be(0);
        counter.ExceededAt.Should().BeNull();
    }

    #endregion
}

/// <summary>
/// Tests for <see cref="ClientRequestIdentity"/>.
/// </summary>
public class ClientRequestIdentityTests
{
    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        // Act
        var identity = new ClientRequestIdentity("client123", "loadBalancerKey1");

        // Assert
        identity.ClientId.Should().Be("client123");
        identity.LoadBalancerKey.Should().Be("loadBalancerKey1");
    }

    [Fact]
    public void ToString_ShouldReturnClientIdColonLoadBalancerKey()
    {
        // Arrange
        var identity = new ClientRequestIdentity("myClient", "myRoute");

        // Act
        var result = identity.ToString();

        // Assert
        result.Should().Be("myClient:myRoute");
    }

    [Fact]
    public void Equality_SameValues_ShouldBeEqual()
    {
        // Arrange
        var identity1 = new ClientRequestIdentity("client", "key");
        var identity2 = new ClientRequestIdentity("client", "key");

        // Assert
        identity1.Should().Be(identity2);
        (identity1 == identity2).Should().BeTrue();
    }

    [Fact]
    public void Equality_DifferentValues_ShouldNotBeEqual()
    {
        // Arrange
        var identity1 = new ClientRequestIdentity("client1", "key");
        var identity2 = new ClientRequestIdentity("client2", "key");

        // Assert
        identity1.Should().NotBe(identity2);
    }

    [Fact]
    public void Identity_IsRecordStruct()
    {
        // Assert
        typeof(ClientRequestIdentity).IsValueType.Should().BeTrue();
    }
}

/// <summary>
/// Tests for <see cref="QuotaExceededError"/>.
/// </summary>
public class QuotaExceededErrorTests
{
    [Fact]
    public void Constructor_ShouldSetMessageAndHttpStatusCode()
    {
        // Arrange
        var message = "Rate limit exceeded";
        var statusCode = 429;

        // Act
        var error = new QuotaExceededError(message, statusCode);

        // Assert
        error.Message.Should().Be(message);
        error.HttpStatusCode.Should().Be(statusCode);
    }

    [Fact]
    public void Constructor_ShouldSetCorrectErrorCode()
    {
        // Act
        var error = new QuotaExceededError("message", 429);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.QuotaExceededError);
    }

    [Fact]
    public void Error_ShouldInheritFromErrorBaseClass()
    {
        // Arrange
        var error = new QuotaExceededError("message", 429);

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    [Fact]
    public void Constructor_WithDifferentStatusCodes_ShouldSetCorrectly()
    {
        // Act
        var error429 = new QuotaExceededError("message", 429);
        var error503 = new QuotaExceededError("message", 503);

        // Assert
        error429.HttpStatusCode.Should().Be(429);
        error503.HttpStatusCode.Should().Be(503);
    }
}

/// <summary>
/// Tests for <see cref="RateLimitHeaders"/>.
/// </summary>
public class RateLimitHeadersTests
{
    [Fact]
    public void Constructor_ShouldSetAllProperties()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var limit = 100L;
        var remaining = 50L;
        var reset = DateTime.UtcNow.AddMinutes(1);

        // Act
        var headers = new RateLimitHeaders(context, limit, remaining, reset);

        // Assert
        headers.Context.Should().Be(context);
        headers.Limit.Should().Be(limit);
        headers.Remaining.Should().Be(remaining);
        headers.Reset.Should().Be(reset);
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var reset = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        var headers = new RateLimitHeaders(context, 100, 50, reset);

        // Act
        var result = headers.ToString();

        // Assert
        result.Should().Contain("50/100");
        result.Should().Contain("resets at");
    }

    [Fact]
    public void Constructor_WithNegativeRemaining_ShouldAcceptIt()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act
        var headers = new RateLimitHeaders(context, 10, -5, DateTime.UtcNow);

        // Assert
        headers.Remaining.Should().Be(-5);
    }

    [Fact]
    public void Constructor_WithZeroLimit_ShouldAcceptIt()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act
        var headers = new RateLimitHeaders(context, 0, 0, DateTime.UtcNow);

        // Assert
        headers.Limit.Should().Be(0);
        headers.Remaining.Should().Be(0);
    }
}

/// <summary>
/// Tests for <see cref="RateLimitingHeaders"/>.
/// </summary>
public class RateLimitingHeadersTests
{
    [Fact]
    public void Retry_After_ShouldBeRetryAfterHeaderName()
    {
        // Assert
        RateLimitingHeaders.Retry_After.Should().Be("Retry-After");
    }

    [Fact]
    public void X_RateLimit_Limit_ShouldBeCorrectHeaderName()
    {
        // Assert
        RateLimitingHeaders.X_RateLimit_Limit.Should().Be("X-RateLimit-Limit");
    }

    [Fact]
    public void X_RateLimit_Remaining_ShouldBeCorrectHeaderName()
    {
        // Assert
        RateLimitingHeaders.X_RateLimit_Remaining.Should().Be("X-RateLimit-Remaining");
    }

    [Fact]
    public void X_RateLimit_Reset_ShouldBeCorrectHeaderName()
    {
        // Assert
        RateLimitingHeaders.X_RateLimit_Reset.Should().Be("X-RateLimit-Reset");
    }

    [Fact]
    public void Dash_ShouldBeDashCharacter()
    {
        // Assert
        RateLimitingHeaders.Dash.Should().Be('-');
    }

    [Fact]
    public void Underscore_ShouldBeUnderscoreCharacter()
    {
        // Assert
        RateLimitingHeaders.Underscore.Should().Be('_');
    }
}

/// <summary>
/// Tests for <see cref="RateLimitRule"/>.
/// </summary>
public class RateLimitRuleTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldSetAllProperties()
    {
        // Act
        var rule = new RateLimitRule("5s", "2s", 100);

        // Assert
        rule.Period.Should().Be("5s");
        rule.Wait.Should().Be("2s");
        rule.Limit.Should().Be(100);
    }

    [Fact]
    public void Constructor_WithEmptyPeriod_ShouldUseDefault()
    {
        // Act
        var rule = new RateLimitRule("", "1s", 10);

        // Assert
        rule.Period.Should().Be(RateLimitRule.DefaultPeriod);
    }

    [Fact]
    public void Constructor_WithNullPeriod_ShouldUseDefault()
    {
        // Act
        var rule = new RateLimitRule(null, "1s", 10);

        // Assert
        rule.Period.Should().Be(RateLimitRule.DefaultPeriod);
    }

    [Fact]
    public void Constructor_WithEmptyWait_ShouldUseZeroWait()
    {
        // Act
        var rule = new RateLimitRule("1s", "", 10);

        // Assert
        rule.Wait.Should().Be(RateLimitRule.ZeroWait);
    }

    [Fact]
    public void Constructor_WithNullWait_ShouldUseZeroWait()
    {
        // Act
        var rule = new RateLimitRule("1s", null, 10);

        // Assert
        rule.Wait.Should().Be(RateLimitRule.ZeroWait);
    }

    [Fact]
    public void Constructor_WithNegativeLimit_ShouldUseAbsoluteValue()
    {
        // Act
        var rule = new RateLimitRule("1s", "0ms", -100);

        // Assert
        rule.Limit.Should().Be(100);
    }

    #endregion

    #region Static Constants Tests

    [Fact]
    public void DefaultPeriod_ShouldBe1s()
    {
        // Assert
        RateLimitRule.DefaultPeriod.Should().Be("1s");
    }

    [Fact]
    public void ZeroWait_ShouldBe0ms()
    {
        // Assert
        RateLimitRule.ZeroWait.Should().Be("0ms");
    }

    [Fact]
    public void ZeroLimit_ShouldBe0()
    {
        // Assert
        RateLimitRule.ZeroLimit.Should().Be(0L);
    }

    [Fact]
    public void Empty_ShouldHaveDefaultValues()
    {
        // Assert
        RateLimitRule.Empty.Period.Should().Be(RateLimitRule.DefaultPeriod);
        RateLimitRule.Empty.Wait.Should().Be(RateLimitRule.ZeroWait);
        RateLimitRule.Empty.Limit.Should().Be(RateLimitRule.ZeroLimit);
    }

    #endregion

    #region PeriodSpan Tests

    [Fact]
    public void PeriodSpan_ShouldBeLazyEvaluated()
    {
        // Arrange
        var rule = new RateLimitRule("5s", "0ms", 10);

        // Act
        var span1 = rule.PeriodSpan;
        var span2 = rule.PeriodSpan;

        // Assert
        span1.Should().Be(span2);
        span1.TotalSeconds.Should().Be(5);
    }

    [Theory]
    [InlineData("1s", 1)]
    [InlineData("30s", 30)]
    [InlineData("1m", 60)]
    [InlineData("1h", 3600)]
    [InlineData("1d", 86400)]
    public void PeriodSpan_ShouldParseCorrectly(string period, double expectedSeconds)
    {
        // Arrange
        var rule = new RateLimitRule(period, "0ms", 10);

        // Act
        var span = rule.PeriodSpan;

        // Assert
        span.TotalSeconds.Should().BeApproximately(expectedSeconds, 0.01);
    }

    #endregion

    #region WaitSpan Tests

    [Fact]
    public void WaitSpan_ShouldBeLazyEvaluated()
    {
        // Arrange
        var rule = new RateLimitRule("1s", "5s", 10);

        // Act
        var span1 = rule.WaitSpan;
        var span2 = rule.WaitSpan;

        // Assert
        span1.Should().Be(span2);
        span1.TotalSeconds.Should().Be(5);
    }

    [Theory]
    [InlineData("1s", 1)]
    [InlineData("30s", 30)]
    [InlineData("1m", 60)]
    [InlineData("0ms", 0)]
    public void WaitSpan_ShouldParseCorrectly(string wait, double expectedSeconds)
    {
        // Arrange
        var rule = new RateLimitRule("1s", wait, 10);

        // Act
        var span = rule.WaitSpan;

        // Assert
        span.TotalSeconds.Should().BeApproximately(expectedSeconds, 0.01);
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var rule = new RateLimitRule("5s", "2s", 100);

        // Act
        var result = rule.ToString();

        // Assert
        result.Should().Be("100/5s/w2s");
    }

    #endregion

    #region ParseTimespan Tests

    [Theory]
    [InlineData("1ms", 1)]
    [InlineData("100ms", 100)]
    [InlineData("1000ms", 1000)]
    public void ParseTimespan_Milliseconds_ShouldParseCorrectly(string input, double expectedMs)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        result.TotalMilliseconds.Should().BeApproximately(expectedMs, 0.01);
    }

    [Theory]
    [InlineData("1s", 1)]
    [InlineData("30s", 30)]
    [InlineData("60s", 60)]
    public void ParseTimespan_Seconds_ShouldParseCorrectly(string input, double expectedSeconds)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        result.TotalSeconds.Should().BeApproximately(expectedSeconds, 0.01);
    }

    [Theory]
    [InlineData("1m", 1)]
    [InlineData("30m", 30)]
    [InlineData("60m", 60)]
    public void ParseTimespan_Minutes_ShouldParseCorrectly(string input, double expectedMinutes)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        result.TotalMinutes.Should().BeApproximately(expectedMinutes, 0.01);
    }

    [Theory]
    [InlineData("1h", 1)]
    [InlineData("24h", 24)]
    public void ParseTimespan_Hours_ShouldParseCorrectly(string input, double expectedHours)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        result.TotalHours.Should().BeApproximately(expectedHours, 0.01);
    }

    [Theory]
    [InlineData("1d", 1)]
    [InlineData("7d", 7)]
    public void ParseTimespan_Days_ShouldParseCorrectly(string input, double expectedDays)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        result.TotalDays.Should().BeApproximately(expectedDays, 0.01);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ParseTimespan_EmptyOrNull_ShouldReturnZero(string input)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        result.Should().Be(TimeSpan.Zero);
    }

    [Theory]
    [InlineData("100", 100)] // No unit defaults to milliseconds
    public void ParseTimespan_NoUnit_ShouldDefaultToMilliseconds(string input, double expectedMs)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        result.TotalMilliseconds.Should().BeApproximately(expectedMs, 0.01);
    }

    [Fact]
    public void ParseTimespan_InvalidUnit_ShouldThrowFormatException()
    {
        // Act
        Action act = () => RateLimitRule.ParseTimespan("1x");

        // Assert
        act.Should().Throw<FormatException>()
            .WithMessage("*unknown*unit*");
    }

    [Fact]
    public void ParseTimespan_NoDigits_ShouldThrowFormatException()
    {
        // Act
        Action act = () => RateLimitRule.ParseTimespan("abc");

        // Assert
        act.Should().Throw<FormatException>()
            .WithMessage("*doesn't include any digits*");
    }

    [Fact]
    public void ParseTimespan_NegativeValue_ShouldUseAbsoluteValue()
    {
        // Act
        var result = RateLimitRule.ParseTimespan("-5s");

        // Assert
        result.TotalSeconds.Should().Be(5);
    }

    [Theory]
    [InlineData("1.5s", 1.5)]
    [InlineData("2.5m", 2.5)]
    public void ParseTimespan_DecimalValues_ShouldParseCorrectly(string input, double expectedValue)
    {
        // Act
        var result = RateLimitRule.ParseTimespan(input);

        // Assert
        if (input.EndsWith("s"))
            result.TotalSeconds.Should().BeApproximately(expectedValue, 0.01);
        else if (input.EndsWith("m"))
            result.TotalMinutes.Should().BeApproximately(expectedValue, 0.01);
    }

    [Fact]
    public void ParseTimespan_WithWhitespace_ShouldTrim()
    {
        // Act
        var result = RateLimitRule.ParseTimespan("  5s  ");

        // Assert
        result.TotalSeconds.Should().Be(5);
    }

    [Theory]
    [InlineData("1S")]
    [InlineData("1M")]
    [InlineData("1H")]
    [InlineData("1D")]
    [InlineData("1MS")]
    public void ParseTimespan_CaseInsensitive_ShouldWork(string input)
    {
        // Act
        Action act = () => RateLimitRule.ParseTimespan(input);

        // Assert
        act.Should().NotThrow();
    }

    #endregion
}
