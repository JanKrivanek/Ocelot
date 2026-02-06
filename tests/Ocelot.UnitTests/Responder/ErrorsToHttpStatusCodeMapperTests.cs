using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Responder;
using Xunit;

namespace Ocelot.UnitTests.Responder;

/// <summary>
/// Tests for <see cref="ErrorsToHttpStatusCodeMapper"/>.
/// </summary>
public class ErrorsToHttpStatusCodeMapperTests
{
    private readonly ErrorsToHttpStatusCodeMapper _mapper;

    public ErrorsToHttpStatusCodeMapperTests()
    {
        _mapper = new ErrorsToHttpStatusCodeMapper();
    }

    [Fact]
    public void Map_WithUnauthenticatedError_Returns401()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Unauthenticated", OcelotErrorCode.UnauthenticatedError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(401);
    }

    [Fact]
    public void Map_WithUnauthorizedError_Returns403()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Unauthorized", OcelotErrorCode.UnauthorizedError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(403);
    }

    [Fact]
    public void Map_WithClaimValueNotAuthorizedError_Returns403()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Claim value not authorized", OcelotErrorCode.ClaimValueNotAuthorizedError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(403);
    }

    [Fact]
    public void Map_WithScopeNotAuthorizedError_Returns403()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Scope not authorized", OcelotErrorCode.ScopeNotAuthorizedError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(403);
    }

    [Fact]
    public void Map_WithUserDoesNotHaveClaimError_Returns403()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("User does not have claim", OcelotErrorCode.UserDoesNotHaveClaimError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(403);
    }

    [Fact]
    public void Map_WithCannotFindClaimError_Returns403()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Cannot find claim", OcelotErrorCode.CannotFindClaimError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(403);
    }

    [Fact]
    public void Map_WithQuotaExceededError_ReturnsErrorHttpStatusCode()
    {
        // Arrange
        var expectedStatusCode = 429; // Too Many Requests
        var errors = new List<Error>
        {
            new TestError("Quota exceeded", OcelotErrorCode.QuotaExceededError, expectedStatusCode)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(expectedStatusCode);
    }

    [Fact]
    public void Map_WithRequestTimedOutError_Returns503()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Request timed out", OcelotErrorCode.RequestTimedOutError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(503);
    }

    [Fact]
    public void Map_WithRequestCanceledError_Returns499()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Request canceled", OcelotErrorCode.RequestCanceled)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(499); // 499 Client Closed Request
    }

    [Fact]
    public void Map_WithUnableToFindDownstreamRouteError_Returns404()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Unable to find downstream route", OcelotErrorCode.UnableToFindDownstreamRouteError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(404);
    }

    [Fact]
    public void Map_WithConnectionToDownstreamServiceError_Returns502()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Connection to downstream service error", OcelotErrorCode.ConnectionToDownstreamServiceError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(502);
    }

    [Fact]
    public void Map_WithUnableToCompleteRequestError_Returns500()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Unable to complete request", OcelotErrorCode.UnableToCompleteRequestError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(500);
    }

    [Fact]
    public void Map_WithCouldNotFindLoadBalancerCreator_Returns500()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Could not find load balancer creator", OcelotErrorCode.CouldNotFindLoadBalancerCreator)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(500);
    }

    [Fact]
    public void Map_WithErrorInvokingLoadBalancerCreator_Returns500()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error invoking load balancer creator", OcelotErrorCode.ErrorInvokingLoadBalancerCreator)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(500);
    }

    [Fact]
    public void Map_WithPayloadTooLargeError_Returns413()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Payload too large", OcelotErrorCode.PayloadTooLargeError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(413);
    }

    [Fact]
    public void Map_WithUnknownError_Returns404()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Unknown error", OcelotErrorCode.UnknownError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(404);
    }

    [Fact]
    public void Map_WithMultipleErrors_UnauthenticatedTakesPrecedence()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Unauthorized", OcelotErrorCode.UnauthorizedError),
            new TestError("Unauthenticated", OcelotErrorCode.UnauthenticatedError),
            new TestError("Unable to find route", OcelotErrorCode.UnableToFindDownstreamRouteError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(401);
    }

    [Fact]
    public void Map_WithMultipleErrors_AuthorizationErrorsTakePrecedence()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Unable to find route", OcelotErrorCode.UnableToFindDownstreamRouteError),
            new TestError("Unauthorized", OcelotErrorCode.UnauthorizedError),
            new TestError("Connection error", OcelotErrorCode.ConnectionToDownstreamServiceError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(403);
    }

    [Fact]
    public void Map_WithEmptyErrors_Returns404()
    {
        // Arrange
        var errors = new List<Error>();

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(404);
    }

    [Fact]
    public void Map_PriorityOrder_UnauthenticatedBeforeUnauthorized()
    {
        // Arrange
        var errors1 = new List<Error>
        {
            new TestError("Unauthorized", OcelotErrorCode.UnauthorizedError),
            new TestError("Unauthenticated", OcelotErrorCode.UnauthenticatedError)
        };
        var errors2 = new List<Error>
        {
            new TestError("Unauthenticated", OcelotErrorCode.UnauthenticatedError),
            new TestError("Unauthorized", OcelotErrorCode.UnauthorizedError)
        };

        // Act
        var result1 = _mapper.Map(errors1);
        var result2 = _mapper.Map(errors2);

        // Assert
        // Regardless of order, Unauthenticated (401) should take precedence
        result1.Should().Be(401);
        result2.Should().Be(401);
    }

    [Fact]
    public void Map_WithMultiple500Errors_Returns500()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Could not find load balancer creator", OcelotErrorCode.CouldNotFindLoadBalancerCreator),
            new TestError("Unable to complete request", OcelotErrorCode.UnableToCompleteRequestError)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        result.Should().Be(500);
    }

    [Fact]
    public void Map_PriorityOrder_QuotaExceededBeforeTimeout()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Request timed out", OcelotErrorCode.RequestTimedOutError),
            new TestError("Quota exceeded", OcelotErrorCode.QuotaExceededError, 429)
        };

        // Act
        var result = _mapper.Map(errors);

        // Assert
        // Based on the implementation order, QuotaExceeded is checked before RequestTimedOut
        result.Should().Be(429);
    }

    /// <summary>
    /// Test error implementation for testing purposes.
    /// </summary>
    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode = 0)
            : base(message, code, httpStatusCode)
        {
        }
    }
}
