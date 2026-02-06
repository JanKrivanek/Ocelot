using FluentAssertions;
using Ocelot.DownstreamRouteFinder.HeaderMatcher;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Values;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.DownstreamRouteFinder.HeaderMatcher;

/// <summary>
/// Tests for <see cref="HeaderPlaceholderNameAndValueFinder"/>.
/// </summary>
public class HeaderPlaceholderNameAndValueFinderTests
{
    private readonly HeaderPlaceholderNameAndValueFinder _finder;

    public HeaderPlaceholderNameAndValueFinderTests()
    {
        _finder = new HeaderPlaceholderNameAndValueFinder();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Arrange & Act
        var finder = new HeaderPlaceholderNameAndValueFinder();

        // Assert
        finder.Should().NotBeNull();
    }

    #endregion

    #region Find - No Placeholders Tests

    [Fact]
    public void Find_WithNoTemplateHeaders_ShouldReturnEmptyList()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "Content-Type", "application/json" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>();

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void Find_WithTemplateWithoutPlaceholders_ShouldReturnEmptyList()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Custom-Header", "static-value" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Custom-Header", CreateTemplateWithoutCapture("static-value") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region Find - Single Placeholder Tests

    [Fact]
    public void Find_WithSinglePlaceholder_ShouldExtractValue()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Tenant-Id", "acme" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Tenant-Id", CreateTemplateWithCapture("(?<tenant>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().HaveCount(1);
        result.Should().ContainSingle(p => p.Name == "{tenant}" && p.Value == "acme");
    }

    [Fact]
    public void Find_WithPlaceholderInMiddle_ShouldExtractValue()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "Authorization", "Bearer abc123" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "Authorization", CreateTemplateWithCapture("Bearer (?<token>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{token}" && p.Value == "abc123");
    }

    #endregion

    #region Find - Multiple Placeholders Tests

    [Fact]
    public void Find_WithMultiplePlaceholdersInSameHeader_ShouldExtractAllValues()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Routing", "tenant=acme;region=us-west" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Routing", CreateTemplateWithCapture(@"tenant=(?<tenant>[^;]+);region=(?<region>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Name == "{tenant}" && p.Value == "acme");
        result.Should().Contain(p => p.Name == "{region}" && p.Value == "us-west");
    }

    [Fact]
    public void Find_WithMultipleHeaders_ShouldExtractFromAll()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Tenant-Id", "acme" },
            { "X-Region", "eu-central" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Tenant-Id", CreateTemplateWithCapture("(?<tenant>.+)") },
            { "X-Region", CreateTemplateWithCapture("(?<region>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Name == "{tenant}" && p.Value == "acme");
        result.Should().Contain(p => p.Name == "{region}" && p.Value == "eu-central");
    }

    [Fact]
    public void Find_WithThreeHeaders_ShouldExtractFromAll()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Tenant", "acme" },
            { "X-Version", "v2" },
            { "X-Environment", "production" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Tenant", CreateTemplateWithCapture("(?<tenant>.+)") },
            { "X-Version", CreateTemplateWithCapture("(?<version>.+)") },
            { "X-Environment", CreateTemplateWithCapture("(?<env>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(p => p.Name == "{tenant}" && p.Value == "acme");
        result.Should().Contain(p => p.Name == "{version}" && p.Value == "v2");
        result.Should().Contain(p => p.Name == "{env}" && p.Value == "production");
    }

    #endregion

    #region Find - Complex Pattern Tests

    [Fact]
    public void Find_WithComplexPattern_ShouldExtractCorrectly()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "Accept", "application/vnd.api+json; version=2" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "Accept", CreateTemplateWithCapture(@"application/vnd\.api\+json; version=(?<apiVersion>\d+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{apiVersion}" && p.Value == "2");
    }

    [Fact]
    public void Find_WithOptionalParts_ShouldExtractWhatMatches()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Custom", "prefix-value-suffix" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Custom", CreateTemplateWithCapture(@"prefix-(?<middle>.+)-suffix") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{middle}" && p.Value == "value");
    }

    #endregion

    #region Find - Special Characters Tests

    [Fact]
    public void Find_WithSpecialCharactersInValue_ShouldExtractCorrectly()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Special", "value-with_special.chars@domain.com" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Special", CreateTemplateWithCapture("(?<value>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{value}" && p.Value == "value-with_special.chars@domain.com");
    }

    [Fact]
    public void Find_WithNumericValue_ShouldExtractCorrectly()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Version", "123" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Version", CreateTemplateWithCapture(@"(?<version>\d+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{version}" && p.Value == "123");
    }

    [Fact]
    public void Find_WithGuidValue_ShouldExtractCorrectly()
    {
        // Arrange
        var guid = "a1b2c3d4-e5f6-7890-abcd-ef1234567890";
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Request-Id", guid }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Request-Id", CreateTemplateWithCapture(@"(?<requestId>[a-f0-9\-]+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{requestId}" && p.Value == guid);
    }

    #endregion

    #region Find - Partial Match Tests

    [Fact]
    public void Find_WithPartialPatternMatch_ShouldExtractMatchedPortion()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "Authorization", "Basic dXNlcjpwYXNz" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "Authorization", CreateTemplateWithCapture(@"Basic (?<credentials>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{credentials}" && p.Value == "dXNlcjpwYXNz");
    }

    #endregion

    #region Find - Mixed Headers Tests

    [Fact]
    public void Find_WithMixOfPlaceholderAndStaticHeaders_ShouldExtractOnlyPlaceholders()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Tenant", "acme" },
            { "Content-Type", "application/json" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Tenant", CreateTemplateWithCapture("(?<tenant>.+)") },
            { "Content-Type", CreateTemplateWithoutCapture("application/json") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().HaveCount(1);
        result.Should().ContainSingle(p => p.Name == "{tenant}" && p.Value == "acme");
    }

    #endregion

    #region Find - Return Type Tests

    [Fact]
    public void Find_ShouldReturnIList()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Test", "value" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Test", CreateTemplateWithCapture("(?<test>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().BeAssignableTo<IList<PlaceholderNameAndValue>>();
    }

    [Fact]
    public void Find_PlaceholderName_ShouldBeWrappedInBraces()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Test", "value" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Test", CreateTemplateWithCapture("(?<myPlaceholder>.+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{myPlaceholder}");
    }

    #endregion

    #region Find - Edge Cases Tests

    [Fact]
    public void Find_WithEmptyHeaderValue_ShouldNotMatch()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Empty", "" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Empty", CreateTemplateWithCapture("(?<value>.+)") } // .+ requires at least one char
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Find_WithEmptyPatternCapture_ShouldAllowEmptyMatch()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Empty", "" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Empty", CreateTemplateWithCapture("(?<value>.*)") } // .* allows empty
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().ContainSingle(p => p.Name == "{value}" && p.Value == string.Empty);
    }

    [Fact]
    public void Find_WithMultipleMatchesFromSameHeader_ShouldReturnAllMatches()
    {
        // Arrange
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Values", "item1,item2,item3" }
        };
        var templateHeaders = new Dictionary<string, UpstreamHeaderTemplate>
        {
            // This pattern will match multiple times
            { "X-Values", CreateTemplateWithCapture("(?<item>[^,]+),(?<item2>[^,]+),(?<item3>[^,]+)") }
        };

        // Act
        var result = _finder.Find(upstreamHeaders, templateHeaders);

        // Assert
        result.Should().HaveCount(3);
    }

    #endregion

    #region Helper Methods

    private static UpstreamHeaderTemplate CreateTemplateWithCapture(string pattern)
    {
        return new UpstreamHeaderTemplate(pattern, pattern);
    }

    private static UpstreamHeaderTemplate CreateTemplateWithoutCapture(string pattern)
    {
        // Create a pattern without named capture groups
        return new UpstreamHeaderTemplate($"^{Regex.Escape(pattern)}$", pattern);
    }

    #endregion
}
