using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Authorization;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for Authorization error classes: ClaimValueNotAuthorizedError, ScopeNotAuthorizedError, 
/// UnauthorizedError, and UserDoesNotHaveClaimError.
/// </summary>
public class AuthorizationErrorsTests
{
    #region ClaimValueNotAuthorizedError Tests

    [Fact]
    public void ClaimValueNotAuthorizedError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new ClaimValueNotAuthorizedError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ClaimValueNotAuthorizedError);
    }

    [Fact]
    public void ClaimValueNotAuthorizedError_Constructor_ShouldSetHttpStatusCode403()
    {
        // Arrange & Act
        var error = new ClaimValueNotAuthorizedError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void ClaimValueNotAuthorizedError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Claim value 'admin' not authorized for route";

        // Act
        var error = new ClaimValueNotAuthorizedError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void ClaimValueNotAuthorizedError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new ClaimValueNotAuthorizedError("Test claim error");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.ClaimValueNotAuthorizedError}: Test claim error");
    }

    #endregion

    #region ScopeNotAuthorizedError Tests

    [Fact]
    public void ScopeNotAuthorizedError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new ScopeNotAuthorizedError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ScopeNotAuthorizedError);
    }

    [Fact]
    public void ScopeNotAuthorizedError_Constructor_ShouldSetHttpStatusCode403Forbidden()
    {
        // Arrange & Act
        var error = new ScopeNotAuthorizedError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public void ScopeNotAuthorizedError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Scope 'api.read' not authorized";

        // Act
        var error = new ScopeNotAuthorizedError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void ScopeNotAuthorizedError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new ScopeNotAuthorizedError("Test scope error");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.ScopeNotAuthorizedError}: Test scope error");
    }

    #endregion

    #region UnauthorizedError Tests

    [Fact]
    public void UnauthorizedError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnauthorizedError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnauthorizedError);
    }

    [Fact]
    public void UnauthorizedError_Constructor_ShouldSetHttpStatusCode403()
    {
        // Arrange & Act
        var error = new UnauthorizedError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void UnauthorizedError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "User is not authorized to access this resource";

        // Act
        var error = new UnauthorizedError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void UnauthorizedError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new UnauthorizedError("Access denied");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.UnauthorizedError}: Access denied");
    }

    #endregion

    #region UserDoesNotHaveClaimError Tests

    [Fact]
    public void UserDoesNotHaveClaimError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UserDoesNotHaveClaimError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UserDoesNotHaveClaimError);
    }

    [Fact]
    public void UserDoesNotHaveClaimError_Constructor_ShouldSetHttpStatusCode403()
    {
        // Arrange & Act
        var error = new UserDoesNotHaveClaimError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(403);
    }

    [Fact]
    public void UserDoesNotHaveClaimError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "User does not have claim 'role'";

        // Act
        var error = new UserDoesNotHaveClaimError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void UserDoesNotHaveClaimError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new UserDoesNotHaveClaimError("Missing claim");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.UserDoesNotHaveClaimError}: Missing claim");
    }

    #endregion
}
