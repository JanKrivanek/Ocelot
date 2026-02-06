using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Infrastructure.Claims;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.QueryStrings;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.QueryStrings;

public class ClaimsToQueryStringMiddlewareTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IAddQueriesToRequest> _addQueriesToRequest;
    private ClaimsToQueryStringMiddleware _middleware;
    private RequestDelegate _next;
    private bool _nextCalled;

    public ClaimsToQueryStringMiddlewareTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _addQueriesToRequest = new Mock<IAddQueriesToRequest>();

        _loggerFactory.Setup(x => x.CreateLogger<ClaimsToQueryStringMiddleware>())
            .Returns(_logger.Object);

        _nextCalled = false;
        _next = context =>
        {
            _nextCalled = true;
            return Task.CompletedTask;
        };

        _middleware = new ClaimsToQueryStringMiddleware(
            _next,
            _loggerFactory.Object,
            _addQueriesToRequest.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var middleware = new ClaimsToQueryStringMiddleware(
            _next,
            _loggerFactory.Object,
            _addQueriesToRequest.Object);

        // Assert
        middleware.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldCreateLoggerOfCorrectType()
    {
        // Arrange
        var loggerFactory = new Mock<IOcelotLoggerFactory>();
        var logger = new Mock<IOcelotLogger>();
        var addQueriesToRequest = new Mock<IAddQueriesToRequest>();

        loggerFactory.Setup(x => x.CreateLogger<ClaimsToQueryStringMiddleware>())
            .Returns(logger.Object);

        // Act
        var middleware = new ClaimsToQueryStringMiddleware(
            _next,
            loggerFactory.Object,
            addQueriesToRequest.Object);

        // Assert
        loggerFactory.Verify(x => x.CreateLogger<ClaimsToQueryStringMiddleware>(), Times.Once);
    }

    #endregion

    #region Invoke Tests - No Claims To Queries

    [Fact]
    public async Task Invoke_WithEmptyClaimsToQueries_ShouldCallNext()
    {
        // Arrange
        var httpContext = CreateHttpContext(new List<ClaimToThing>());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _addQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithNullClaimsToQueries_ShouldCallNext()
    {
        // Arrange
        var httpContext = CreateHttpContext(null);

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    #endregion

    #region Invoke Tests - With Claims To Queries

    [Fact]
    public async Task Invoke_WithClaimsToQueries_ShouldCallAddQueriesToRequest()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _addQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithClaimsToQueries_AndSuccessfulResponse_ShouldCallNext()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithClaimsToQueries_ShouldLogInformation()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _logger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
    }

    #endregion

    #region Invoke Tests - Error Handling

    [Fact]
    public async Task Invoke_WithErrorResponse_ShouldNotCallNext()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "nonexistent", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);
        var errors = new List<Error> { new CannotFindClaimError("Cannot find claim") };

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new ErrorResponse(errors));

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WithErrorResponse_ShouldLogWarning()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "nonexistent", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);
        var errors = new List<Error> { new CannotFindClaimError("Cannot find claim") };

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new ErrorResponse(errors));

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _logger.Verify(x => x.LogWarning(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithErrorResponse_ShouldSetErrorsOnContext()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "nonexistent", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);
        var expectedErrors = new List<Error> { new CannotFindClaimError("Cannot find claim") };

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new ErrorResponse(expectedErrors));

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        var errors = httpContext.Items.Errors();
        errors.Should().NotBeEmpty();
        errors.Should().HaveCount(1);
    }

    #endregion

    #region Invoke Tests - User Claims

    [Fact]
    public async Task Invoke_ShouldPassUserClaimsToAddQueriesToRequest()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var userClaims = new List<Claim>
        {
            new Claim("sub", "12345"),
            new Claim("email", "test@example.com")
        };
        var httpContext = CreateHttpContext(claimsToQueries, userClaims);
        IEnumerable<Claim> capturedClaims = null;

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, r) => capturedClaims = claims)
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        capturedClaims.Should().NotBeNull();
        capturedClaims.Should().HaveCount(2);
        capturedClaims.Should().Contain(c => c.Type == "sub" && c.Value == "12345");
        capturedClaims.Should().Contain(c => c.Type == "email" && c.Value == "test@example.com");
    }

    [Fact]
    public async Task Invoke_WithNoUserClaims_ShouldPassEmptyClaims()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries, new List<Claim>());
        IEnumerable<Claim> capturedClaims = null;

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, r) => capturedClaims = claims)
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        capturedClaims.Should().NotBeNull();
        capturedClaims.Should().BeEmpty();
    }

    #endregion

    #region Invoke Tests - DownstreamRequest

    [Fact]
    public async Task Invoke_ShouldPassDownstreamRequestToAddQueriesToRequest()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);
        var expectedRequest = httpContext.Items.DownstreamRequest();
        DownstreamRequest capturedRequest = null;

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, r) => capturedRequest = r)
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Should().BeSameAs(expectedRequest);
    }

    #endregion

    #region Invoke Tests - Multiple Claims To Queries

    [Fact]
    public async Task Invoke_WithMultipleClaimsToQueries_ShouldPassAllToAddQueriesToRequest()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0),
            new ClaimToThing("email", "email", string.Empty, 0),
            new ClaimToThing("role", "role", ",", 0)
        };
        var httpContext = CreateHttpContext(claimsToQueries);
        List<ClaimToThing> capturedClaimsToQueries = null;

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                It.IsAny<List<ClaimToThing>>(),
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Callback<List<ClaimToThing>, IEnumerable<Claim>, DownstreamRequest>((c, claims, r) => capturedClaimsToQueries = c)
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        capturedClaimsToQueries.Should().NotBeNull();
        capturedClaimsToQueries.Should().HaveCount(3);
        capturedClaimsToQueries.Should().BeEquivalentTo(claimsToQueries);
    }

    #endregion

    #region Integration-like Tests

    [Fact]
    public async Task Invoke_FullFlow_WithSuccessfulClaimsMapping_ShouldCompleteSuccessfully()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0),
            new ClaimToThing("tenant", "tenant_id", string.Empty, 0)
        };
        var userClaims = new List<Claim>
        {
            new Claim("sub", "user-12345"),
            new Claim("tenant_id", "tenant-abc"),
            new Claim("email", "user@example.com")
        };
        var httpContext = CreateHttpContext(claimsToQueries, userClaims);

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new OkResponse());

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _addQueriesToRequest.Verify(
            x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()),
            Times.Once);
        httpContext.Items.Errors().Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_FullFlow_WithFailedClaimsMapping_ShouldSetErrorAndNotCallNext()
    {
        // Arrange
        var claimsToQueries = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "nonexistent_claim", string.Empty, 0)
        };
        var userClaims = new List<Claim>
        {
            new Claim("sub", "user-12345")
        };
        var httpContext = CreateHttpContext(claimsToQueries, userClaims);
        var errors = new List<Error> { new CannotFindClaimError("Cannot find claim for key: nonexistent_claim") };

        _addQueriesToRequest
            .Setup(x => x.SetQueriesOnDownstreamRequest(
                claimsToQueries,
                It.IsAny<IEnumerable<Claim>>(),
                It.IsAny<DownstreamRequest>()))
            .Returns(new ErrorResponse(errors));

        // Act
        await _middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        httpContext.Items.Errors().Should().NotBeEmpty();
    }

    #endregion

    #region Helper Methods

    private HttpContext CreateHttpContext(List<ClaimToThing> claimsToQueries, List<Claim> userClaims = null)
    {
        var context = new DefaultHttpContext();

        // Set up downstream route with claims to queries
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithClaimsToQueries(claimsToQueries ?? new List<ClaimToThing>())
            .WithDownstreamPathTemplate("/api/test")
            .Build();

        context.Items.UpsertDownstreamRoute(downstreamRoute);

        // Set up downstream request
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(request);
        context.Items.UpsertDownstreamRequest(downstreamRequest);

        // Set up user claims
        if (userClaims != null && userClaims.Count > 0)
        {
            var identity = new ClaimsIdentity(userClaims, "TestAuth");
            context.User = new ClaimsPrincipal(identity);
        }
        else
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity());
        }

        return context;
    }

    #endregion
}
