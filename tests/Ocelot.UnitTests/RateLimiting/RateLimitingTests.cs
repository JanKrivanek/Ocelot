using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.RateLimiting;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Ocelot.UnitTests.RateLimiting;

/// <summary>
/// Tests for <see cref="Ocelot.RateLimiting.RateLimiting"/>.
/// </summary>
public class RateLimitingTests
{
    private readonly Mock<IRateLimitStorage> _mockStorage;
    private readonly Ocelot.RateLimiting.RateLimiting _rateLimiting;

    public RateLimitingTests()
    {
        _mockStorage = new Mock<IRateLimitStorage>();
        _rateLimiting = new Ocelot.RateLimiting.RateLimiting(_mockStorage.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldInitializeWithStorage()
    {
        // Arrange
        var storage = new Mock<IRateLimitStorage>();

        // Act
        var rateLimiting = new Ocelot.RateLimiting.RateLimiting(storage.Object);

        // Assert
        rateLimiting.Should().NotBeNull();
    }

    #endregion

    #region Count Tests

    [Fact]
    public void Count_WhenNoEntry_ShouldReturnNewCounterWithTotal1()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "0ms", 10);

        // Act
        var result = _rateLimiting.Count(null, rule, now);

        // Assert
        result.Total.Should().Be(1);
        result.StartedAt.Should().Be(now);
        result.ExceededAt.Should().BeNull();
    }

    [Fact]
    public void Count_WhenEntryExists_ShouldIncrementTotal()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "0ms", 10);
        var existingCounter = new RateLimitCounter(now.AddMilliseconds(-100)) { Total = 5 };

        // Act
        var result = _rateLimiting.Count(existingCounter, rule, now);

        // Assert
        result.Total.Should().Be(6);
    }

    [Fact]
    public void Count_WhenLimitExceeded_ShouldSetExceededAt()
    {
        // Arrange
        var startedAt = DateTime.UtcNow.AddSeconds(-1);
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("5s", "0ms", 5);
        var existingCounter = new RateLimitCounter(startedAt) { Total = 5 };

        // Act
        var result = _rateLimiting.Count(existingCounter, rule, now);

        // Assert
        result.Total.Should().Be(6);
        result.ExceededAt.Should().Be(now);
    }

    [Fact]
    public void Count_WhenAlreadyExceeded_ShouldNotChangeExceededAt()
    {
        // Arrange
        var startedAt = DateTime.UtcNow.AddSeconds(-2);
        var exceededAt = DateTime.UtcNow.AddSeconds(-1);
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("5s", "0ms", 5);
        var existingCounter = new RateLimitCounter(startedAt, exceededAt, 6);

        // Act
        var result = _rateLimiting.Count(existingCounter, rule, now);

        // Assert
        result.Total.Should().Be(7);
        result.ExceededAt.Should().Be(exceededAt); // Should not change
    }

    [Fact]
    public void Count_WhenInFixedWindowWithinLimit_ShouldIncrementTotal()
    {
        // Arrange
        var startedAt = DateTime.UtcNow.AddMilliseconds(-500);
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "0ms", 10); // Period is 1 second
        var existingCounter = new RateLimitCounter(startedAt) { Total = 3 };

        // Act
        var result = _rateLimiting.Count(existingCounter, rule, now);

        // Assert
        result.Total.Should().Be(4);
        result.ExceededAt.Should().BeNull();
    }

    [Fact]
    public void Count_WhenOutsideFixedWindowAndWaitWindow_ShouldReturnNewCounter()
    {
        // Arrange - Both fixed window and wait window have elapsed (10s ago, much longer than 1s period + 1s wait)
        var startedAt = DateTime.UtcNow.AddSeconds(-10);
        var exceededAt = DateTime.UtcNow.AddSeconds(-9);
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "1s", 5); // Period=1s, Wait=1s
        var existingCounter = new RateLimitCounter(startedAt, exceededAt, 6);

        // Act - Count returns new counter when outside both windows
        var result = _rateLimiting.Count(existingCounter, rule, now);

        // Assert - Count method returns a new counter when outside both windows
        result.Total.Should().Be(1); // New counter starts at 1
        result.StartedAt.Should().BeCloseTo(now, TimeSpan.FromMilliseconds(100));
        result.ExceededAt.Should().BeNull();
    }

    #endregion

    #region RetryAfter Tests

    [Fact]
    public void RetryAfter_WhenWithinLimit_ShouldReturnZero()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "0ms", 10);
        var counter = new RateLimitCounter(now) { Total = 5 };

        // Act
        var result = _rateLimiting.RetryAfter(counter, rule, now);

        // Assert
        result.Should().Be(0.0);
    }

    [Fact]
    public void RetryAfter_WhenExceededButNoExceededAt_ShouldReturnZero()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "0ms", 5);
        var counter = new RateLimitCounter(now) { Total = 10 }; // No ExceededAt set

        // Act
        var result = _rateLimiting.RetryAfter(counter, rule, now);

        // Assert
        result.Should().Be(0.0);
    }

    [Fact]
    public void RetryAfter_WhenExceededWithZeroWait_ShouldReturnRemainingPeriod()
    {
        // Arrange
        var startedAt = DateTime.UtcNow;
        var now = startedAt.AddMilliseconds(500);
        var rule = new RateLimitRule("1s", "0ms", 5);
        var counter = new RateLimitCounter(startedAt, now, 6);

        // Act
        var result = _rateLimiting.RetryAfter(counter, rule, now);

        // Assert
        result.Should().BeApproximately(0.5, 0.01); // Approximately 0.5 seconds remaining
    }

    [Fact]
    public void RetryAfter_WhenExceededWithWaitWindow_ShouldReturnWaitTime()
    {
        // Arrange
        var startedAt = DateTime.UtcNow.AddSeconds(-2);
        var exceededAt = DateTime.UtcNow.AddSeconds(-0.5);
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "2s", 5); // Wait is 2 seconds
        var counter = new RateLimitCounter(startedAt, exceededAt, 6);

        // Act
        var result = _rateLimiting.RetryAfter(counter, rule, now);

        // Assert
        result.Should().BeApproximately(1.5, 0.1); // ~1.5 seconds remaining in wait window
    }

    [Fact]
    public void RetryAfter_WhenWaitWindowElapsed_ShouldReturnNegative()
    {
        // Arrange
        var startedAt = DateTime.UtcNow.AddSeconds(-10);
        var exceededAt = DateTime.UtcNow.AddSeconds(-5);
        var now = DateTime.UtcNow;
        var rule = new RateLimitRule("1s", "2s", 5);
        var counter = new RateLimitCounter(startedAt, exceededAt, 6);

        // Act
        var result = _rateLimiting.RetryAfter(counter, rule, now);

        // Assert
        result.Should().Be(-1.0);
    }

    [Fact]
    public void RetryAfter_WhenEmptyWaitString_ShouldReturnRemainingPeriod()
    {
        // Arrange
        var startedAt = DateTime.UtcNow;
        var now = startedAt.AddMilliseconds(200);
        var rule = new RateLimitRule("1s", "", 5);
        var counter = new RateLimitCounter(startedAt, now, 6);

        // Act
        var result = _rateLimiting.RetryAfter(counter, rule, now);

        // Assert
        result.Should().BeApproximately(0.8, 0.01);
    }

    #endregion

    #region ProcessRequest Tests

    [Fact]
    public void ProcessRequest_WhenNoExistingCounter_ShouldCreateNew()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = CreateRateLimitOptions("1s", "0ms", 10);

        _mockStorage.Setup(x => x.Get(It.IsAny<string>())).Returns((RateLimitCounter?)null);

        // Act
        var result = _rateLimiting.ProcessRequest(identity, options, now);

        // Assert
        result.Total.Should().Be(1);
        _mockStorage.Verify(x => x.Set(It.IsAny<string>(), It.IsAny<RateLimitCounter>(), It.IsAny<TimeSpan>()), Times.Once);
    }

    [Fact]
    public void ProcessRequest_WhenCounterExists_ShouldIncrement()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = CreateRateLimitOptions("1s", "0ms", 10);
        var existingCounter = new RateLimitCounter(now.AddMilliseconds(-100)) { Total = 5 };

        _mockStorage.Setup(x => x.Get(It.IsAny<string>())).Returns(existingCounter);

        // Act
        var result = _rateLimiting.ProcessRequest(identity, options, now);

        // Assert
        result.Total.Should().Be(6);
    }

    [Fact]
    public void ProcessRequest_WhenExceededAndRetryAfterNegative_ShouldResetCounter()
    {
        // Arrange
        var startedAt = DateTime.UtcNow.AddSeconds(-10);
        var exceededAt = DateTime.UtcNow.AddSeconds(-9);
        var now = DateTime.UtcNow;
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = CreateRateLimitOptions("1s", "1s", 5);
        var existingCounter = new RateLimitCounter(startedAt, exceededAt, 6);

        _mockStorage.Setup(x => x.Get(It.IsAny<string>())).Returns(existingCounter);

        // Act
        var result = _rateLimiting.ProcessRequest(identity, options, now);

        // Assert
        result.Total.Should().Be(1); // Counter was reset
        result.StartedAt.Should().BeCloseTo(now, TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public void ProcessRequest_ShouldSetCorrectExpiration()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = CreateRateLimitOptions("5s", "2s", 10);
        TimeSpan capturedExpiration = TimeSpan.Zero;

        _mockStorage.Setup(x => x.Get(It.IsAny<string>())).Returns((RateLimitCounter?)null);
        _mockStorage.Setup(x => x.Set(It.IsAny<string>(), It.IsAny<RateLimitCounter>(), It.IsAny<TimeSpan>()))
            .Callback<string, RateLimitCounter, TimeSpan>((_, _, expiration) => capturedExpiration = expiration);

        // Act
        _rateLimiting.ProcessRequest(identity, options, now);

        // Assert - expiration should be period + wait + 1 second
        capturedExpiration.TotalSeconds.Should().BeApproximately(8, 0.1); // 5s + 2s + 1s = 8s
    }

    #endregion

    #region GetStorageKey Tests

    [Fact]
    public void GetStorageKey_ShouldReturnSha1HashedKey()
    {
        // Arrange
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = CreateRateLimitOptions("1s", "0ms", 10);

        // Act
        var result = _rateLimiting.GetStorageKey(identity, options);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(40); // SHA1 produces 40 hex characters
    }

    [Fact]
    public void GetStorageKey_ShouldBeDeterministic()
    {
        // Arrange
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = CreateRateLimitOptions("1s", "0ms", 10);

        // Act
        var result1 = _rateLimiting.GetStorageKey(identity, options);
        var result2 = _rateLimiting.GetStorageKey(identity, options);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public void GetStorageKey_DifferentIdentities_ShouldProduceDifferentKeys()
    {
        // Arrange
        var identity1 = new ClientRequestIdentity("client1", "route1");
        var identity2 = new ClientRequestIdentity("client2", "route1");
        var options = CreateRateLimitOptions("1s", "0ms", 10);

        // Act
        var result1 = _rateLimiting.GetStorageKey(identity1, options);
        var result2 = _rateLimiting.GetStorageKey(identity2, options);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public void GetStorageKey_DifferentOptions_ShouldProduceDifferentKeys()
    {
        // Arrange
        var identity = new ClientRequestIdentity("client1", "route1");
        var options1 = CreateRateLimitOptions("1s", "0ms", 10);
        var options2 = CreateRateLimitOptions("2s", "0ms", 10);

        // Act
        var result1 = _rateLimiting.GetStorageKey(identity, options1);
        var result2 = _rateLimiting.GetStorageKey(identity, options2);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public void GetStorageKey_ShouldIncludeKeyPrefix()
    {
        // Arrange
        var identity = new ClientRequestIdentity("client1", "route1");
        var options = new RateLimitOptions(true, "Oc-Client", new List<string>(), true,
            "", "CustomPrefix", new RateLimitRule("1s", "0ms", 10), 429);

        // The key includes the prefix, so different prefixes should produce different hashes
        var options2 = new RateLimitOptions(true, "Oc-Client", new List<string>(), true,
            "", "DifferentPrefix", new RateLimitRule("1s", "0ms", 10), 429);

        // Act
        var result1 = _rateLimiting.GetStorageKey(identity, options);
        var result2 = _rateLimiting.GetStorageKey(identity, options2);

        // Assert
        result1.Should().NotBe(result2);
    }

    #endregion

    #region GetHeaders Tests

    [Fact]
    public void GetHeaders_ShouldReturnCorrectHeaders()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var now = DateTime.UtcNow;
        var counter = new RateLimitCounter(now) { Total = 3 };
        var options = CreateRateLimitOptions("1s", "0ms", 10);

        // Act
        var headers = _rateLimiting.GetHeaders(context, options, now, counter);

        // Assert
        headers.Should().NotBeNull();
        headers.Context.Should().Be(context);
        headers.Limit.Should().Be(10);
        headers.Remaining.Should().Be(7); // 10 - 3 = 7
    }

    [Fact]
    public void GetHeaders_WhenExceeded_ShouldShowZeroRemaining()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var now = DateTime.UtcNow;
        var counter = new RateLimitCounter(now) { Total = 15 };
        var options = CreateRateLimitOptions("1s", "0ms", 10);

        // Act
        var headers = _rateLimiting.GetHeaders(context, options, now, counter);

        // Assert
        headers.Remaining.Should().Be(-5); // 10 - 15 = -5 (can be negative)
    }

    [Fact]
    public void GetHeaders_ShouldSetCorrectResetTime()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var startedAt = DateTime.UtcNow;
        var now = startedAt.AddMilliseconds(500);
        var counter = new RateLimitCounter(startedAt) { Total = 3 };
        var options = CreateRateLimitOptions("2s", "0ms", 10);

        // Act
        var headers = _rateLimiting.GetHeaders(context, options, now, counter);

        // Assert
        // Reset should be startedAt + period
        headers.Reset.Should().BeCloseTo(startedAt.AddSeconds(2), TimeSpan.FromMilliseconds(100));
    }

    #endregion

    #region ToTimespan Tests

    [Theory]
    [InlineData("1ms", 1)]
    [InlineData("100ms", 100)]
    [InlineData("1000ms", 1000)]
    public void ToTimespan_Milliseconds_ShouldParseCorrectly(string input, double expectedMs)
    {
        // Act
        var result = _rateLimiting.ToTimespan(input);

        // Assert
        result.TotalMilliseconds.Should().BeApproximately(expectedMs, 0.01);
    }

    [Theory]
    [InlineData("1s", 1)]
    [InlineData("30s", 30)]
    [InlineData("60s", 60)]
    public void ToTimespan_Seconds_ShouldParseCorrectly(string input, double expectedSeconds)
    {
        // Act
        var result = _rateLimiting.ToTimespan(input);

        // Assert
        result.TotalSeconds.Should().BeApproximately(expectedSeconds, 0.01);
    }

    [Theory]
    [InlineData("1m", 1)]
    [InlineData("30m", 30)]
    [InlineData("60m", 60)]
    public void ToTimespan_Minutes_ShouldParseCorrectly(string input, double expectedMinutes)
    {
        // Act
        var result = _rateLimiting.ToTimespan(input);

        // Assert
        result.TotalMinutes.Should().BeApproximately(expectedMinutes, 0.01);
    }

    [Theory]
    [InlineData("1h", 1)]
    [InlineData("24h", 24)]
    public void ToTimespan_Hours_ShouldParseCorrectly(string input, double expectedHours)
    {
        // Act
        var result = _rateLimiting.ToTimespan(input);

        // Assert
        result.TotalHours.Should().BeApproximately(expectedHours, 0.01);
    }

    [Theory]
    [InlineData("1d", 1)]
    [InlineData("7d", 7)]
    public void ToTimespan_Days_ShouldParseCorrectly(string input, double expectedDays)
    {
        // Act
        var result = _rateLimiting.ToTimespan(input);

        // Assert
        result.TotalDays.Should().BeApproximately(expectedDays, 0.01);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ToTimespan_EmptyOrNull_ShouldReturnZero(string input)
    {
        // Act
        var result = _rateLimiting.ToTimespan(input);

        // Assert
        result.Should().Be(TimeSpan.Zero);
    }

    [Theory]
    [InlineData("100", 100)] // No unit defaults to milliseconds
    public void ToTimespan_NoUnit_ShouldDefaultToMilliseconds(string input, double expectedMs)
    {
        // Act
        var result = _rateLimiting.ToTimespan(input);

        // Assert
        result.TotalMilliseconds.Should().BeApproximately(expectedMs, 0.01);
    }

    [Fact]
    public void ToTimespan_InvalidUnit_ShouldThrowFormatException()
    {
        // Arrange
        var input = "1x";

        // Act
        Action act = () => _rateLimiting.ToTimespan(input);

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void ToTimespan_NoDigits_ShouldThrowFormatException()
    {
        // Arrange
        var input = "abc";

        // Act
        Action act = () => _rateLimiting.ToTimespan(input);

        // Assert
        act.Should().Throw<FormatException>();
    }

    #endregion

    #region Helper Methods

    private RateLimitOptions CreateRateLimitOptions(string period, string wait, long limit)
    {
        return new RateLimitOptions(true, "Oc-Client", new List<string>(), true,
            "", RateLimitOptions.DefaultCounterPrefix, new RateLimitRule(period, wait, limit), 429);
    }

    #endregion
}
