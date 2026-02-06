using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Ocelot.RateLimiting;
using Xunit;

namespace Ocelot.UnitTests.RateLimiting;

/// <summary>
/// Tests for <see cref="RateLimitOptions"/>.
/// </summary>
public class RateLimitOptionsTests
{
    #region Default Constructor Tests

    [Fact]
    public void DefaultConstructor_ShouldSetDefaultValues()
    {
        // Act
        var options = new RateLimitOptions();

        // Assert
        options.ClientIdHeader.Should().Be(RateLimitOptions.DefaultClientHeader);
        options.ClientWhitelist.Should().BeEmpty();
        options.EnableHeaders.Should().BeTrue();
        options.EnableRateLimiting.Should().BeTrue();
        options.StatusCode.Should().Be(RateLimitOptions.DefaultStatus429);
        options.QuotaMessage.Should().Be(RateLimitOptions.DefaultQuotaMessage);
        options.KeyPrefix.Should().Be(RateLimitOptions.DefaultCounterPrefix);
        options.Rule.Should().Be(RateLimitRule.Empty);
    }

    [Fact]
    public void DefaultClientHeader_ShouldBeOcClient()
    {
        // Assert
        RateLimitOptions.DefaultClientHeader.Should().Be("Oc-Client");
    }

    [Fact]
    public void DefaultCounterPrefix_ShouldBeOcelotRateLimiting()
    {
        // Assert
        RateLimitOptions.DefaultCounterPrefix.Should().Be("Ocelot.RateLimiting");
    }

    [Fact]
    public void DefaultStatus429_ShouldBe429()
    {
        // Assert
        RateLimitOptions.DefaultStatus429.Should().Be(429);
    }

    [Fact]
    public void DefaultQuotaMessage_ShouldHaveFormatPlaceholders()
    {
        // Assert
        RateLimitOptions.DefaultQuotaMessage.Should().Contain("{0}").And.Contain("{1}");
    }

    #endregion

    #region Bool Constructor Tests

    [Fact]
    public void BoolConstructor_WhenTrue_ShouldEnableRateLimiting()
    {
        // Act
        var options = new RateLimitOptions(true);

        // Assert
        options.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void BoolConstructor_WhenFalse_ShouldDisableRateLimiting()
    {
        // Act
        var options = new RateLimitOptions(false);

        // Assert
        options.EnableRateLimiting.Should().BeFalse();
    }

    [Fact]
    public void BoolConstructor_ShouldSetOtherDefaults()
    {
        // Act
        var options = new RateLimitOptions(true);

        // Assert
        options.ClientIdHeader.Should().Be(RateLimitOptions.DefaultClientHeader);
        options.ClientWhitelist.Should().BeEmpty();
        options.EnableHeaders.Should().BeTrue();
    }

    #endregion

    #region Full Constructor Tests

    [Fact]
    public void FullConstructor_ShouldSetAllProperties()
    {
        // Arrange
        var whitelist = new List<string> { "client1", "client2" };
        var rule = new RateLimitRule("5s", "2s", 100);

        // Act
        var options = new RateLimitOptions(
            true,
            "X-Client-Id",
            whitelist,
            true,
            "Custom quota message: {0}/{1}",
            "CustomPrefix",
            rule,
            503);

        // Assert
        options.EnableRateLimiting.Should().BeTrue();
        options.ClientIdHeader.Should().Be("X-Client-Id");
        options.ClientWhitelist.Should().BeEquivalentTo(whitelist);
        options.EnableHeaders.Should().BeTrue();
        options.QuotaMessage.Should().Be("Custom quota message: {0}/{1}");
        options.KeyPrefix.Should().Be("CustomPrefix");
        options.Rule.Should().Be(rule);
        options.StatusCode.Should().Be(503);
    }

    [Fact]
    public void FullConstructor_WithEmptyClientIdHeader_ShouldUseDefault()
    {
        // Act
        var options = new RateLimitOptions(
            true,
            "",
            new List<string>(),
            true,
            "",
            "",
            new RateLimitRule("1s", "0ms", 10),
            429);

        // Assert
        options.ClientIdHeader.Should().Be(RateLimitOptions.DefaultClientHeader);
    }

    [Fact]
    public void FullConstructor_WithNullClientIdHeader_ShouldUseDefault()
    {
        // Act
        var options = new RateLimitOptions(
            true,
            null,
            new List<string>(),
            true,
            "",
            "",
            new RateLimitRule("1s", "0ms", 10),
            429);

        // Assert
        options.ClientIdHeader.Should().Be(RateLimitOptions.DefaultClientHeader);
    }

    [Fact]
    public void FullConstructor_WithNullWhitelist_ShouldCreateEmptyList()
    {
        // Act
        var options = new RateLimitOptions(
            true,
            "Oc-Client",
            null,
            true,
            "",
            "",
            new RateLimitRule("1s", "0ms", 10),
            429);

        // Assert
        options.ClientWhitelist.Should().NotBeNull();
        options.ClientWhitelist.Should().BeEmpty();
    }

    [Fact]
    public void FullConstructor_WithEmptyKeyPrefix_ShouldUseDefault()
    {
        // Act
        var options = new RateLimitOptions(
            true,
            "Oc-Client",
            new List<string>(),
            true,
            "",
            "",
            new RateLimitRule("1s", "0ms", 10),
            429);

        // Assert
        options.KeyPrefix.Should().Be(RateLimitOptions.DefaultCounterPrefix);
    }

    [Fact]
    public void FullConstructor_WithEmptyQuotaMessage_ShouldUseDefault()
    {
        // Act
        var options = new RateLimitOptions(
            true,
            "Oc-Client",
            new List<string>(),
            true,
            "",
            "",
            new RateLimitRule("1s", "0ms", 10),
            429);

        // Assert
        options.QuotaMessage.Should().Be(RateLimitOptions.DefaultQuotaMessage);
    }

    #endregion

    #region FileRateLimitByHeaderRule Constructor Tests

    [Fact]
    public void FileRuleConstructor_WithNullRule_ShouldThrowArgumentNullException()
    {
        // Arrange
        FileRateLimitByHeaderRule nullRule = null;

        // Act
        Action act = () => new RateLimitOptions(nullRule);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void FileRuleConstructor_ShouldMapProperties()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            ClientIdHeader = "X-API-Key",
            ClientWhitelist = new List<string> { "trusted-client" },
            EnableRateLimiting = true,
            EnableHeaders = true,
            Period = "10s",
            Limit = 50,
            QuotaMessage = "Rate limit: {0}/{1}"
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.ClientIdHeader.Should().Be("X-API-Key");
        options.ClientWhitelist.Should().Contain("trusted-client");
        options.EnableRateLimiting.Should().BeTrue();
        options.EnableHeaders.Should().BeTrue();
        options.Rule.Period.Should().Be("10s");
        options.Rule.Limit.Should().Be(50);
    }

    [Fact]
    public void FileRuleConstructor_WithDisableRateLimitHeaders_ShouldInvert()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            DisableRateLimitHeaders = true,
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.EnableHeaders.Should().BeFalse();
    }

    [Fact]
    public void FileRuleConstructor_WithHttpStatusCode_ShouldUseIt()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            HttpStatusCode = 503,
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.StatusCode.Should().Be(503);
    }

    [Fact]
    public void FileRuleConstructor_WithStatusCode_ShouldUseIt()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            StatusCode = 503,
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.StatusCode.Should().Be(503);
    }

    [Fact]
    public void FileRuleConstructor_WithPeriodTimespan_ShouldConvertToWait()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = "1s",
            PeriodTimespan = 30, // 30 seconds
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.Rule.Wait.Should().Be("30s");
    }

    [Fact]
    public void FileRuleConstructor_WithQuotaExceededMessage_ShouldUseIt()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            QuotaExceededMessage = "Old style message: {0}/{1}",
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.QuotaMessage.Should().Be("Old style message: {0}/{1}");
    }

    [Fact]
    public void FileRuleConstructor_WithQuotaMessage_ShouldUseIt()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            QuotaMessage = "New style message: {0}/{1}",
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.QuotaMessage.Should().Be("New style message: {0}/{1}");
    }

    [Fact]
    public void FileRuleConstructor_WithRateLimitCounterPrefix_ShouldUseIt()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            RateLimitCounterPrefix = "OldPrefix",
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.KeyPrefix.Should().Be("OldPrefix");
    }

    [Fact]
    public void FileRuleConstructor_WithKeyPrefix_ShouldUseIt()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            KeyPrefix = "NewPrefix",
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.KeyPrefix.Should().Be("NewPrefix");
    }

    [Fact]
    public void FileRuleConstructor_WithNullLimit_ShouldUseZero()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = "1s",
            Limit = null
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.Rule.Limit.Should().Be(RateLimitRule.ZeroLimit);
    }

    [Fact]
    public void FileRuleConstructor_WithNullEnableRateLimiting_ShouldDefaultToTrue()
    {
        // Arrange
        var fileRule = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = null,
            Period = "1s",
            Limit = 10
        };

        // Act
        var options = new RateLimitOptions(fileRule);

        // Assert
        options.EnableRateLimiting.Should().BeTrue();
    }

    #endregion

    #region Copy Constructor Tests

    [Fact]
    public void CopyConstructor_WithNullOptions_ShouldThrowArgumentNullException()
    {
        // Arrange
        RateLimitOptions nullOptions = null;

        // Act
        Action act = () => new RateLimitOptions(nullOptions);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var whitelist = new List<string> { "client1" };
        var rule = new RateLimitRule("5s", "2s", 100);
        var original = new RateLimitOptions(
            true,
            "X-Client-Id",
            whitelist,
            true,
            "Custom message: {0}/{1}",
            "CustomPrefix",
            rule,
            503);

        // Act
        var copy = new RateLimitOptions(original);

        // Assert
        copy.EnableRateLimiting.Should().Be(original.EnableRateLimiting);
        copy.ClientIdHeader.Should().Be(original.ClientIdHeader);
        copy.ClientWhitelist.Should().BeEquivalentTo(original.ClientWhitelist);
        copy.EnableHeaders.Should().Be(original.EnableHeaders);
        copy.QuotaMessage.Should().Be(original.QuotaMessage);
        copy.KeyPrefix.Should().Be(original.KeyPrefix);
        copy.Rule.Should().Be(original.Rule);
        copy.StatusCode.Should().Be(original.StatusCode);
    }

    [Fact]
    public void CopyConstructor_WithEmptyValues_ShouldUseDefaults()
    {
        // Arrange
        var original = new RateLimitOptions(
            true,
            "",
            null,
            true,
            "",
            "",
            null,
            429);

        // Act
        var copy = new RateLimitOptions(original);

        // Assert
        copy.ClientIdHeader.Should().Be(RateLimitOptions.DefaultClientHeader);
        copy.ClientWhitelist.Should().NotBeNull();
        copy.QuotaMessage.Should().Be(RateLimitOptions.DefaultQuotaMessage);
        copy.KeyPrefix.Should().Be(RateLimitOptions.DefaultCounterPrefix);
        copy.Rule.Should().Be(RateLimitRule.Empty);
    }

    #endregion

    #region Init Properties Tests

    [Fact]
    public void InitProperties_ShouldBeSettable()
    {
        // Arrange
        var rule = new RateLimitRule("5s", "1s", 50);
        var whitelist = new List<string> { "client" };

        // Act
        var options = new RateLimitOptions
        {
            Rule = rule,
            ClientWhitelist = whitelist,
            ClientIdHeader = "Custom-Header",
            StatusCode = 503,
            QuotaMessage = "Custom message",
            KeyPrefix = "CustomPrefix",
            EnableRateLimiting = false,
            EnableHeaders = false
        };

        // Assert
        options.Rule.Should().Be(rule);
        options.ClientWhitelist.Should().BeEquivalentTo(whitelist);
        options.ClientIdHeader.Should().Be("Custom-Header");
        options.StatusCode.Should().Be(503);
        options.QuotaMessage.Should().Be("Custom message");
        options.KeyPrefix.Should().Be("CustomPrefix");
        options.EnableRateLimiting.Should().BeFalse();
        options.EnableHeaders.Should().BeFalse();
    }

    #endregion
}
