using FluentAssertions;
using Ocelot.Configuration.Parser;
using Ocelot.Configuration.Validator;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for Configuration error classes: InstructionNotForClaimsError, NoInstructionsError, 
/// ParsingConfigurationHeaderError, and FileValidationFailedError.
/// </summary>
public class ConfigurationErrorsTests
{
    #region InstructionNotForClaimsError Tests

    [Fact]
    public void InstructionNotForClaimsError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.Code.Should().Be(OcelotErrorCode.InstructionNotForClaimsError);
    }

    [Fact]
    public void InstructionNotForClaimsError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void InstructionNotForClaimsError_Constructor_ShouldSetExpectedMessage()
    {
        // Arrange & Act
        var error = new InstructionNotForClaimsError();

        // Assert
        error.Message.Should().Be("instructions did not contain claims, at the moment we only support claims extraction");
    }

    [Fact]
    public void InstructionNotForClaimsError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new InstructionNotForClaimsError();

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.InstructionNotForClaimsError.ToString());
        result.Should().Contain("instructions did not contain claims");
    }

    #endregion

    #region NoInstructionsError Tests

    [Fact]
    public void NoInstructionsError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new NoInstructionsError(";");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.NoInstructionsError);
    }

    [Fact]
    public void NoInstructionsError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new NoInstructionsError(";");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void NoInstructionsError_Constructor_ShouldSetMessageWithSplitToken()
    {
        // Arrange
        const string splitToken = ";";

        // Act
        var error = new NoInstructionsError(splitToken);

        // Assert
        error.Message.Should().Contain(splitToken);
        error.Message.Should().Be($"There we no instructions splitting on {splitToken}");
    }

    [Theory]
    [InlineData(";")]
    [InlineData(",")]
    [InlineData("|")]
    [InlineData("::")]
    public void NoInstructionsError_Constructor_WithDifferentSplitTokens_ShouldIncludeTokenInMessage(string splitToken)
    {
        // Act
        var error = new NoInstructionsError(splitToken);

        // Assert
        error.Message.Should().Contain(splitToken);
    }

    [Fact]
    public void NoInstructionsError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new NoInstructionsError(">");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.NoInstructionsError.ToString());
        result.Should().Contain(">");
    }

    #endregion

    #region ParsingConfigurationHeaderError Tests

    [Fact]
    public void ParsingConfigurationHeaderError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ParsingConfigurationHeaderError);
    }

    [Fact]
    public void ParsingConfigurationHeaderError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void ParsingConfigurationHeaderError_Constructor_ShouldSetMessageWithExceptionMessage()
    {
        // Arrange
        const string exceptionMessage = "Invalid header format";
        var exception = new InvalidOperationException(exceptionMessage);

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain(exceptionMessage);
        error.Message.Should().StartWith("error parsing configuration eception is");
    }

    [Fact]
    public void ParsingConfigurationHeaderError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var exception = new ArgumentException("Bad argument");
        var error = new ParsingConfigurationHeaderError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.ParsingConfigurationHeaderError.ToString());
        result.Should().Contain("Bad argument");
    }

    [Fact]
    public void ParsingConfigurationHeaderError_WithNestedExceptionMessage_ShouldCaptureMainExceptionMessage()
    {
        // Arrange
        var innerException = new InvalidOperationException("Inner error");
        var exception = new ArgumentException("Outer error", innerException);

        // Act
        var error = new ParsingConfigurationHeaderError(exception);

        // Assert
        error.Message.Should().Contain("Outer error");
    }

    #endregion

    #region FileValidationFailedError Tests

    [Fact]
    public void FileValidationFailedError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new FileValidationFailedError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.FileValidationFailedError);
    }

    [Fact]
    public void FileValidationFailedError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new FileValidationFailedError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void FileValidationFailedError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Route validation failed: DownstreamPathTemplate is required";

        // Act
        var error = new FileValidationFailedError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void FileValidationFailedError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new FileValidationFailedError("Validation error");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.FileValidationFailedError}: Validation error");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Simple error")]
    [InlineData("Complex error with multiple details: field1, field2, field3")]
    public void FileValidationFailedError_WithVariousMessages_ShouldSetMessageCorrectly(string message)
    {
        // Act
        var error = new FileValidationFailedError(message);

        // Assert
        error.Message.Should().Be(message);
    }

    #endregion
}
