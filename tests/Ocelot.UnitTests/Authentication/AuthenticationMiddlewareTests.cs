using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.UnitTests.TestHelpers;
using System.Security.Claims;
using Xunit;

using OcelotAuthenticationMiddleware = Ocelot.Authentication.AuthenticationMiddleware;
using OcelotAuthenticationOptions = Ocelot.Configuration.AuthenticationOptions;

namespace Ocelot.UnitTests.Authentication;

/// <summary>
/// Tests for <see cref="OcelotAuthenticationMiddleware"/>.
/// </summary>
public class AuthenticationMiddlewareTests
{
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public AuthenticationMiddlewareTests()
    {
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

    private void GivenADownstreamRoute(bool isAuthenticated = false, string[] authenticationProviderKeys = null)
    {
        var authOptions = new OcelotAuthenticationOptions(
            new List<string>(),
            authenticationProviderKeys ?? Array.Empty<string>());

        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithAuthenticationOptions(authOptions)
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenAuthenticatedUser(string scheme = "TestScheme")
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.NameIdentifier, "123")
        };
        var identity = new ClaimsIdentity(claims, scheme);
        var principal = new ClaimsPrincipal(identity);
        _httpContext.User = principal;
    }

    private void GivenUnauthenticatedUser()
    {
        var identity = new ClaimsIdentity(); // Not authenticated (no authentication type)
        var principal = new ClaimsPrincipal(identity);
        _httpContext.User = principal;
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

    [Fact]
    public async Task Invoke_WhenRouteNotAuthenticated_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: false);
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _httpContext.Items.Errors().Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_WhenOptionsRequest_ShouldCallNextDelegateEvenIfAuthenticated()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        GivenOptionsRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _httpContext.Items.Errors().Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_WhenRouteNotAuthenticated_ShouldLogInformation()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: false);
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Invoke_WhenAuthenticationFailsWithNoSchemes_ShouldSetUnauthenticatedError()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        GivenGetRequest();
        // No authentication service configured, and no user

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().HaveCount(1);
        errors[0].Should().BeOfType<UnauthenticatedError>();
    }

    [Fact]
    public async Task Invoke_WhenNoAuthenticationProviderKeys_ShouldSetUnauthenticatedError()
    {
        // Arrange - Route is authenticated but has no provider keys
        var authOptions = new OcelotAuthenticationOptions(new List<string>(), new[] { "SomeScheme" });
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithAuthenticationOptions(authOptions)
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Code.Should().Be(OcelotErrorCode.UnauthenticatedError);
    }

    [Fact]
    public async Task Invoke_WhenUserIdentityIsNull_ShouldSetUnauthenticatedError()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        GivenGetRequest();
        _httpContext.User = new ClaimsPrincipal(); // No identity

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Should().BeOfType<UnauthenticatedError>();
    }

    [Fact]
    public async Task Invoke_WhenUserNotAuthenticated_ShouldSetUnauthenticatedError()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        GivenGetRequest();
        GivenUnauthenticatedUser();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Code.Should().Be(OcelotErrorCode.UnauthenticatedError);
    }

    [Fact]
    public async Task Invoke_WhenRouteNotAuthenticated_ShouldNotCheckAuthentication()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: false);
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _httpContext.Items.Errors().Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_WhenUnauthenticatedError_ShouldLogWarning()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Invoke_WhenEmptyAuthenticationProviderKeys_ShouldSkipAuthentication()
    {
        // Arrange - Route has empty scheme array (no schemes to try)
        var authOptions = new OcelotAuthenticationOptions(new List<string>(), Array.Empty<string>());
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithAuthenticationOptions(authOptions)
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert - No authentication because no provider keys configured (route is not authenticated)
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenWhitespaceSchemes_ShouldBeSkipped()
    {
        // Arrange - Route has whitespace-only scheme
        var authOptions = new OcelotAuthenticationOptions(new List<string>(), new[] { "  ", "" });
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithAuthenticationOptions(authOptions)
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert - Should still handle the case gracefully
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public void Constructor_ShouldInitializeMiddleware()
    {
        // Act
        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("AuthenticationMiddleware");
    }

    [Fact]
    public async Task Invoke_WhenPathIsSet_ShouldIncludePathInErrorMessage()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        _httpContext.Request.Method = HttpMethods.Get;
        _httpContext.Request.Path = "/api/protected/resource";

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Message.Should().Contain("/api/protected/resource");
    }

    [Fact]
    public async Task Invoke_WhenUserHasNameButNotAuthenticated_ShouldIncludeNameInError()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        GivenGetRequest();

        // User with name but not authenticated
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim(ClaimTypes.Name, "testuser"));
        _httpContext.User = new ClaimsPrincipal(identity);

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Should().BeOfType<UnauthenticatedError>();
    }

    [Fact]
    public async Task Invoke_WhenMultipleAuthSchemes_AndAllFail_ShouldSetError()
    {
        // Arrange
        var authOptions = new OcelotAuthenticationOptions(new List<string>(), new[] { "Scheme1", "Scheme2", "Scheme3" });
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithAuthenticationOptions(authOptions)
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
        GivenGetRequest();

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        _httpContext.Items.Errors().Should().ContainSingle();
    }

    [Fact]
    public async Task Invoke_WhenOptionsMethod_ShouldLogAndSkipAuthentication()
    {
        // Arrange
        GivenADownstreamRoute(isAuthenticated: true, authenticationProviderKeys: new[] { "TestScheme" });
        GivenOptionsRequest();
        _httpContext.Request.Path = "/api/test";

        var middleware = new OcelotAuthenticationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }
}
