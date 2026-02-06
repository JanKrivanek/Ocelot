using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Infrastructure.Extensions;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.Extensions;

/// <summary>
/// Tests for the ErrorListExtensions class.
/// </summary>
public class ErrorListExtensionsTests
{
    // Test helper: concrete implementation of abstract Error class
    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code)
            : base(message, code, 400)
        {
        }
    }

    #region ToErrorString Tests

    [Fact]
    public void ToErrorString_WithSingleError_ShouldFormatCorrectly()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Test error message", OcelotErrorCode.UnknownError)
        };

        // Act
        var result = errors.ToErrorString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.UnknownError}: Test error message");
    }

    [Fact]
    public void ToErrorString_WithMultipleErrors_ShouldJoinWithNewLine()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("First error", OcelotErrorCode.UnknownError),
            new TestError("Second error", OcelotErrorCode.UnauthenticatedError)
        };

        // Act
        var result = errors.ToErrorString();

        // Assert
        result.Should().Contain(Environment.NewLine);
        result.Should().Contain("First error");
        result.Should().Contain("Second error");
    }

    [Fact]
    public void ToErrorString_WithEmptyList_ShouldReturnEmptyString()
    {
        // Arrange
        var errors = new List<Error>();

        // Act
        var result = errors.ToErrorString();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToErrorString_WithBeforeTrue_ShouldPrependNewLine()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error", OcelotErrorCode.UnknownError)
        };

        // Act
        var result = errors.ToErrorString(before: true);

        // Assert
        result.Should().StartWith(Environment.NewLine);
    }

    [Fact]
    public void ToErrorString_WithAfterTrue_ShouldAppendNewLine()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error", OcelotErrorCode.UnknownError)
        };

        // Act
        var result = errors.ToErrorString(after: true);

        // Assert
        result.Should().EndWith(Environment.NewLine);
    }

    [Fact]
    public void ToErrorString_WithBeforeAndAfterTrue_ShouldWrapWithNewLines()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error", OcelotErrorCode.UnknownError)
        };

        // Act
        var result = errors.ToErrorString(before: true, after: true);

        // Assert
        result.Should().StartWith(Environment.NewLine);
        result.Should().EndWith(Environment.NewLine);
    }

    [Fact]
    public void ToErrorString_WithBeforeAndAfterFalse_ShouldNotAddExtraNewLines()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error", OcelotErrorCode.UnknownError)
        };

        // Act
        var result = errors.ToErrorString(before: false, after: false);

        // Assert
        result.Should().NotStartWith(Environment.NewLine);
        result.Should().NotEndWith(Environment.NewLine);
    }

    [Fact]
    public void ToErrorString_WithEmptyListAndBeforeTrue_ShouldOnlyReturnNewLine()
    {
        // Arrange
        var errors = new List<Error>();

        // Act
        var result = errors.ToErrorString(before: true);

        // Assert
        result.Should().Be(Environment.NewLine);
    }

    [Fact]
    public void ToErrorString_WithEmptyListAndAfterTrue_ShouldOnlyReturnNewLine()
    {
        // Arrange
        var errors = new List<Error>();

        // Act
        var result = errors.ToErrorString(after: true);

        // Assert
        result.Should().Be(Environment.NewLine);
    }

    [Fact]
    public void ToErrorString_PreservesErrorOrder()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("First", OcelotErrorCode.UnknownError),
            new TestError("Second", OcelotErrorCode.UnauthenticatedError),
            new TestError("Third", OcelotErrorCode.UnauthorizedError)
        };

        // Act
        var result = errors.ToErrorString();
        var lines = result.Split(Environment.NewLine);

        // Assert
        lines[0].Should().Contain("First");
        lines[1].Should().Contain("Second");
        lines[2].Should().Contain("Third");
    }

    [Fact]
    public void ToErrorString_WithThreeErrors_ShouldHaveTwoNewLines()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("First", OcelotErrorCode.UnknownError),
            new TestError("Second", OcelotErrorCode.UnauthenticatedError),
            new TestError("Third", OcelotErrorCode.UnauthorizedError)
        };

        // Act
        var result = errors.ToErrorString();
        var newLineCount = result.Split(new[] { Environment.NewLine }, StringSplitOptions.None).Length - 1;

        // Assert
        newLineCount.Should().Be(2); // N errors have N-1 separators
    }

    #endregion
}
