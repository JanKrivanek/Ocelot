using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileRateLimitByHeaderRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileRateLimitRule()
    {
        // Arrange & Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitRule>();
    }

    [Fact]
    public void CopyConstructor_FileRateLimitRule_ShouldCopyBaseClassProperties()
    {
        // Arrange
        var original = new FileRateLimitRule
        {
            EnableRateLimiting = true,
            EnableHeaders = true,
            Limit = 100,
            Period = "1h"
        };

        // Act
        var sut = new FileRateLimitByHeaderRule(original);

        // Assert
        sut.EnableRateLimiting.Should().Be(original.EnableRateLimiting);
        sut.EnableHeaders.Should().Be(original.EnableHeaders);
        sut.Limit.Should().Be(original.Limit);
        sut.Period.Should().Be(original.Period);
    }

    [Fact]
    public void CopyConstructor_FileRateLimitByHeaderRule_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            EnableHeaders = true,
            Limit = 100,
            Period = "1h",
            ClientIdHeader = "X-Client-Id",
            ClientWhitelist = new List<string> { "client1", "client2" }
        };
#pragma warning disable CS0618 // Obsolete properties
        original.DisableRateLimitHeaders = true;
        original.HttpStatusCode = 503;
        original.QuotaExceededMessage = "Quota exceeded!";
        original.RateLimitCounterPrefix = "test-prefix";
#pragma warning restore CS0618

        // Act
        var copy = new FileRateLimitByHeaderRule(original);

        // Assert
        copy.EnableRateLimiting.Should().Be(original.EnableRateLimiting);
        copy.EnableHeaders.Should().Be(original.EnableHeaders);
        copy.Limit.Should().Be(original.Limit);
        copy.Period.Should().Be(original.Period);
        copy.ClientIdHeader.Should().Be(original.ClientIdHeader);
        copy.ClientWhitelist.Should().BeEquivalentTo(original.ClientWhitelist);
#pragma warning disable CS0618 // Obsolete properties
        copy.DisableRateLimitHeaders.Should().Be(original.DisableRateLimitHeaders);
        copy.HttpStatusCode.Should().Be(original.HttpStatusCode);
        copy.QuotaExceededMessage.Should().Be(original.QuotaExceededMessage);
        copy.RateLimitCounterPrefix.Should().Be(original.RateLimitCounterPrefix);
#pragma warning restore CS0618
    }

    [Fact]
    public void ClientIdHeader_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
        sut.ClientIdHeader.Should().BeNull();
    }

    [Fact]
    public void ClientIdHeader_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule();

        // Act
        sut.ClientIdHeader = "X-Client-Id";

        // Assert
        sut.ClientIdHeader.Should().Be("X-Client-Id");
    }

    [Fact]
    public void ClientWhitelist_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
        sut.ClientWhitelist.Should().BeNull();
    }

    [Fact]
    public void ClientWhitelist_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule();

        // Act
        sut.ClientWhitelist = new List<string> { "whitelisted-client-1", "whitelisted-client-2" };

        // Assert
        sut.ClientWhitelist.Should().HaveCount(2);
        sut.ClientWhitelist.Should().Contain("whitelisted-client-1");
        sut.ClientWhitelist.Should().Contain("whitelisted-client-2");
    }

    [Fact]
    public void DisableRateLimitHeaders_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
#pragma warning disable CS0618 // DisableRateLimitHeaders is obsolete
        sut.DisableRateLimitHeaders.Should().BeNull();
#pragma warning restore CS0618
    }

    [Fact]
    public void DisableRateLimitHeaders_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule();

        // Act
#pragma warning disable CS0618 // DisableRateLimitHeaders is obsolete
        sut.DisableRateLimitHeaders = true;

        // Assert
        sut.DisableRateLimitHeaders.Should().BeTrue();
#pragma warning restore CS0618
    }

    [Fact]
    public void HttpStatusCode_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
#pragma warning disable CS0618 // HttpStatusCode is obsolete
        sut.HttpStatusCode.Should().BeNull();
#pragma warning restore CS0618
    }

    [Fact]
    public void HttpStatusCode_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule();

        // Act
#pragma warning disable CS0618 // HttpStatusCode is obsolete
        sut.HttpStatusCode = 429;

        // Assert
        sut.HttpStatusCode.Should().Be(429);
#pragma warning restore CS0618
    }

    [Fact]
    public void QuotaExceededMessage_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
#pragma warning disable CS0618 // QuotaExceededMessage is obsolete
        sut.QuotaExceededMessage.Should().BeNull();
#pragma warning restore CS0618
    }

    [Fact]
    public void QuotaExceededMessage_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule();

        // Act
#pragma warning disable CS0618 // QuotaExceededMessage is obsolete
        sut.QuotaExceededMessage = "Rate limit exceeded!";

        // Assert
        sut.QuotaExceededMessage.Should().Be("Rate limit exceeded!");
#pragma warning restore CS0618
    }

    [Fact]
    public void RateLimitCounterPrefix_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByHeaderRule();

        // Assert
#pragma warning disable CS0618 // RateLimitCounterPrefix is obsolete
        sut.RateLimitCounterPrefix.Should().BeNull();
#pragma warning restore CS0618
    }

    [Fact]
    public void RateLimitCounterPrefix_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule();

        // Act
#pragma warning disable CS0618 // RateLimitCounterPrefix is obsolete
        sut.RateLimitCounterPrefix = "MyApp.RateLimiting";

        // Assert
        sut.RateLimitCounterPrefix.Should().Be("MyApp.RateLimiting");
#pragma warning restore CS0618
    }

    [Fact]
    public void ToString_ShouldReturnEmptyString_WhenRateLimitingDisabled()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule { EnableRateLimiting = false };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString_WhenEnabled()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            EnableHeaders = true,
            Limit = 100,
            Period = "1h",
            ClientIdHeader = "X-Client-Id",
            ClientWhitelist = new List<string> { "client1", "client2" }
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("H+");
        result.Should().Contain("100");
        result.Should().Contain("1h");
        result.Should().Contain("HDR:X-Client-Id");
        result.Should().Contain("WL[client1,client2]");
    }

    [Fact]
    public void ToString_ShouldShowMinusForDisabledHeaders()
    {
        // Arrange
#pragma warning disable CS0618 // DisableRateLimitHeaders is obsolete
        var sut = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            EnableHeaders = true,
            DisableRateLimitHeaders = true,
            Limit = 100,
            Period = "1h"
        };
#pragma warning restore CS0618

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("H-");
    }

    [Fact]
    public void ToString_ShouldShowDash_WhenClientIdHeaderIsNull()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Limit = 100,
            Period = "1h"
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("HDR:-");
    }

    [Fact]
    public void ToString_ShouldShowDash_WhenClientWhitelistIsNull()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Limit = 100,
            Period = "1h",
            ClientWhitelist = null
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("WL-");
    }

    [Fact]
    public void ToString_ShouldShowEmptyBrackets_WhenClientWhitelistIsEmpty()
    {
        // Arrange
        var sut = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Limit = 100,
            Period = "1h",
            ClientWhitelist = new List<string>()
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("WL[]");
    }
}
