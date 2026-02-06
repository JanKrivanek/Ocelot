using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.QueryStrings;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.QueryStrings;

/// <summary>
/// Tests for <see cref="ClaimsToQueryStringMiddleware"/>.
/// </summary>
public class ClaimsToQueryStringMiddlewareTests
{
    private readonly Mock<IAddQueriesToRequest> _mockAddQueriesToRequest;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public ClaimsToQueryStringMiddlewareTests()
    {
        _mockAddQueriesToRequest = new Mock<IAddQueriesToRequest>();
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

    private void GivenADownstreamRoute(List<ClaimToThing> claimsToQueries)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToQueries(claimsToQueries)
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenADownstreamRequest()
    {
        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);
        _httpContext.Items.UpsertDownstreamRequest(downstreamRequest);
    }

    private void GivenUserClaims(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        _httpContext.User = principal;
    }

    [Fact]
    public async Task Invoke_WhenNoClaimsToQueries_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute(new List<ClaimToThing>());

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToQueriesAndSuccess_ShouldCallAddQueriesAndNext()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToQueriesAndError_ShouldSetErrorsAndNotCallNext()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        var error = new TestError("Query string error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().HaveCount(1);
        errors[0].Message.Should().Be("Query string error");
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsAndError_ShouldLogWarning()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        var error = new TestError("Query string error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.Is<string>(s => s.Contains("error setting queries"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToQueries_ShouldLogInformation()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Arrange & Act
        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("ClaimsToQueryStringMiddleware");
    }

    [Fact]
    public async Task Invoke_ShouldPassUserClaimsToAddQueries()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        var expectedClaims = new[] { new Claim("sub", "123"), new Claim("name", "John") };
        GivenUserClaims(expectedClaims);

        IEnumerable<Claim> capturedClaims = null;

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, dr) => capturedClaims = claims)
            .Returns(new OkResponse());

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedClaims.Should().NotBeNull();
        capturedClaims.Count().Should().Be(2);
    }

    [Fact]
    public async Task Invoke_ShouldPassDownstreamRequestToAddQueries()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        DownstreamRequest capturedRequest = null;

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, dr) => capturedRequest = dr)
            .Returns(new OkResponse());

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedRequest.Should().NotBeNull();
    }

    [Fact]
    public async Task Invoke_WithMultipleClaimsToQueries_ShouldProcessAll()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0),
            new ClaimToThing("userName", "name", "", 0),
            new ClaimToThing("userEmail", "email", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        GivenUserClaims(
            new Claim("sub", "123"),
            new Claim("name", "John"),
            new Claim("email", "john@test.com"));

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithNullClaimsToQueries_ShouldCallNextDelegate()
    {
        // Arrange - DownstreamRouteBuilder creates empty list when null is passed
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToQueries(null)
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldSetAllErrors()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError, 500),
            new TestError("Error 2", OcelotErrorCode.CannotFindDataError, 404)
        };
        var errorResponse = new ErrorResponse(errors);

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var resultErrors = _httpContext.Items.Errors();
        resultErrors.Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_WithNoUserClaims_ShouldStillCallAddQueries()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToQueries);
        GivenADownstreamRequest();
        // No user claims set

        _mockAddQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToQueryStringMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddQueriesToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Once);
    }

    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode)
            : base(message, code, httpStatusCode)
        {
        }
    }
}
