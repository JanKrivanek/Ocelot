using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamPathManipulation.Middleware;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.PathManipulation;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Ocelot.Values;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.DownstreamPathManipulation.Middleware;

/// <summary>
/// Tests for <see cref="ClaimsToDownstreamPathMiddleware"/>.
/// </summary>
public class ClaimsToDownstreamPathMiddlewareTests
{
    private readonly Mock<IChangeDownstreamPathTemplate> _mockChangeDownstreamPathTemplate;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public ClaimsToDownstreamPathMiddlewareTests()
    {
        _mockChangeDownstreamPathTemplate = new Mock<IChangeDownstreamPathTemplate>();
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

    private void GivenADownstreamRoute(List<ClaimToThing> claimsToPath, string pathTemplate = "/test")
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToDownstreamPath(claimsToPath)
            .WithDownstreamPathTemplate(pathTemplate)
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenTemplatePlaceholders(List<PlaceholderNameAndValue> placeholders)
    {
        _httpContext.Items.UpsertTemplatePlaceholderNameAndValues(placeholders);
    }

    private void GivenUserClaims(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        _httpContext.User = principal;
    }

    [Fact]
    public async Task Invoke_WhenNoClaimsToPath_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute(new List<ClaimToThing>());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockChangeDownstreamPathTemplate.Verify(
            x => x.ChangeDownstreamPath(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToPathAndSuccess_ShouldCallChangePathAndNext()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(new Claim("sub", "123"));

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockChangeDownstreamPathTemplate.Verify(
            x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToPathAndError_ShouldSetErrorsAndNotCallNext()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(new Claim("sub", "123"));

        var error = new TestError("Path error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().HaveCount(1);
        errors[0].Message.Should().Be("Path error");
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsAndError_ShouldLogWarning()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(new Claim("sub", "123"));

        var error = new TestError("Path error", OcelotErrorCode.UnknownError, 500);
        var errorResponse = new ErrorResponse(error);

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.Is<string>(s => s.Contains("error setting queries"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenHasClaimsToPath_ShouldLogInformation()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(new Claim("sub", "123"));

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Arrange & Act
        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("ClaimsToDownstreamPathMiddleware");
    }

    [Fact]
    public async Task Invoke_ShouldPassUserClaimsToChangeDownstreamPath()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        var expectedClaims = new[] { new Claim("sub", "123"), new Claim("name", "John") };
        GivenUserClaims(expectedClaims);

        IEnumerable<Claim> capturedClaims = null;

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamPathTemplate, List<PlaceholderNameAndValue>>(
                (c, claims, dp, p) => capturedClaims = claims)
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedClaims.Should().NotBeNull();
        capturedClaims.Count().Should().Be(2);
    }

    [Fact]
    public async Task Invoke_ShouldPassDownstreamPathTemplateToChange()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(new Claim("sub", "123"));

        DownstreamPathTemplate capturedTemplate = null;

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamPathTemplate, List<PlaceholderNameAndValue>>(
                (c, claims, dp, p) => capturedTemplate = dp)
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedTemplate.Should().NotBeNull();
        capturedTemplate.Value.Should().Be("/users/{userId}");
    }

    [Fact]
    public async Task Invoke_ShouldPassPlaceholdersToChange()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{version}", "v1"),
            new PlaceholderNameAndValue("{region}", "us-west")
        };
        GivenTemplatePlaceholders(placeholders);
        GivenUserClaims(new Claim("sub", "123"));

        List<PlaceholderNameAndValue> capturedPlaceholders = null;

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamPathTemplate, List<PlaceholderNameAndValue>>(
                (c, claims, dp, p) => capturedPlaceholders = p)
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedPlaceholders.Should().NotBeNull();
        capturedPlaceholders.Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_WithMultipleClaimsToPath_ShouldProcessAll()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0),
            new ClaimToThing("tenantId", "tenant", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/tenants/{tenantId}/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(
            new Claim("sub", "123"),
            new Claim("tenant", "abc"));

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockChangeDownstreamPathTemplate.Verify(
            x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithNullClaimsToPath_ShouldCallNextDelegate()
    {
        // Arrange - DownstreamRouteBuilder creates empty list when null is passed
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToDownstreamPath(null)
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockChangeDownstreamPathTemplate.Verify(
            x => x.ChangeDownstreamPath(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldSetAllErrors()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(new Claim("sub", "123"));

        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError, 500),
            new TestError("Error 2", OcelotErrorCode.CannotFindDataError, 404)
        };
        var errorResponse = new ErrorResponse(errors);

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(errorResponse);

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var resultErrors = _httpContext.Items.Errors();
        resultErrors.Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_WithNoUserClaims_ShouldStillCallChangePath()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        // No user claims set

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockChangeDownstreamPathTemplate.Verify(
            x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithEmptyPlaceholders_ShouldPassEmptyList()
    {
        // Arrange
        var claimsToPath = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", "", 0)
        };
        GivenADownstreamRoute(claimsToPath, "/users/{userId}");
        GivenTemplatePlaceholders(new List<PlaceholderNameAndValue>());
        GivenUserClaims(new Claim("sub", "123"));

        List<PlaceholderNameAndValue> capturedPlaceholders = null;

        _mockChangeDownstreamPathTemplate
            .Setup(x => x.ChangeDownstreamPath(
                claimsToPath,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamPathTemplate>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamPathTemplate, List<PlaceholderNameAndValue>>(
                (c, claims, dp, p) => capturedPlaceholders = p)
            .Returns(new OkResponse());

        var middleware = new ClaimsToDownstreamPathMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockChangeDownstreamPathTemplate.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedPlaceholders.Should().NotBeNull();
        capturedPlaceholders.Should().BeEmpty();
    }

    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode)
            : base(message, code, httpStatusCode)
        {
        }
    }
}
