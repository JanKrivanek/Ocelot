using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Headers;
using Ocelot.Headers.Middleware;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.Headers.Middleware;

/// <summary>
/// Tests for <see cref="ClaimsToHeadersMiddleware"/>.
/// </summary>
public class ClaimsToHeadersMiddlewareTests
{
    private readonly Mock<IAddHeadersToRequest> _mockAddHeadersToRequest;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public ClaimsToHeadersMiddlewareTests()
    {
        _mockAddHeadersToRequest = new Mock<IAddHeadersToRequest>();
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

    private void GivenADownstreamRoute(List<ClaimToThing> claimsToHeaders)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToHeaders(claimsToHeaders)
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
    public async Task Invoke_WhenNoClaimsToHeaders_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute(new List<ClaimToThing>());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddHeadersToRequest.Verify(
            x => x.SetHeadersOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToHeadersAndSuccess_ShouldCallAddHeadersAndNext()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddHeadersToRequest.Verify(
            x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToHeadersAndError_ShouldSetErrorsAndNotCallNext()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        var error = new TestError("Header error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().HaveCount(1);
        errors[0].Message.Should().Be("Header error");
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsAndError_ShouldLogWarning()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        var error = new TestError("Header error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.Is<string>(s => s.Contains("Error setting headers"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToHeaders_ShouldLogInformation()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        // Once for "has instructions to convert claims to headers" and once for "headers have been set on context"
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
        _mockLogger.Verify(x => x.LogInformation(It.Is<string>(s => s.Contains("headers have been set"))), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Arrange & Act
        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("ClaimsToHeadersMiddleware");
    }

    [Fact]
    public async Task Invoke_ShouldPassUserClaimsToAddHeaders()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        var expectedClaims = new[] { new Claim("sub", "123"), new Claim("name", "John") };
        GivenUserClaims(expectedClaims);

        IEnumerable<Claim> capturedClaims = null;

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, dr) => capturedClaims = claims)
            .Returns(new OkResponse());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedClaims.Should().NotBeNull();
        capturedClaims.Count().Should().Be(2);
    }

    [Fact]
    public async Task Invoke_ShouldPassDownstreamRequestToAddHeaders()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        DownstreamRequest capturedRequest = null;

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, dr) => capturedRequest = dr)
            .Returns(new OkResponse());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedRequest.Should().NotBeNull();
    }

    [Fact]
    public async Task Invoke_WithMultipleClaimsToHeaders_ShouldProcessAll()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0),
            new ClaimToThing("X-User-Name", "name", "", 0),
            new ClaimToThing("X-User-Email", "email", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(
            new Claim("sub", "123"),
            new Claim("name", "John"),
            new Claim("email", "john@test.com"));

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddHeadersToRequest.Verify(
            x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithNullClaimsToHeaders_ShouldCallNextDelegate()
    {
        // Arrange - DownstreamRouteBuilder creates empty list when null is passed
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToHeaders(null)
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddHeadersToRequest.Verify(
            x => x.SetHeadersOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldSetAllErrors()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError, 500),
            new TestError("Error 2", OcelotErrorCode.CannotFindDataError, 404)
        };
        var errorResponse = new ErrorResponse(errors);

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var resultErrors = _httpContext.Items.Errors();
        resultErrors.Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_WhenSuccessful_ShouldLogHeadersSetMessage()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        GivenUserClaims(new Claim("sub", "123"));

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogInformation(It.Is<string>(s => s.Contains("headers have been set"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithNoUserClaims_ShouldStillCallAddHeaders()
    {
        // Arrange
        var claimsToHeaders = new List<ClaimToThing>
        {
            new ClaimToThing("X-User-Id", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToHeaders);
        GivenADownstreamRequest();
        // No user claims set

        _mockAddHeadersToRequest
            .Setup(x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToHeadersMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockAddHeadersToRequest.Verify(
            x => x.SetHeadersOnDownstreamRequest(
                claimsToHeaders,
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
