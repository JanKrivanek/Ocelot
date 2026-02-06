using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Claims;
using Ocelot.Claims.Middleware;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Claims.Middleware;

/// <summary>
/// Tests for <see cref="ClaimsToClaimsMiddleware"/>.
/// </summary>
public class ClaimsToClaimsMiddlewareTests
{
    private readonly Mock<IAddClaimsToRequest> _mockAddClaimsToRequest;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public ClaimsToClaimsMiddlewareTests()
    {
        _mockAddClaimsToRequest = new Mock<IAddClaimsToRequest>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _nextCalled = false;
        _httpContext = new DefaultHttpContext();
    }

    private RequestDelegate CreateNextDelegate()
    {
        return context =>
        {
            _nextCalled = true;
            return Task.CompletedTask;
        };
    }

    private void GivenADownstreamRoute(List<ClaimToThing> claimsToClaims)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToClaims(claimsToClaims)
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    [Fact]
    public async Task Invoke_WhenNoClaimsToClaims_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute(new List<ClaimToThing>());

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddClaimsToRequest.Verify(
            x => x.SetClaimsOnContext(It.IsAny<List<ClaimToThing>>(), It.IsAny<HttpContext>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToClaimsAndSuccess_ShouldCallAddClaimsAndNext()
    {
        // Arrange
        var claimsToClaims = new List<ClaimToThing>
        {
            new ClaimToThing("sub", "ClaimType", "", 0)
        };
        GivenADownstreamRoute(claimsToClaims);

        _mockAddClaimsToRequest
            .Setup(x => x.SetClaimsOnContext(claimsToClaims, _httpContext))
            .Returns(new OkResponse());

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddClaimsToRequest.Verify(
            x => x.SetClaimsOnContext(claimsToClaims, _httpContext),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToClaimsAndError_ShouldSetErrorsAndNotCallNext()
    {
        // Arrange
        var claimsToClaims = new List<ClaimToThing>
        {
            new ClaimToThing("sub", "ClaimType", "", 0)
        };
        GivenADownstreamRoute(claimsToClaims);

        var error = new TestError("Claims conversion error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockAddClaimsToRequest
            .Setup(x => x.SetClaimsOnContext(claimsToClaims, _httpContext))
            .Returns(errorResponse);

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().HaveCount(1);
        errors[0].Message.Should().Be("Claims conversion error");
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsAndError_ShouldLogDebugMessage()
    {
        // Arrange
        var claimsToClaims = new List<ClaimToThing>
        {
            new ClaimToThing("sub", "ClaimType", "", 0)
        };
        GivenADownstreamRoute(claimsToClaims);

        var error = new TestError("Claims conversion error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockAddClaimsToRequest
            .Setup(x => x.SetClaimsOnContext(claimsToClaims, _httpContext))
            .Returns(errorResponse);

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.Is<string>(s => s.Contains("error converting claims"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToClaims_ShouldLogDebugMessageAboutInstructions()
    {
        // Arrange
        var claimsToClaims = new List<ClaimToThing>
        {
            new ClaimToThing("sub", "ClaimType", "", 0)
        };
        GivenADownstreamRoute(claimsToClaims);

        _mockAddClaimsToRequest
            .Setup(x => x.SetClaimsOnContext(claimsToClaims, _httpContext))
            .Returns(new OkResponse());

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.Is<string>(s => s.Contains("instructions to convert claims"))), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Arrange & Act
        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("ClaimsToClaimsMiddleware");
    }

    [Fact]
    public async Task Invoke_WithMultipleClaimsToClaims_ShouldProcessAll()
    {
        // Arrange
        var claimsToClaims = new List<ClaimToThing>
        {
            new ClaimToThing("sub", "ClaimType1", "", 0),
            new ClaimToThing("name", "ClaimType2", "", 0),
            new ClaimToThing("email", "ClaimType3", "", 0)
        };
        GivenADownstreamRoute(claimsToClaims);

        _mockAddClaimsToRequest
            .Setup(x => x.SetClaimsOnContext(claimsToClaims, _httpContext))
            .Returns(new OkResponse());

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddClaimsToRequest.Verify(
            x => x.SetClaimsOnContext(claimsToClaims, _httpContext),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithNullClaimsToClaims_ShouldCallNextDelegate()
    {
        // Arrange - DownstreamRouteBuilder creates empty list when null is passed
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToClaims(null)
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddClaimsToRequest.Verify(
            x => x.SetClaimsOnContext(It.IsAny<List<ClaimToThing>>(), It.IsAny<HttpContext>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldSetAllErrors()
    {
        // Arrange
        var claimsToClaims = new List<ClaimToThing>
        {
            new ClaimToThing("sub", "ClaimType", "", 0)
        };
        GivenADownstreamRoute(claimsToClaims);

        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError, 500),
            new TestError("Error 2", OcelotErrorCode.CannotFindDataError, 404)
        };
        var errorResponse = new ErrorResponse(errors);

        _mockAddClaimsToRequest
            .Setup(x => x.SetClaimsOnContext(claimsToClaims, _httpContext))
            .Returns(errorResponse);

        var middleware = new ClaimsToClaimsMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddClaimsToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var resultErrors = _httpContext.Items.Errors();
        resultErrors.Should().HaveCount(2);
    }

    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode)
            : base(message, code, httpStatusCode)
        {
        }
    }
}
