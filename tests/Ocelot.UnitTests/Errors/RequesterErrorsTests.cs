using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Requester;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for Requester error classes: ConnectionToDownstreamServiceError, RequestCanceledError,
/// and UnableToCompleteRequestError.
/// </summary>
public class RequesterErrorsTests
{
    #region ConnectionToDownstreamServiceError Tests

    [Fact]
    public void ConnectionToDownstreamServiceError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new InvalidOperationException("Connection failed");

        // Act
        var error = new ConnectionToDownstreamServiceError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ConnectionToDownstreamServiceError);
    }

    [Fact]
    public void ConnectionToDownstreamServiceError_Constructor_ShouldSetHttpStatusCode502()
    {
        // Arrange
        var exception = new InvalidOperationException("Connection failed");

        // Act
        var error = new ConnectionToDownstreamServiceError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(502); // Bad Gateway
    }

    [Fact]
    public void ConnectionToDownstreamServiceError_Constructor_ShouldSetMessageContainingExceptionDetails()
    {
        // Arrange
        var exception = new InvalidOperationException("Cannot connect to server at localhost:5000");

        // Act
        var error = new ConnectionToDownstreamServiceError(exception);

        // Assert
        error.Message.Should().StartWith("Error connecting to downstream service, exception:");
        error.Message.Should().Contain("Cannot connect to server at localhost:5000");
    }

    [Fact]
    public void ConnectionToDownstreamServiceError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var exception = new InvalidOperationException("Connection refused");
        var error = new ConnectionToDownstreamServiceError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.ConnectionToDownstreamServiceError.ToString());
    }

    [Fact]
    public void ConnectionToDownstreamServiceError_WithExceptionWithStackTrace_ShouldIncludeExceptionInMessage()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new InvalidOperationException("Connection timeout");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var error = new ConnectionToDownstreamServiceError(exception);

        // Assert
        error.Message.Should().Contain("Connection timeout");
    }

    #endregion

    #region RequestCanceledError Tests

    [Fact]
    public void RequestCanceledError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new RequestCanceledError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.RequestCanceled);
    }

    [Fact]
    public void RequestCanceledError_Constructor_ShouldSetHttpStatusCode499()
    {
        // Arrange & Act
        var error = new RequestCanceledError("test message");

        // Assert
        // 499 is the non-standard "Client Closed Request" status used by nginx
        error.HttpStatusCode.Should().Be(499);
    }

    [Fact]
    public void RequestCanceledError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Request was canceled by the client";

        // Act
        var error = new RequestCanceledError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void RequestCanceledError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new RequestCanceledError("Client disconnected");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.RequestCanceled}: Client disconnected");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Request canceled")]
    [InlineData("Operation was canceled")]
    [InlineData("The task was canceled")]
    public void RequestCanceledError_WithVariousMessages_ShouldSetMessageCorrectly(string message)
    {
        // Act
        var error = new RequestCanceledError(message);

        // Assert
        error.Message.Should().Be(message);
        error.HttpStatusCode.Should().Be(499);
    }

    #endregion

    #region UnableToCompleteRequestError Tests

    [Fact]
    public void UnableToCompleteRequestError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new InvalidOperationException("Request failed");

        // Act
        var error = new UnableToCompleteRequestError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnableToCompleteRequestError);
    }

    [Fact]
    public void UnableToCompleteRequestError_Constructor_ShouldSetHttpStatusCode500()
    {
        // Arrange
        var exception = new InvalidOperationException("Request failed");

        // Act
        var error = new UnableToCompleteRequestError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(500); // Internal Server Error
    }

    [Fact]
    public void UnableToCompleteRequestError_Constructor_ShouldSetMessageContainingExceptionDetails()
    {
        // Arrange
        var exception = new InvalidOperationException("Unexpected error during HTTP request");

        // Act
        var error = new UnableToCompleteRequestError(exception);

        // Assert
        error.Message.Should().StartWith("Error making http request, exception:");
        error.Message.Should().Contain("Unexpected error during HTTP request");
    }

    [Fact]
    public void UnableToCompleteRequestError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var exception = new InvalidOperationException("HTTP error");
        var error = new UnableToCompleteRequestError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.UnableToCompleteRequestError.ToString());
    }

    [Fact]
    public void UnableToCompleteRequestError_WithExceptionWithStackTrace_ShouldIncludeExceptionInMessage()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new InvalidOperationException("Failed to complete request");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var error = new UnableToCompleteRequestError(exception);

        // Assert
        error.Message.Should().Contain("Failed to complete request");
    }

    #endregion
}
