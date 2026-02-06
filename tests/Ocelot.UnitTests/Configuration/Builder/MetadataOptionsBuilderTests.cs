using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using System.Globalization;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Builder;

/// <summary>
/// Tests for the <see cref="MetadataOptionsBuilder"/> class.
/// </summary>
public class MetadataOptionsBuilderTests
{
    [Fact]
    public void Build_WithNoConfiguration_ShouldReturnMetadataOptionsWithNullValues()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.Build();

        // Assert
        result.Should().NotBeNull();
        result.Separators.Should().BeNull();
        result.TrimChars.Should().BeNull();
        result.CurrentCulture.Should().BeNull();
        result.Metadata.Should().BeNull();
    }

    [Fact]
    public void WithSeparators_ShouldSetSeparators()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var separators = new[] { ",", ";", "|" };

        // Act
        var result = builder.WithSeparators(separators).Build();

        // Assert
        result.Separators.Should().BeEquivalentTo(separators);
        result.Separators.Should().HaveCount(3);
    }

    [Fact]
    public void WithSeparators_WithSingleSeparator_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var separators = new[] { "," };

        // Act
        var result = builder.WithSeparators(separators).Build();

        // Assert
        result.Separators.Should().HaveCount(1);
        result.Separators[0].Should().Be(",");
    }

    [Fact]
    public void WithSeparators_WithEmptyArray_ShouldSetEmptyArray()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithSeparators(Array.Empty<string>()).Build();

        // Assert
        result.Separators.Should().BeEmpty();
    }

    [Fact]
    public void WithTrimChars_ShouldSetTrimChars()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var trimChars = new[] { ' ', '\t', '\n' };

        // Act
        var result = builder.WithTrimChars(trimChars).Build();

        // Assert
        result.TrimChars.Should().BeEquivalentTo(trimChars);
        result.TrimChars.Should().HaveCount(3);
    }

    [Fact]
    public void WithTrimChars_WithSingleChar_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var trimChars = new[] { ' ' };

        // Act
        var result = builder.WithTrimChars(trimChars).Build();

        // Assert
        result.TrimChars.Should().HaveCount(1);
        result.TrimChars[0].Should().Be(' ');
    }

    [Fact]
    public void WithTrimChars_WithEmptyArray_ShouldSetEmptyArray()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithTrimChars(Array.Empty<char>()).Build();

        // Assert
        result.TrimChars.Should().BeEmpty();
    }

    [Theory]
    [InlineData("None")]
    [InlineData("RemoveEmptyEntries")]
    [InlineData("TrimEntries")]
    public void WithStringSplitOption_WithValidOptions_ShouldParse(string optionString)
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithStringSplitOption(optionString).Build();

        // Assert
        result.StringSplitOption.Should().Be(Enum.Parse<StringSplitOptions>(optionString));
    }

    [Fact]
    public void WithStringSplitOption_None_ShouldSetNone()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithStringSplitOption("None").Build();

        // Assert
        result.StringSplitOption.Should().Be(StringSplitOptions.None);
    }

    [Fact]
    public void WithStringSplitOption_RemoveEmptyEntries_ShouldSetRemoveEmptyEntries()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithStringSplitOption("RemoveEmptyEntries").Build();

        // Assert
        result.StringSplitOption.Should().Be(StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public void WithStringSplitOption_TrimEntries_ShouldSetTrimEntries()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithStringSplitOption("TrimEntries").Build();

        // Assert
        result.StringSplitOption.Should().Be(StringSplitOptions.TrimEntries);
    }

    [Fact]
    public void WithStringSplitOption_WithInvalidOption_ShouldThrowArgumentException()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        Action act = () => builder.WithStringSplitOption("InvalidOption").Build();

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("Any")]
    [InlineData("Integer")]
    [InlineData("Float")]
    [InlineData("HexNumber")]
    [InlineData("Currency")]
    public void WithNumberStyle_WithValidStyles_ShouldParse(string styleString)
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithNumberStyle(styleString).Build();

        // Assert
        result.NumberStyle.Should().Be(Enum.Parse<NumberStyles>(styleString));
    }

    [Fact]
    public void WithNumberStyle_Any_ShouldSetAny()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithNumberStyle("Any").Build();

        // Assert
        result.NumberStyle.Should().Be(NumberStyles.Any);
    }

    [Fact]
    public void WithNumberStyle_Integer_ShouldSetInteger()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithNumberStyle("Integer").Build();

        // Assert
        result.NumberStyle.Should().Be(NumberStyles.Integer);
    }

    [Fact]
    public void WithNumberStyle_Float_ShouldSetFloat()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithNumberStyle("Float").Build();

        // Assert
        result.NumberStyle.Should().Be(NumberStyles.Float);
    }

    [Fact]
    public void WithNumberStyle_HexNumber_ShouldSetHexNumber()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithNumberStyle("HexNumber").Build();

        // Assert
        result.NumberStyle.Should().Be(NumberStyles.HexNumber);
    }

    [Fact]
    public void WithNumberStyle_AllowLeadingWhite_ShouldSetAllowLeadingWhite()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithNumberStyle("AllowLeadingWhite").Build();

        // Assert
        result.NumberStyle.Should().Be(NumberStyles.AllowLeadingWhite);
    }

    [Fact]
    public void WithNumberStyle_WithInvalidStyle_ShouldThrowArgumentException()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        Action act = () => builder.WithNumberStyle("InvalidStyle").Build();

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("en-GB")]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("ja-JP")]
    public void WithCurrentCulture_WithValidCultures_ShouldSetCulture(string cultureName)
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithCurrentCulture(cultureName).Build();

        // Assert
        result.CurrentCulture.Should().NotBeNull();
        result.CurrentCulture.Name.Should().Be(cultureName);
    }

    [Fact]
    public void WithCurrentCulture_EnUS_ShouldSetEnUsCulture()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithCurrentCulture("en-US").Build();

        // Assert
        result.CurrentCulture.Should().NotBeNull();
        result.CurrentCulture.Name.Should().Be("en-US");
        result.CurrentCulture.TwoLetterISOLanguageName.Should().Be("en");
    }

    [Fact]
    public void WithCurrentCulture_DeDE_ShouldSetDeDeCulture()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithCurrentCulture("de-DE").Build();

        // Assert
        result.CurrentCulture.Should().NotBeNull();
        result.CurrentCulture.Name.Should().Be("de-DE");
    }

    [Fact]
    public void WithCurrentCulture_WithInvalidCulture_ShouldThrowCultureNotFoundException()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        Action act = () => builder.WithCurrentCulture("invalid-culture-name").Build();

        // Assert
        act.Should().Throw<CultureNotFoundException>();
    }

    [Fact]
    public void WithMetadata_ShouldSetMetadata()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var metadata = new Dictionary<string, string>
        {
            { "key1", "value1" },
            { "key2", "value2" }
        };

        // Act
        var result = builder.WithMetadata(metadata).Build();

        // Assert
        result.Metadata.Should().HaveCount(2);
        result.Metadata["key1"].Should().Be("value1");
        result.Metadata["key2"].Should().Be("value2");
    }

    [Fact]
    public void WithMetadata_WithEmptyDictionary_ShouldSetEmptyMetadata()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var metadata = new Dictionary<string, string>();

        // Act
        var result = builder.WithMetadata(metadata).Build();

        // Assert
        result.Metadata.Should().BeEmpty();
    }

    [Fact]
    public void WithMetadata_WithSingleEntry_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var metadata = new Dictionary<string, string> { { "singleKey", "singleValue" } };

        // Act
        var result = builder.WithMetadata(metadata).Build();

        // Assert
        result.Metadata.Should().HaveCount(1);
        result.Metadata.Should().ContainKey("singleKey");
    }

    [Fact]
    public void FluentChaining_ShouldWorkCorrectly()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var separators = new[] { ",", ";" };
        var trimChars = new[] { ' ', '\t' };
        var metadata = new Dictionary<string, string> { { "key", "value" } };

        // Act
        var result = builder
            .WithSeparators(separators)
            .WithTrimChars(trimChars)
            .WithStringSplitOption("RemoveEmptyEntries")
            .WithNumberStyle("Any")
            .WithCurrentCulture("en-US")
            .WithMetadata(metadata)
            .Build();

        // Assert
        result.Separators.Should().BeEquivalentTo(separators);
        result.TrimChars.Should().BeEquivalentTo(trimChars);
        result.StringSplitOption.Should().Be(StringSplitOptions.RemoveEmptyEntries);
        result.NumberStyle.Should().Be(NumberStyles.Any);
        result.CurrentCulture.Name.Should().Be("en-US");
        result.Metadata.Should().ContainKey("key");
    }

    [Fact]
    public void FluentChaining_AllOptions_ShouldProduceCompleteMetadataOptions()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder
            .WithSeparators(new[] { "|" })
            .WithTrimChars(new[] { ' ' })
            .WithStringSplitOption("TrimEntries")
            .WithNumberStyle("Float")
            .WithCurrentCulture("fr-FR")
            .WithMetadata(new Dictionary<string, string> { { "env", "prod" } })
            .Build();

        // Assert
        result.Should().NotBeNull();
        result.Separators.Should().Contain("|");
        result.TrimChars.Should().Contain(' ');
        result.StringSplitOption.Should().Be(StringSplitOptions.TrimEntries);
        result.NumberStyle.Should().Be(NumberStyles.Float);
        result.CurrentCulture.Name.Should().Be("fr-FR");
        result.Metadata["env"].Should().Be("prod");
    }

    [Fact]
    public void Build_CalledMultipleTimes_ShouldReturnSeparateInstances()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder()
            .WithSeparators(new[] { "," });

        // Act
        var result1 = builder.Build();
        var result2 = builder.Build();

        // Assert
        result1.Should().NotBeSameAs(result2);
        result1.Separators.Should().BeEquivalentTo(result2.Separators);
    }

    [Fact]
    public void BuilderMethods_ShouldReturnSameBuilderInstance()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var returnedBuilder = builder.WithSeparators(new[] { "," });

        // Assert
        returnedBuilder.Should().BeSameAs(builder);
    }

    [Fact]
    public void WithMetadata_ShouldReferenceSameDictionary()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var metadata = new Dictionary<string, string> { { "key", "value" } };

        // Act
        var result = builder.WithMetadata(metadata).Build();

        // Assert - should reference same dictionary (not copied)
        result.Metadata.Should().BeSameAs(metadata);
    }

    [Fact]
    public void WithSeparators_WithSpecialCharacters_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var separators = new[] { "\n", "\r\n", "\t", "  " };

        // Act
        var result = builder.WithSeparators(separators).Build();

        // Assert
        result.Separators.Should().HaveCount(4);
        result.Separators.Should().Contain("\n");
        result.Separators.Should().Contain("\t");
    }

    [Fact]
    public void WithTrimChars_WithSpecialCharacters_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();
        var trimChars = new[] { '\r', '\n', '\0' };

        // Act
        var result = builder.WithTrimChars(trimChars).Build();

        // Assert
        result.TrimChars.Should().HaveCount(3);
        result.TrimChars.Should().Contain('\r');
        result.TrimChars.Should().Contain('\n');
    }

    [Fact]
    public void WithNumberStyle_CombinedStyles_ShouldSetCorrectly()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act - Number style can be combined, test with a combined style string
        var result = builder.WithNumberStyle("Number").Build();

        // Assert
        result.NumberStyle.Should().Be(NumberStyles.Number);
    }

    [Fact]
    public void PartialConfiguration_ShouldLeaveOtherPropertiesNull()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder
            .WithSeparators(new[] { "," })
            .Build();

        // Assert
        result.Separators.Should().NotBeNull();
        result.TrimChars.Should().BeNull();
        result.CurrentCulture.Should().BeNull();
        result.Metadata.Should().BeNull();
        result.StringSplitOption.Should().Be(StringSplitOptions.None); // default enum value
        result.NumberStyle.Should().Be(NumberStyles.None); // default enum value
    }

    [Fact]
    public void WithCurrentCulture_InvariantCulture_ShouldSetInvariantCulture()
    {
        // Arrange
        var builder = new MetadataOptionsBuilder();

        // Act
        var result = builder.WithCurrentCulture("").Build();

        // Assert
        result.CurrentCulture.Should().NotBeNull();
        result.CurrentCulture.Should().Be(CultureInfo.InvariantCulture);
    }
}
