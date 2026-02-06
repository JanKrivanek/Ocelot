using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.Security;
using Ocelot.Security.Middleware;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Security.Middleware;

/// <summary>
/// Tests for <see cref="SecurityMiddleware"/>.
/// </summary>
public class SecurityMiddlewareTests
{
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public SecurityMiddlewareTests()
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

    private void GivenADownstreamRoute()
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    [Fact]
    public async Task Invoke_WhenNoPolicies_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute();
        var securityPolicies = new List<ISecurityPolicy>();

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenNullPolicies_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute();

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            null);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenPolicyReturnsSuccess_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute();

        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(new OkResponse());

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenPolicyReturnsError_ShouldSetErrorsAndNotCallNext()
    {
        // Arrange
        GivenADownstreamRoute();

        var error = new TestError("Security policy failed", OcelotErrorCode.UnauthorizedError, 403);
        var errorResponse = new ErrorResponse(error);

        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(errorResponse);

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().HaveCount(1);
        errors[0].Message.Should().Be("Security policy failed");
    }

    [Fact]
    public async Task Invoke_WhenMultiplePoliciesAllSuccess_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute();

        var mockPolicy1 = new Mock<ISecurityPolicy>();
        mockPolicy1
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(new OkResponse());

        var mockPolicy2 = new Mock<ISecurityPolicy>();
        mockPolicy2
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(new OkResponse());

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy1.Object, mockPolicy2.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        mockPolicy1.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext), Times.Once);
        mockPolicy2.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenFirstPolicyFails_ShouldNotCallSubsequentPolicies()
    {
        // Arrange
        GivenADownstreamRoute();

        var error = new TestError("First policy failed", OcelotErrorCode.UnauthorizedError, 403);
        var errorResponse = new ErrorResponse(error);

        var mockPolicy1 = new Mock<ISecurityPolicy>();
        mockPolicy1
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(errorResponse);

        var mockPolicy2 = new Mock<ISecurityPolicy>();
        mockPolicy2
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(new OkResponse());

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy1.Object, mockPolicy2.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        mockPolicy1.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext), Times.Once);
        mockPolicy2.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext), Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenSecondPolicyFails_ShouldSetErrorsFromSecondPolicy()
    {
        // Arrange
        GivenADownstreamRoute();

        var mockPolicy1 = new Mock<ISecurityPolicy>();
        mockPolicy1
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(new OkResponse());

        var error = new TestError("Second policy failed", OcelotErrorCode.UnauthorizedError, 403);
        var errorResponse = new ErrorResponse(error);

        var mockPolicy2 = new Mock<ISecurityPolicy>();
        mockPolicy2
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(errorResponse);

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy1.Object, mockPolicy2.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = _httpContext.Items.Errors();
        errors.Should().HaveCount(1);
        errors[0].Message.Should().Be("Second policy failed");
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Arrange & Act
        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            new List<ISecurityPolicy>());

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("SecurityMiddleware");
    }

    [Fact]
    public async Task Invoke_ShouldPassDownstreamRouteToPolicy()
    {
        // Arrange
        GivenADownstreamRoute();
        DownstreamRoute capturedRoute = null;

        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Callback<DownstreamRoute, HttpContext>((route, ctx) => capturedRoute = route)
            .Returns(new OkResponse());

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedRoute.Should().NotBeNull();
        capturedRoute.DownstreamPathTemplate.Value.Should().Be("/test");
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldSetAllErrors()
    {
        // Arrange
        GivenADownstreamRoute();

        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnauthorizedError, 403),
            new TestError("Error 2", OcelotErrorCode.UnauthenticatedError, 401)
        };
        var errorResponse = new ErrorResponse(errors);

        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), _httpContext))
            .Returns(errorResponse);

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
        var resultErrors = _httpContext.Items.Errors();
        resultErrors.Should().HaveCount(2);
    }

    [Fact]
    public async Task Invoke_WhenEmptyPoliciesList_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute();
        var securityPolicies = new List<ISecurityPolicy>();

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_ShouldPassHttpContextToPolicy()
    {
        // Arrange
        GivenADownstreamRoute();
        HttpContext capturedContext = null;

        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Callback<DownstreamRoute, HttpContext>((route, ctx) => capturedContext = ctx)
            .Returns(new OkResponse());

        var securityPolicies = new List<ISecurityPolicy> { mockPolicy.Object };

        var middleware = new SecurityMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            securityPolicies);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        capturedContext.Should().BeSameAs(_httpContext);
    }

    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode)
            : base(message, code, httpStatusCode)
        {
        }
    }
}
