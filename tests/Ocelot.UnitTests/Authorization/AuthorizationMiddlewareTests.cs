using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Authorization;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.Authorization;

/// <summary>
/// Tests for <see cref="AuthorizationMiddleware"/>.
/// </summary>
public class AuthorizationMiddlewareTests
{
    private readonly Mock<IClaimsAuthorizer> _mockClaimsAuthorizer;
    private readonly Mock<IScopesAuthorizer> _mockScopesAuthorizer;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public AuthorizationMiddlewareTests()
    {
        _mockClaimsAuthorizer = new Mock<IClaimsAuthorizer>();
        _mockScopesAuthorizer = new Mock<IScopesAuthorizer>();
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

    private void GivenADownstreamRoute(
        bool isAuthenticated = false,
        bool isAuthorized = false,
        List<string> allowedScopes = null,
        Dictionary<string, string> routeClaimsRequirement = null)
    {
        var authOptions = new AuthenticationOptions(
            allowedScopes ?? new List<string>(),
            isAuthenticated ? new[] { "TestScheme" } : Array.Empty<string>());

        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithAuthenticationOptions(authOptions)
            .WithRouteClaimsRequirement(routeClaimsRequirement ?? new Dictionary<string, string>())
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenAuthenticatedUser(string name = "testuser", params Claim[] additionalClaims)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.NameIdentifier, "123")
        };
        claims.AddRange(additionalClaims);

        var identity = new ClaimsIdentity(claims, "TestScheme");
        var principal = new ClaimsPrincipal(identity);
        _httpContext.User = principal;
    }

    private void GivenTemplatePlaceholderNameAndValues(List<PlaceholderNameAndValue> values = null)
    {
        _httpContext.Items.UpsertTemplatePlaceholderNameAndValues(values ?? new List<PlaceholderNameAndValue>());
    }

    private void GivenOptionsRequest()
    {
        _httpContext.Request.Method = HttpMethods.Options;
    }

    private void GivenGetRequest()
    {
        _httpContext.Request.Method = HttpMethods.Get;
        _httpContext.Request.Path = "/api/test";
    }

    private void GivenScopesAuthorizerReturnsOk()
    {
        _mockScopesAuthorizer
            .Setup(x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<List<string>>()))
            .Returns(new OkResponse<bool>(true));
    }

    private void GivenScopesAuthorizerReturnsError(Error error)
    {
        var errorResponse = new ErrorResponse<bool>(error);
        _mockScopesAuthorizer
            .Setup(x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<List<string>>()))
            .Returns(errorResponse);
    }

    private void GivenClaimsAuthorizerReturnsOk()
    {
        _mockClaimsAuthorizer
            .Setup(x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new OkResponse<bool>(true));
    }

    private void GivenClaimsAuthorizerReturnsUnauthorized()
    {
        _mockClaimsAuthorizer
            .Setup(x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(new OkResponse<bool>(false));
    }

    private void GivenClaimsAuthorizerReturnsError(Error error)
    {
        var errorResponse = new ErrorResponse<bool>(error);
        _mockClaimsAuthorizer
            .Setup(x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<List<PlaceholderNameAndValue>>()))
            .Returns(errorResponse);
    }

    [Fact]
    public async Task Invoke_WhenNotAuthenticatedAndNotAuthorized_ShouldCallNext()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: false, isAuthorized: false);
        GivenGetRequest();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _httpContext.Items.Errors().Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_WhenOptionsRequest_ShouldCallNextWithoutAuthorization()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: true,
            isAuthorized: true,
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenOptionsRequest();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockClaimsAuthorizer.Verify(
            x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenScopesAuthorizationFails_ShouldSetError()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: true,
            allowedScopes: new List<string> { "read", "write" });
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenScopesAuthorizerReturnsError(new ScopeNotAuthorizedError("User does not have required scope"));

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        _httpContext.Items.Errors().Should().ContainSingle();
    }

    [Fact]
    public async Task Invoke_WhenClaimsAuthorizationFails_ShouldSetError()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: false,
            isAuthorized: true,
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenTemplatePlaceholderNameAndValues();
        GivenClaimsAuthorizerReturnsError(new ClaimValueNotAuthorizedError("Claim value not authorized"));

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        _httpContext.Items.Errors().Should().ContainSingle();
    }

    [Fact]
    public async Task Invoke_WhenClaimsAuthorizationReturnsUnauthorized_ShouldSetUnauthorizedError()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: false,
            isAuthorized: true,
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenTemplatePlaceholderNameAndValues();
        GivenClaimsAuthorizerReturnsUnauthorized();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Should().BeOfType<UnauthorizedError>();
    }

    [Fact]
    public async Task Invoke_WhenScopesAndClaimsAuthorized_ShouldCallNext()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: true,
            isAuthorized: true,
            allowedScopes: new List<string> { "read" },
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenTemplatePlaceholderNameAndValues();
        GivenScopesAuthorizerReturnsOk();
        GivenClaimsAuthorizerReturnsOk();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _httpContext.Items.Errors().Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_WhenAuthenticatedButNoClaimsRequired_ShouldCallNext()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: true,
            isAuthorized: false,
            allowedScopes: new List<string>());
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenScopesAuthorizerReturnsOk();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_ShouldPassUserClaimsToScopesAuthorizer()
    {
        // Arrange
        var allowedScopes = new List<string> { "read", "write" };
        GivenADownstreamRoute(isAuthenticated: true, allowedScopes: allowedScopes);
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenScopesAuthorizerReturnsOk();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockScopesAuthorizer.Verify(
            x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.Is<List<string>>(s => s.SequenceEqual(allowedScopes))),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldPassRouteClaimsToClaimsAuthorizer()
    {
        // Arrange
        var routeClaims = new Dictionary<string, string> { { "Role", "Admin" }, { "Department", "IT" } };
        GivenADownstreamRoute(
            isAuthenticated: false,
            isAuthorized: true,
            routeClaimsRequirement: routeClaims);
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenTemplatePlaceholderNameAndValues();
        GivenClaimsAuthorizerReturnsOk();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockClaimsAuthorizer.Verify(
            x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Role") && d.ContainsKey("Department")),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldPassPlaceholdersToClaimsAuthorizer()
    {
        // Arrange
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("userId", "123"),
            new PlaceholderNameAndValue("tenantId", "456")
        };
        GivenADownstreamRoute(
            isAuthenticated: false,
            isAuthorized: true,
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenTemplatePlaceholderNameAndValues(placeholders);
        GivenClaimsAuthorizerReturnsOk();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockClaimsAuthorizer.Verify(
            x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<Dictionary<string, string>>(),
                It.Is<List<PlaceholderNameAndValue>>(p => p.Count == 2)),
            Times.Once);
    }

    [Fact]
    public void Constructor_ShouldInitializeMiddleware()
    {
        // Act
        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("AuthorizationMiddleware");
    }

    [Fact]
    public async Task Invoke_WhenScopesFails_ShouldNotCheckClaims()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: true,
            isAuthorized: true,
            allowedScopes: new List<string> { "read" },
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenTemplatePlaceholderNameAndValues();
        GivenScopesAuthorizerReturnsError(new ScopeNotAuthorizedError("Scope not authorized"));

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockClaimsAuthorizer.Verify(
            x => x.Authorize(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<Dictionary<string, string>>(),
                It.IsAny<List<PlaceholderNameAndValue>>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenOnlyClaimsRequired_ShouldSkipScopesCheck()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: false,
            isAuthorized: true,
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenGetRequest();
        GivenAuthenticatedUser();
        GivenTemplatePlaceholderNameAndValues();
        GivenClaimsAuthorizerReturnsOk();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockScopesAuthorizer.Verify(
            x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<List<string>>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenMultipleScopeErrors_ShouldAddAllErrors()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: true,
            allowedScopes: new List<string> { "read", "write" });
        GivenGetRequest();
        GivenAuthenticatedUser();

        var errors = new List<Error>
        {
            new ScopeNotAuthorizedError("Missing scope: read"),
            new ScopeNotAuthorizedError("Missing scope: write")
        };
        var errorResponse = new ErrorResponse<bool>(errors);
        _mockScopesAuthorizer
            .Setup(x => x.Authorize(It.IsAny<ClaimsPrincipal>(), It.IsAny<List<string>>()))
            .Returns(errorResponse);

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        _httpContext.Items.Errors().Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_WhenUnauthorizedError_ShouldContainUserName()
    {
        // Arrange
        GivenADownstreamRoute(
            isAuthenticated: false,
            isAuthorized: true,
            routeClaimsRequirement: new Dictionary<string, string> { { "Role", "Admin" } });
        GivenGetRequest();
        GivenAuthenticatedUser("specific_user");
        GivenTemplatePlaceholderNameAndValues();
        GivenClaimsAuthorizerReturnsUnauthorized();

        var middleware = new AuthorizationMiddleware(
            CreateNextDelegate(),
            _mockClaimsAuthorizer.Object,
            _mockScopesAuthorizer.Object,
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Message.Should().Contain("specific_user");
    }
}
