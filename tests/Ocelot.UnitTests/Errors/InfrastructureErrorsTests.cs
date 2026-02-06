using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Infrastructure;
using Ocelot.Infrastructure.Claims;
using Ocelot.Infrastructure.RequestData;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for Infrastructure error classes: CannotAddPlaceholderError, CannotRemovePlaceholderError,
/// CouldNotFindPlaceholderError, CannotFindClaimError, CannotAddDataError, and CannotFindDataError.
/// </summary>
public class InfrastructureErrorsTests
{
    #region CannotAddPlaceholderError Tests

    [Fact]
    public void CannotAddPlaceholderError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CannotAddPlaceholderError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CannotAddPlaceholderError);
    }

    [Fact]
    public void CannotAddPlaceholderError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new CannotAddPlaceholderError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void CannotAddPlaceholderError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Cannot add placeholder {userId}";

        // Act
        var error = new CannotAddPlaceholderError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void CannotAddPlaceholderError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CannotAddPlaceholderError("Add failed");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.CannotAddPlaceholderError}: Add failed");
    }

    #endregion

    #region CannotRemovePlaceholderError Tests

    [Fact]
    public void CannotRemovePlaceholderError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CannotRemovePlaceholderError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CannotRemovePlaceholderError);
    }

    [Fact]
    public void CannotRemovePlaceholderError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new CannotRemovePlaceholderError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void CannotRemovePlaceholderError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Cannot remove placeholder {productId}";

        // Act
        var error = new CannotRemovePlaceholderError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void CannotRemovePlaceholderError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CannotRemovePlaceholderError("Remove failed");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.CannotRemovePlaceholderError}: Remove failed");
    }

    #endregion

    #region CouldNotFindPlaceholderError Tests

    [Fact]
    public void CouldNotFindPlaceholderError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CouldNotFindPlaceholderError("{test}");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CouldNotFindPlaceholderError);
    }

    [Fact]
    public void CouldNotFindPlaceholderError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new CouldNotFindPlaceholderError("{test}");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void CouldNotFindPlaceholderError_Constructor_ShouldSetMessageWithPlaceholder()
    {
        // Arrange
        const string placeholder = "{customPlaceholder}";

        // Act
        var error = new CouldNotFindPlaceholderError(placeholder);

        // Assert
        error.Message.Should().Contain(placeholder);
        error.Message.Should().Be($"Unable to find placeholder called {placeholder}");
    }

    [Theory]
    [InlineData("{id}")]
    [InlineData("{userId}")]
    [InlineData("{version}")]
    [InlineData("{everything}")]
    public void CouldNotFindPlaceholderError_WithDifferentPlaceholders_ShouldSetMessageCorrectly(string placeholder)
    {
        // Act
        var error = new CouldNotFindPlaceholderError(placeholder);

        // Assert
        error.Message.Should().Contain(placeholder);
    }

    [Fact]
    public void CouldNotFindPlaceholderError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CouldNotFindPlaceholderError("{orderId}");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.CouldNotFindPlaceholderError.ToString());
        result.Should().Contain("{orderId}");
    }

    #endregion

    #region CannotFindClaimError Tests

    [Fact]
    public void CannotFindClaimError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CannotFindClaimError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CannotFindClaimError);
    }

    [Fact]
    public void CannotFindClaimError_Constructor_ShouldSetHttpStatusCode403()
    {
        // Arrange & Act
        var error = new CannotFindClaimError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void CannotFindClaimError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Cannot find claim 'role' in user claims";

        // Act
        var error = new CannotFindClaimError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void CannotFindClaimError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CannotFindClaimError("Claim not found");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.CannotFindClaimError}: Claim not found");
    }

    #endregion

    #region CannotAddDataError Tests

    [Fact]
    public void CannotAddDataError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CannotAddDataError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CannotAddDataError);
    }

    [Fact]
    public void CannotAddDataError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new CannotAddDataError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void CannotAddDataError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Cannot add data 'requestId' to request context";

        // Act
        var error = new CannotAddDataError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void CannotAddDataError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CannotAddDataError("Add data failed");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.CannotAddDataError}: Add data failed");
    }

    #endregion

    #region CannotFindDataError Tests

    [Fact]
    public void CannotFindDataError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CannotFindDataError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CannotFindDataError);
    }

    [Fact]
    public void CannotFindDataError_Constructor_ShouldSetHttpStatusCode404()
    {
        // Arrange & Act
        var error = new CannotFindDataError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void CannotFindDataError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Cannot find data 'correlationId' in request context";

        // Act
        var error = new CannotFindDataError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void CannotFindDataError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CannotFindDataError("Find data failed");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.CannotFindDataError}: Find data failed");
    }

    #endregion
}
