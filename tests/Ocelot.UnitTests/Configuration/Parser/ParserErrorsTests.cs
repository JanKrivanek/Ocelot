using FluentAssertions;
using Ocelot.Configuration.Parser;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Parser;

/// <summary>
/// Tests for the <see cref="NoInstructionsError"/> class.
/// </summary>
public class NoInstructionsErrorTests
{
    [Fact]
    public void Constructor_ShouldSetMessageWithSplitToken()
    {
        // Arrange & Act
        var error = new NoInstructionsError(">");

        // Assert
        error.Message.Should().Contain(">");
        error.Message.Should().Contain("no instructions splitting on");
    }

    [Fact]
    public void Constructor_ShouldSetOcelotErrorCode()
    {
        // Arrange & Act
        var error = new NoInstructionsError(">");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.NoInstructionsError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new NoInstructionsError(">");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Theory]
    [InlineData(">")]
    [InlineData(",")]
    [InlineData("|")]
    [InlineData(":")]
    public void Constructor_WithVariousSplitTokens_ShouldIncludeTokenInMessage(string splitToken)
    {
        // Arrange & Act
        var error = new NoInstructionsError(splitToken);

        // Assert
        error.Message.Should().Contain(splitToken);
    }

    [Fact]
    public void Constructor_WithEmptySplitToken_ShouldStillCreateError()
    {
        // Arrange & Act
        var error = new NoInstructionsError(string.Empty);

        // Assert
        error.Should().NotBeNull();
        error.Code.Should().Be(OcelotErrorCode.NoInstructionsError);
    }

    [Fact]
    public void Error_ShouldInheritFromErrorBase()
    {
        // Arrange & Act
        var error = new NoInstructionsError(">");

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var error = new NoInstructionsError(">");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Contain("NoInstructionsError");
    }
}

/// <summary>
/// Tests for the <see cref="InstructionNotForClaimsError"/> class.
/// </summary>
public class InstructionNotForClaimsErrorTests
{
    [Fact]
    public void Constructor_ShouldSetCorrectMessage()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.Message.Should().Contain("claims");
        error.Message.Should().Contain("instructions did not contain claims");
    }

    [Fact]
    public void Constructor_ShouldSetOcelotErrorCode()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.Code.Should().Be(OcelotErrorCode.InstructionNotForClaimsError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void Message_ShouldIndicateClaimsExtractionSupport()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.Message.Should().Contain("only support claims extraction");
    }

    [Fact]
    public void Error_ShouldInheritFromErrorBase()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var error = new InstructionNotForClaimsError();

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Contain("InstructionNotForClaimsError");
    }

    [Fact]
    public void MultipleInstances_ShouldHaveSameMessage()
    {
        // Arrange & Act
        var error1 = new InstructionNotForClaimsError();
        var error2 = new InstructionNotForClaimsError();

        // Assert
        error1.Message.Should().Be(error2.Message);
    }
}

/// <summary>
/// Tests for the <see cref="ParsingConfigurationHeaderError"/> class.
/// </summary>
public class ParsingConfigurationHeaderErrorTests
{
    [Fact]
    public void Constructor_ShouldSetMessageWithExceptionDetails()
    {
        // Arrange
        var exception = new Exception("Test exception message");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain("Test exception message");
        error.Message.Should().Contain("error parsing configuration");
    }

    [Fact]
    public void Constructor_ShouldSetOcelotErrorCode()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ParsingConfigurationHeaderError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void Constructor_WithArgumentException_ShouldIncludeExceptionMessage()
    {
        // Arrange
        var exception = new ArgumentException("Invalid argument provided");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain("Invalid argument provided");
    }

    [Fact]
    public void Constructor_WithFormatException_ShouldIncludeExceptionMessage()
    {
        // Arrange
        var exception = new FormatException("Invalid format");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain("Invalid format");
    }

    [Fact]
    public void Constructor_WithNullReferenceException_ShouldIncludeExceptionMessage()
    {
        // Arrange
        var exception = new NullReferenceException("Object reference not set");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain("Object reference not set");
    }

    [Fact]
    public void Constructor_WithInnerException_ShouldOnlyIncludeOuterMessage()
    {
        // Arrange
        var innerException = new Exception("Inner exception");
        var outerException = new Exception("Outer exception", innerException);

        // Act
        var error = new ParsingConfigurationHeaderError(outerException);

        // Assert
        error.Message.Should().Contain("Outer exception");
        error.Message.Should().NotContain("Inner exception");
    }

    [Fact]
    public void Error_ShouldInheritFromErrorBase()
    {
        // Arrange
        var exception = new Exception("Test");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var exception = new Exception("Test");
        var error = new ParsingConfigurationHeaderError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Contain("ParsingConfigurationHeaderError");
    }

    [Fact]
    public void Constructor_WithEmptyExceptionMessage_ShouldStillCreateError()
    {
        // Arrange
        var exception = new Exception(string.Empty);

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Should().NotBeNull();
        error.Code.Should().Be(OcelotErrorCode.ParsingConfigurationHeaderError);
    }

    [Theory]
    [InlineData("Error 1")]
    [InlineData("Error 2 with special chars: !@#$%")]
    [InlineData("Error with newlines\r\nSecond line")]
    public void Constructor_WithVariousExceptionMessages_ShouldIncludeMessage(string exceptionMessage)
    {
        // Arrange
        var exception = new Exception(exceptionMessage);

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain(exceptionMessage);
    }

    [Fact]
    public void Constructor_WithIndexOutOfRangeException_ShouldIncludeExceptionMessage()
    {
        // Arrange
        var exception = new IndexOutOfRangeException("Index was out of range");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain("Index was out of range");
    }

    [Fact]
    public void Constructor_WithAggregateException_ShouldIncludeExceptionMessage()
    {
        // Arrange
        var exception = new AggregateException("Multiple errors occurred");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain("Multiple errors occurred");
    }
}

/// <summary>
/// Integration tests combining all parser error types.
/// </summary>
public class ParserErrorsIntegrationTests
{
    [Fact]
    public void AllParserErrors_ShouldHaveUniqueErrorCodes()
    {
        // Arrange
        var noInstructionsError = new NoInstructionsError(">");
        var instructionNotForClaimsError = new InstructionNotForClaimsError();
        var parsingConfigurationHeaderError = new ParsingConfigurationHeaderError(new Exception("test"));

        // Act
        var errorCodes = new[]
        {
            noInstructionsError.Code,
            instructionNotForClaimsError.Code,
            parsingConfigurationHeaderError.Code
        };

        // Assert
        errorCodes.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void AllParserErrors_ShouldHave404StatusCode()
    {
        // Arrange
        var noInstructionsError = new NoInstructionsError(">");
        var instructionNotForClaimsError = new InstructionNotForClaimsError();
        var parsingConfigurationHeaderError = new ParsingConfigurationHeaderError(new Exception("test"));

        // Assert
        noInstructionsError.HttpStatusCode.Should().Be(404);
        instructionNotForClaimsError.HttpStatusCode.Should().Be(404);
        parsingConfigurationHeaderError.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void AllParserErrors_ShouldHaveNonEmptyMessages()
    {
        // Arrange
        var noInstructionsError = new NoInstructionsError(">");
        var instructionNotForClaimsError = new InstructionNotForClaimsError();
        var parsingConfigurationHeaderError = new ParsingConfigurationHeaderError(new Exception("test"));

        // Assert
        noInstructionsError.Message.Should().NotBeNullOrEmpty();
        instructionNotForClaimsError.Message.Should().NotBeNullOrEmpty();
        parsingConfigurationHeaderError.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void AllParserErrors_ShouldBeAssignableToError()
    {
        // Arrange & Act
        Error noInstructionsError = new NoInstructionsError(">");
        Error instructionNotForClaimsError = new InstructionNotForClaimsError();
        Error parsingConfigurationHeaderError = new ParsingConfigurationHeaderError(new Exception("test"));

        // Assert
        noInstructionsError.Should().NotBeNull();
        instructionNotForClaimsError.Should().NotBeNull();
        parsingConfigurationHeaderError.Should().NotBeNull();
    }
}
