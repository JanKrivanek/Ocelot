using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Errors;
using Ocelot.LoadBalancer.Errors;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for LoadBalancer error classes: CouldNotFindLoadBalancerCreatorError, InvokingLoadBalancerCreatorError,
/// ServicesAreEmptyError, ServicesAreNullError, and UnableToFindLoadBalancerError.
/// </summary>
public class LoadBalancerErrorsTests
{
    #region CouldNotFindLoadBalancerCreatorError Tests

    [Fact]
    public void CouldNotFindLoadBalancerCreatorError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new CouldNotFindLoadBalancerCreatorError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.CouldNotFindLoadBalancerCreator);
    }

    [Fact]
    public void CouldNotFindLoadBalancerCreatorError_Constructor_ShouldSetHttpStatusCode404NotFound()
    {
        // Arrange & Act
        var error = new CouldNotFindLoadBalancerCreatorError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void CouldNotFindLoadBalancerCreatorError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Could not find load balancer creator for 'CustomBalancer'";

        // Act
        var error = new CouldNotFindLoadBalancerCreatorError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void CouldNotFindLoadBalancerCreatorError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new CouldNotFindLoadBalancerCreatorError("Creator not found");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.CouldNotFindLoadBalancerCreator}: Creator not found");
    }

    #endregion

    #region InvokingLoadBalancerCreatorError Tests

    [Fact]
    public void InvokingLoadBalancerCreatorError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var error = new InvokingLoadBalancerCreatorError(exception);

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ErrorInvokingLoadBalancerCreator);
    }

    [Fact]
    public void InvokingLoadBalancerCreatorError_Constructor_ShouldSetHttpStatusCode500InternalServerError()
    {
        // Arrange
        var exception = new InvalidOperationException("Test exception");

        // Act
        var error = new InvokingLoadBalancerCreatorError(exception);

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status500InternalServerError);
    }

    [Fact]
    public void InvokingLoadBalancerCreatorError_Constructor_ShouldSetMessageWithExceptionDetails()
    {
        // Arrange
        var exception = new InvalidOperationException("Creator function failed");

        // Act
        var error = new InvokingLoadBalancerCreatorError(exception);

        // Assert
        error.Message.Should().Contain("Creator function failed");
        error.Message.Should().Contain("Error when invoking user provided load balancer creator function");
    }

    [Fact]
    public void InvokingLoadBalancerCreatorError_Constructor_ShouldIncludeStackTraceInMessage()
    {
        // Arrange
        Exception exception;
        try
        {
            throw new InvalidOperationException("Test with stack trace");
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        // Act
        var error = new InvokingLoadBalancerCreatorError(exception);

        // Assert
        error.Message.Should().Contain("StackTrace:");
    }

    [Fact]
    public void InvokingLoadBalancerCreatorError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var exception = new ArgumentException("Bad argument");
        var error = new InvokingLoadBalancerCreatorError(exception);

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.ErrorInvokingLoadBalancerCreator.ToString());
    }

    #endregion

    #region ServicesAreEmptyError Tests

    [Fact]
    public void ServicesAreEmptyError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new ServicesAreEmptyError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ServicesAreEmptyError);
    }

    [Fact]
    public void ServicesAreEmptyError_Constructor_ShouldSetHttpStatusCode404NotFound()
    {
        // Arrange & Act
        var error = new ServicesAreEmptyError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void ServicesAreEmptyError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "No services available for load balancing";

        // Act
        var error = new ServicesAreEmptyError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void ServicesAreEmptyError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new ServicesAreEmptyError("Empty services");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.ServicesAreEmptyError}: Empty services");
    }

    #endregion

    #region ServicesAreNullError Tests

    [Fact]
    public void ServicesAreNullError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new ServicesAreNullError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.ServicesAreNullError);
    }

    [Fact]
    public void ServicesAreNullError_Constructor_ShouldSetHttpStatusCode404NotFound()
    {
        // Arrange & Act
        var error = new ServicesAreNullError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void ServicesAreNullError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Services collection is null";

        // Act
        var error = new ServicesAreNullError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void ServicesAreNullError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new ServicesAreNullError("Null services");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.ServicesAreNullError}: Null services");
    }

    #endregion

    #region UnableToFindLoadBalancerError Tests

    [Fact]
    public void UnableToFindLoadBalancerError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnableToFindLoadBalancerError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnableToFindLoadBalancerError);
    }

    [Fact]
    public void UnableToFindLoadBalancerError_Constructor_ShouldSetHttpStatusCode404NotFound()
    {
        // Arrange & Act
        var error = new UnableToFindLoadBalancerError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public void UnableToFindLoadBalancerError_Constructor_ShouldSetMessage()
    {
        // Arrange
        const string expectedMessage = "Unable to find load balancer for route '/api/users'";

        // Act
        var error = new UnableToFindLoadBalancerError(expectedMessage);

        // Assert
        error.Message.Should().Be(expectedMessage);
    }

    [Fact]
    public void UnableToFindLoadBalancerError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new UnableToFindLoadBalancerError("Load balancer not found");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().Be($"{OcelotErrorCode.UnableToFindLoadBalancerError}: Load balancer not found");
    }

    #endregion
}
