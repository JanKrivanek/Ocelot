using FluentAssertions;
using Ocelot.Infrastructure.Claims;
using Ocelot.Responses;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.Claims;

/// <summary>
/// Tests for the ClaimsParser class.
/// </summary>
public class ClaimsParserTests
{
    private readonly ClaimsParser _claimsParser;

    public ClaimsParserTests()
    {
        _claimsParser = new ClaimsParser();
    }

    #region GetValue(IEnumerable<Claim>, string, string, int) Tests

    [Fact]
    public void GetValue_WithExistingClaim_ShouldReturnClaimValue()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("role", "admin"),
            new Claim("sub", "user123")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "role", null, 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("admin");
    }

    [Fact]
    public void GetValue_WithNonExistingClaim_ShouldReturnError()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("role", "admin")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "missing-claim", null, 0);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotFindClaimError>();
    }

    [Fact]
    public void GetValue_WithEmptyDelimiter_ShouldReturnFullClaimValue()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("permission", "read|write|delete")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "permission", "", 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("read|write|delete");
    }

    [Fact]
    public void GetValue_WithDelimiterAndValidIndex_ShouldReturnSplitValue()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("permission", "read|write|delete")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "permission", "|", 1);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("write");
    }

    [Fact]
    public void GetValue_WithDelimiterAndIndexZero_ShouldReturnFirstSplitValue()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("permission", "read|write|delete")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "permission", "|", 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("read");
    }

    [Fact]
    public void GetValue_WithDelimiterAndLastIndex_ShouldReturnLastSplitValue()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("permission", "read|write|delete")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "permission", "|", 2);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("delete");
    }

    [Fact]
    public void GetValue_WithDelimiterAndIndexOutOfRange_ShouldReturnError()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("permission", "read|write|delete")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "permission", "|", 10);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotFindClaimError>();
    }

    [Fact]
    public void GetValue_WithDelimiterAndNegativeIndex_ShouldReturnError()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("permission", "read|write|delete")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "permission", "|", -1);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotFindClaimError>();
    }

    [Fact]
    public void GetValue_WithMultiCharacterDelimiter_ShouldSplitCorrectly()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("data", "item1::item2::item3")
        };

        // Act - Note: The ToCharArray() on "::" creates [':',':'] which splits on each ':'
        var result = _claimsParser.GetValue(claims, "data", ":", 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("item1");
    }

    [Fact]
    public void GetValue_WithCommaSeparatedValues_ShouldSplitCorrectly()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("regions", "US,EU,APAC")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "regions", ",", 1);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("EU");
    }

    [Fact]
    public void GetValue_WithMultipleClaimsOfSameType_ShouldConcatenateValues()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("role", "admin"),
            new Claim("role", "user"),
            new Claim("role", "manager")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "role", null, 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Contain("admin");
        result.Data.Should().Contain("user");
        result.Data.Should().Contain("manager");
    }

    [Fact]
    public void GetValue_WithEmptyClaims_ShouldReturnError()
    {
        // Arrange
        var claims = new List<Claim>();

        // Act
        var result = _claimsParser.GetValue(claims, "role", null, 0);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotFindClaimError>();
    }

    [Fact]
    public void GetValue_WithNullDelimiter_ShouldReturnFullClaimValue()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("data", "value1|value2")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "data", null, 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("value1|value2");
    }

    [Fact]
    public void GetValue_WithWhitespaceDelimiter_ShouldSplitOnWhitespace()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("name", "John Smith")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "name", " ", 1);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("Smith");
    }

    [Fact]
    public void GetValue_CaseSensitiveLookup_ShouldFindExactMatch()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("Role", "admin"),
            new Claim("role", "user")
        };

        // Act
        var resultUpperCase = _claimsParser.GetValue(claims, "Role", null, 0);
        var resultLowerCase = _claimsParser.GetValue(claims, "role", null, 0);

        // Assert
        resultUpperCase.Data.Should().Be("admin");
        resultLowerCase.Data.Should().Be("user");
    }

    #endregion

    #region GetValuesByClaimType Tests

    [Fact]
    public void GetValuesByClaimType_WithMatchingClaims_ShouldReturnAllValues()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("role", "admin"),
            new Claim("role", "user"),
            new Claim("role", "manager"),
            new Claim("sub", "user123")
        };

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "role");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(3);
        result.Data.Should().Contain("admin");
        result.Data.Should().Contain("user");
        result.Data.Should().Contain("manager");
    }

    [Fact]
    public void GetValuesByClaimType_WithNoMatchingClaims_ShouldReturnEmptyList()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("sub", "user123")
        };

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "role");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeEmpty();
    }

    [Fact]
    public void GetValuesByClaimType_WithEmptyClaims_ShouldReturnEmptyList()
    {
        // Arrange
        var claims = new List<Claim>();

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "role");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeEmpty();
    }

    [Fact]
    public void GetValuesByClaimType_WithSingleMatchingClaim_ShouldReturnSingleValue()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("sub", "user123"),
            new Claim("name", "John Doe")
        };

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "name");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(1);
        result.Data.Should().Contain("John Doe");
    }

    [Fact]
    public void GetValuesByClaimType_CaseSensitive_ShouldOnlyMatchExact()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("Role", "admin"),
            new Claim("role", "user"),
            new Claim("ROLE", "manager")
        };

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "role");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(1);
        result.Data.Should().Contain("user");
    }

    [Fact]
    public void GetValuesByClaimType_WithDuplicateValues_ShouldReturnAllIncludingDuplicates()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("role", "admin"),
            new Claim("role", "admin"),
            new Claim("role", "user")
        };

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "role");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().HaveCount(3);
        result.Data.Where(v => v == "admin").Should().HaveCount(2);
    }

    [Fact]
    public void GetValuesByClaimType_PreservesOrder()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("level", "1"),
            new Claim("level", "2"),
            new Claim("level", "3")
        };

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "level");

        // Assert
        result.Data.Should().ContainInOrder("1", "2", "3");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void GetValue_WithEmptyClaimValue_ShouldReturnEmptyString()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("empty-claim", "")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "empty-claim", null, 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeEmpty();
    }

    [Fact]
    public void GetValue_WithWhitespaceClaimValue_ShouldReturnWhitespace()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("whitespace-claim", "   ")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "whitespace-claim", null, 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("   ");
    }

    [Fact]
    public void GetValue_WithSpecialCharactersInValue_ShouldReturnCorrectly()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("url", "https://example.com?id=123&name=test")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "url", null, 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("https://example.com?id=123&name=test");
    }

    [Fact]
    public void GetValue_WithUnicodeCharacters_ShouldReturnCorrectly()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("greeting", "こんにちは世界")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "greeting", null, 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("こんにちは世界");
    }

    [Fact]
    public void GetValuesByClaimType_WithEmptyValues_ShouldIncludeEmptyStrings()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("tag", ""),
            new Claim("tag", "value"),
            new Claim("tag", "")
        };

        // Act
        var result = _claimsParser.GetValuesByClaimType(claims, "tag");

        // Assert
        result.Data.Should().HaveCount(3);
        result.Data.Where(v => v == "").Should().HaveCount(2);
    }

    [Fact]
    public void GetValue_WithDelimiterNotInValue_ShouldReturnFullValueAtIndexZero()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("data", "noddelimiterhere")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "data", "|", 0);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("noddelimiterhere");
    }

    [Fact]
    public void GetValue_WithDelimiterNotInValue_ShouldErrorForNonZeroIndex()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim("data", "noddelimiterhere")
        };

        // Act
        var result = _claimsParser.GetValue(claims, "data", "|", 1);

        // Assert
        result.IsError.Should().BeTrue();
    }

    #endregion
}
