using FluentAssertions;
using Ocelot.Configuration.File;
using System.Globalization;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileMetadataOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileMetadataOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetCurrentCultureToCurrentCultureName()
    {
        // Act
        var sut = new FileMetadataOptions();

        // Assert
        sut.CurrentCulture.Should().Be(CultureInfo.CurrentCulture.Name);
    }

    [Fact]
    public void DefaultConstructor_ShouldSetNumberStyleToAny()
    {
        // Act
        var sut = new FileMetadataOptions();

        // Assert
        sut.NumberStyle.Should().Be("Any");
    }

    [Fact]
    public void DefaultConstructor_ShouldSetSeparatorsToComma()
    {
        // Act
        var sut = new FileMetadataOptions();

        // Assert
        sut.Separators.Should().NotBeNull();
        sut.Separators.Should().HaveCount(1);
        sut.Separators.Should().Contain(",");
    }

    [Fact]
    public void DefaultConstructor_ShouldSetStringSplitOptionToNone()
    {
        // Act
        var sut = new FileMetadataOptions();

        // Assert
        sut.StringSplitOption.Should().Be("None");
    }

    [Fact]
    public void DefaultConstructor_ShouldSetTrimCharsToSpace()
    {
        // Act
        var sut = new FileMetadataOptions();

        // Assert
        sut.TrimChars.Should().NotBeNull();
        sut.TrimChars.Should().HaveCount(1);
        sut.TrimChars.Should().Contain(' ');
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileMetadataOptions
        {
            CurrentCulture = "en-US",
            NumberStyle = "Integer",
            Separators = new[] { ",", ";", "|" },
            StringSplitOption = "RemoveEmptyEntries",
            TrimChars = new[] { ' ', '\t', '\n' }
        };

        // Act
        var copy = new FileMetadataOptions(original);

        // Assert
        copy.CurrentCulture.Should().Be(original.CurrentCulture);
        copy.NumberStyle.Should().Be(original.NumberStyle);
        copy.Separators.Should().BeEquivalentTo(original.Separators);
        copy.StringSplitOption.Should().Be(original.StringSplitOption);
        copy.TrimChars.Should().BeEquivalentTo(original.TrimChars);
    }

    [Fact]
    public void CopyConstructor_ShouldShareReferences()
    {
        // Arrange - Note: Copy constructor does not deep copy arrays
        var original = new FileMetadataOptions
        {
            Separators = new[] { "," },
            TrimChars = new[] { ' ' }
        };

        // Act
        var copy = new FileMetadataOptions(original);

        // Assert - The arrays are same reference in copy constructor
        copy.Separators.Should().BeSameAs(original.Separators);
        copy.TrimChars.Should().BeSameAs(original.TrimChars);
    }

    [Fact]
    public void CurrentCulture_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.CurrentCulture = "de-DE";

        // Assert
        sut.CurrentCulture.Should().Be("de-DE");
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("en-GB")]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("ja-JP")]
    public void CurrentCulture_ShouldSupportVariousCultures(string culture)
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.CurrentCulture = culture;

        // Assert
        sut.CurrentCulture.Should().Be(culture);
    }

    [Fact]
    public void NumberStyle_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.NumberStyle = "Float";

        // Assert
        sut.NumberStyle.Should().Be("Float");
    }

    [Theory]
    [InlineData("None")]
    [InlineData("AllowLeadingWhite")]
    [InlineData("AllowTrailingWhite")]
    [InlineData("AllowLeadingSign")]
    [InlineData("Integer")]
    [InlineData("Float")]
    [InlineData("Number")]
    [InlineData("Any")]
    public void NumberStyle_ShouldSupportVariousStyles(string style)
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.NumberStyle = style;

        // Assert
        sut.NumberStyle.Should().Be(style);
    }

    [Fact]
    public void Separators_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.Separators = new[] { ",", ";", "|", "\t" };

        // Assert
        sut.Separators.Should().HaveCount(4);
        sut.Separators.Should().Contain(",");
        sut.Separators.Should().Contain(";");
    }

    [Fact]
    public void StringSplitOption_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.StringSplitOption = "RemoveEmptyEntries";

        // Assert
        sut.StringSplitOption.Should().Be("RemoveEmptyEntries");
    }

    [Theory]
    [InlineData("None")]
    [InlineData("RemoveEmptyEntries")]
    [InlineData("TrimEntries")]
    public void StringSplitOption_ShouldSupportVariousOptions(string option)
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.StringSplitOption = option;

        // Assert
        sut.StringSplitOption.Should().Be(option);
    }

    [Fact]
    public void TrimChars_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.TrimChars = new[] { ' ', '\t', '\n', '\r' };

        // Assert
        sut.TrimChars.Should().HaveCount(4);
        sut.TrimChars.Should().Contain(' ');
        sut.TrimChars.Should().Contain('\t');
    }

    [Fact]
    public void AllProperties_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileMetadataOptions();

        // Act
        sut.CurrentCulture = "es-ES";
        sut.NumberStyle = "Currency";
        sut.Separators = new[] { ";" };
        sut.StringSplitOption = "TrimEntries";
        sut.TrimChars = new[] { '*', '#' };

        // Assert
        sut.CurrentCulture.Should().Be("es-ES");
        sut.NumberStyle.Should().Be("Currency");
        sut.Separators.Should().Contain(";");
        sut.StringSplitOption.Should().Be("TrimEntries");
        sut.TrimChars.Should().Contain('*');
    }
}
