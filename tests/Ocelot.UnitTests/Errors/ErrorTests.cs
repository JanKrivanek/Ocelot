using FluentAssertions;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for the abstract <see cref="Error"/> base class via concrete implementations.
/// </summary>
public class ErrorTests
{
    /// <summary>
    /// Concrete error class for testing the abstract Error base class.
    /// </summary>
    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode)
            : base(message, code, httpStatusCode)
        {
        }
    }

    [Fact]
    public void Constructor_ShouldSetMessageProperty()
    {
        // Arrange
        const string expectedMessage = "Test error message";

        // Act
        var error = new TestError(expectedMessage, OcelotErrorCode.UnknownError, 500);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void Constructor_ShouldSetCodeProperty()
    {
        // Arrange
        const OcelotErrorCode expectedCode = OcelotErrorCode.UnauthorizedError;

        // Act
        var error = new TestError("Test message", expectedCode, 403);

        // Assert
        error.Code.Should().Be(expectedCode);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCodeProperty()
    {
        // Arrange
        const int expectedStatusCode = 404;

        // Act
        var error = new TestError("Test message", OcelotErrorCode.CannotFindDataError, expectedStatusCode);

        // Assert
        error.HttpStatusCode.Should().Be(expectedStatusCode);
    }

    [Fact]
    public void ToString_ShouldReturnFormattedCodeAndMessage()
    {
        // Arrange
        const string message = "Custom error message";
        const OcelotErrorCode code = OcelotErrorCode.UnknownError;
        var error = new TestError(message, code, 500);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{code}: {message}");
    }

    [Theory]
    [InlineData("", OcelotErrorCode.UnknownError, 500)]
    [InlineData("Test", OcelotErrorCode.UnauthenticatedError, 401)]
    [InlineData("Long error message with details", OcelotErrorCode.RequestTimedOutError, 503)]
    public void Constructor_WithVariousInputs_ShouldSetPropertiesCorrectly(
        string message, OcelotErrorCode code, int httpStatusCode)
    {
        // Act
        var error = new TestError(message, code, httpStatusCode);

        // Assert
        error.Message.Should().Be(message);
        error.Code.Should().Be(code);
        error.HttpStatusCode.Should().Be(httpStatusCode);
    }

    [Fact]
    public void Message_ShouldBeReadOnly()
    {
        // Arrange
        var error = new TestError("Original message", OcelotErrorCode.UnknownError, 500);

        // Assert - verify Message property is get-only
        typeof(Error).GetProperty(nameof(Error.Message)).SetMethod.Should().BeNull();
    }

    [Fact]
    public void Code_ShouldBeReadOnly()
    {
        // Arrange
        var error = new TestError("Test", OcelotErrorCode.UnknownError, 500);

        // Assert - verify Code property is get-only
        typeof(Error).GetProperty(nameof(Error.Code)).SetMethod.Should().BeNull();
    }

    [Fact]
    public void HttpStatusCode_ShouldBeReadOnly()
    {
        // Arrange
        var error = new TestError("Test", OcelotErrorCode.UnknownError, 500);

        // Assert - verify HttpStatusCode property is get-only
        typeof(Error).GetProperty(nameof(Error.HttpStatusCode)).SetMethod.Should().BeNull();
    }

    [Fact]
    public void Error_ShouldBeAbstractClass()
    {
        // Assert
        typeof(Error).IsAbstract.Should().BeTrue();
    }

    [Theory]
    [InlineData(OcelotErrorCode.UnauthenticatedError, "UnauthenticatedError")]
    [InlineData(OcelotErrorCode.UnauthorizedError, "UnauthorizedError")]
    [InlineData(OcelotErrorCode.RequestTimedOutError, "RequestTimedOutError")]
    public void ToString_WithDifferentCodes_ShouldIncludeCodeName(OcelotErrorCode code, string expectedCodeName)
    {
        // Arrange
        var error = new TestError("Test message", code, 500);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(expectedCodeName);
    }
}
