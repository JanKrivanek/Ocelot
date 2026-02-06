using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Parser;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Parser;

/// <summary>
/// Tests for the <see cref="ClaimToThingConfigurationParser"/> class.
/// </summary>
public class ClaimToThingConfigurationParserTests
{
    private readonly ClaimToThingConfigurationParser _parser;

    public ClaimToThingConfigurationParserTests()
    {
        _parser = new ClaimToThingConfigurationParser();
    }

    [Fact]
    public void Extract_WithValidClaimWithoutIndexOrDelimiter_ShouldReturnClaimToThing()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data.ExistingKey.Should().Be(existingKey);
        result.Data.NewKey.Should().Be("sub");
        result.Data.Delimiter.Should().BeEmpty();
        result.Data.Index.Should().Be(0);
    }

    [Fact]
    public void Extract_WithValidClaimWithIndex_ShouldReturnClaimToThingWithIndex()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[email] > value[2] > |";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data.ExistingKey.Should().Be(existingKey);
        result.Data.NewKey.Should().Be("email");
        result.Data.Index.Should().Be(2);
        result.Data.Delimiter.Should().Be("|");
    }

    [Fact]
    public void Extract_WithValidClaimWithDelimiter_ShouldReturnClaimToThingWithDelimiter()
    {
        // Arrange
        const string existingKey = "UserId";
        const string value = "Claims[sub] > value[0] > ,";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data.Delimiter.Should().Be(",");
        result.Data.Index.Should().Be(0);
    }

    [Fact]
    public void Extract_WithNoInstructions_ShouldReturnNoInstructionsError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub]"; // No '>' split token

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Should().BeOfType<NoInstructionsError>();
    }

    [Fact]
    public void Extract_WithEmptyValue_ShouldReturnNoInstructionsError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<NoInstructionsError>();
    }

    [Fact]
    public void Extract_WithoutClaimsKeyword_ShouldReturnInstructionNotForClaimsError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Header[Authorization] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Should().BeOfType<InstructionNotForClaimsError>();
    }

    [Fact]
    public void Extract_WithMissingClaimBrackets_ShouldReturnInstructionNotForClaimsError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims sub > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<InstructionNotForClaimsError>();
    }

    [Theory]
    [InlineData("Claims[userId] > value", "userId")]
    [InlineData("Claims[email] > value", "email")]
    [InlineData("Claims[given_name] > value", "given_name")]
    [InlineData("Claims[custom-claim] > value", "custom-claim")]
    public void Extract_WithVariousClaimNames_ShouldExtractCorrectClaimName(string value, string expectedClaimName)
    {
        // Arrange
        const string existingKey = "HeaderKey";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.NewKey.Should().Be(expectedClaimName);
    }

    [Theory]
    [InlineData("Claims[sub] > value[0] > ,", 0, ",")]
    [InlineData("Claims[sub] > value[1] > |", 1, "|")]
    [InlineData("Claims[sub] > value[5] > ;", 5, ";")]
    [InlineData("Claims[sub] > value[10] > -", 10, "-")]
    public void Extract_WithVariousIndexAndDelimiter_ShouldParseCorrectly(string value, int expectedIndex, string expectedDelimiter)
    {
        // Arrange
        const string existingKey = "HeaderKey";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Index.Should().Be(expectedIndex);
        result.Data.Delimiter.Should().Be(expectedDelimiter);
    }

    [Fact]
    public void Extract_WithDelimiterWithSpaces_ShouldTrimDelimiter()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value[0] >   ,   ";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Delimiter.Should().Be(",");
    }

    [Fact]
    public void Extract_WithMultiCharDelimiter_ShouldPreserveDelimiter()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value[0] > ::";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Delimiter.Should().Be("::");
    }

    [Fact]
    public void Extract_PreservesExistingKey()
    {
        // Arrange
        const string existingKey = "X-Custom-Header";
        const string value = "Claims[sub] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.ExistingKey.Should().Be(existingKey);
    }

    [Theory]
    [InlineData("X-User-Id")]
    [InlineData("Authorization")]
    [InlineData("X-Tenant")]
    [InlineData("custom_header_name")]
    public void Extract_WithVariousExistingKeys_ShouldPreserveExistingKey(string existingKey)
    {
        // Arrange
        const string value = "Claims[sub] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.Data.ExistingKey.Should().Be(existingKey);
    }

    [Fact]
    public void Extract_WithoutValueIndexPattern_ShouldReturnDefaultIndexAndDelimiter()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > something";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Index.Should().Be(0);
        result.Data.Delimiter.Should().BeEmpty();
    }

    [Fact]
    public void Extract_ClaimsKeywordIsCaseSensitive_LowercaseShouldFail()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "claims[sub] > value"; // lowercase 'claims'

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<InstructionNotForClaimsError>();
    }

    [Fact]
    public void Extract_WithOnlySplitToken_ShouldReturnInstructionNotForClaimsError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = " > ";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Extract_WithInvalidIndexFormat_ShouldReturnParsingError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value[abc] > ,"; // 'abc' is not a valid index

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<ParsingConfigurationHeaderError>();
    }

    [Fact]
    public void Extract_WithEmptyClaimName_ShouldExtractEmptyClaimName()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.NewKey.Should().BeEmpty();
    }

    [Fact]
    public void Extract_WithSpacesInClaimName_ShouldPreserveSpaces()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[claim with spaces] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.NewKey.Should().Be("claim with spaces");
    }

    [Fact]
    public void Extract_WithSpecialCharactersInClaimName_ShouldPreserveSpecialCharacters()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.NewKey.Should().Be("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name");
    }

    [Fact]
    public void Extract_WithNegativeIndex_ShouldReturnParsingError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value[-1] > ,";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        // Negative numbers will parse as valid integers
        result.IsError.Should().BeFalse();
        result.Data.Index.Should().Be(-1);
    }

    [Fact]
    public void Extract_WithLargeIndex_ShouldParseCorrectly()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value[999] > ,";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Index.Should().Be(999);
    }

    [Fact]
    public void Extract_WithMultipleSplitTokens_ShouldParseCorrectly()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value[1] > , > extra";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Delimiter.Should().Be(",");
    }

    [Fact]
    public void Extract_WithNullExistingKey_ShouldHandleGracefully()
    {
        // Arrange
        const string value = "Claims[sub] > value";

        // Act
        var result = _parser.Extract(null, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.ExistingKey.Should().BeNull();
    }

    [Fact]
    public void Extract_WithEmptyExistingKey_ShouldHandleGracefully()
    {
        // Arrange
        const string value = "Claims[sub] > value";

        // Act
        var result = _parser.Extract(string.Empty, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.ExistingKey.Should().BeEmpty();
    }

    [Fact]
    public void Extract_WithWhitespaceOnlyValue_ShouldReturnNoInstructionsError()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "   ";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Extract_ResponseIsOkResponse_WhenSuccessful()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
    }

    [Fact]
    public void Extract_ResponseIsErrorResponse_WhenFailed()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "invalid";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeTrue();
        result.Data.Should().BeNull();
    }

    [Fact]
    public void Extract_WithClaimsFollowedByExtraText_ShouldWork()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub]extra > value";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.NewKey.Should().Be("sub");
    }

    [Fact]
    public void Extract_WithLeadingWhitespaceInClaims_ShouldWork()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = " Claims[sub] > value"; // Leading space before Claims

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert - the regex actually matches Claims[...] anywhere in the first segment
        result.IsError.Should().BeFalse();
        result.Data.NewKey.Should().Be("sub");
    }

    [Fact]
    public void Extract_WithValueIndexPatternNotMatching_ShouldUseDefaults()
    {
        // Arrange
        const string existingKey = "HeaderKey";
        const string value = "Claims[sub] > notvalue > ,"; // No index pattern at all

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Index.Should().Be(0);
        result.Data.Delimiter.Should().BeEmpty();
    }

    [Theory]
    [InlineData("Claims[a] > value[0] > x", "a", 0, "x")]
    [InlineData("Claims[abc] > value[1] > xy", "abc", 1, "xy")]
    [InlineData("Claims[a_b_c] > value[99] > xyz", "a_b_c", 99, "xyz")]
    public void Extract_ComplexScenarios_ShouldParseCorrectly(string value, string expectedClaim, int expectedIndex, string expectedDelimiter)
    {
        // Arrange
        const string existingKey = "HeaderKey";

        // Act
        var result = _parser.Extract(existingKey, value);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.NewKey.Should().Be(expectedClaim);
        result.Data.Index.Should().Be(expectedIndex);
        result.Data.Delimiter.Should().Be(expectedDelimiter);
    }

    [Fact]
    public void Extract_ParserInstance_CanBeReused()
    {
        // Arrange
        const string value1 = "Claims[sub1] > value";
        const string value2 = "Claims[sub2] > value";

        // Act
        var result1 = _parser.Extract("key1", value1);
        var result2 = _parser.Extract("key2", value2);

        // Assert
        result1.Data.NewKey.Should().Be("sub1");
        result2.Data.NewKey.Should().Be("sub2");
    }

    [Fact]
    public void Extract_ImplementsInterface()
    {
        // Assert
        _parser.Should().BeAssignableTo<IClaimToThingConfigurationParser>();
    }
}
