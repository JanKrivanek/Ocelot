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
using Xunit;

namespace Ocelot.UnitTests.Security.Middleware;

public class SecurityMiddlewareTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<RequestDelegate> _next;
    private bool _nextCalled;

    public SecurityMiddlewareTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _next = new Mock<RequestDelegate>();
        _nextCalled = false;

        _loggerFactory
            .Setup(x => x.CreateLogger<SecurityMiddleware>())
            .Returns(_logger.Object);

        _next
            .Setup(x => x.Invoke(It.IsAny<HttpContext>()))
            .Callback(() => _nextCalled = true)
            .Returns(Task.CompletedTask);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange
        var policies = new List<ISecurityPolicy>();

        // Act
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().Be(_logger.Object);
        middleware.MiddlewareName.Should().Be(nameof(SecurityMiddleware));
    }

    [Fact]
    public void Constructor_WithNullPolicies_ShouldNotThrow()
    {
        // Arrange & Act
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            null);

        // Assert
        middleware.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithEmptyPolicies_ShouldInitialize()
    {
        // Arrange
        var policies = Enumerable.Empty<ISecurityPolicy>();

        // Act
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);

        // Assert
        middleware.Should().NotBeNull();
    }

    #endregion

    #region Invoke Tests - No Policies

    [Fact]
    public async Task Invoke_WithNullPolicies_ShouldCallNext()
    {
        // Arrange
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            null);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithEmptyPolicies_ShouldCallNext()
    {
        // Arrange
        var policies = new List<ISecurityPolicy>();
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    #endregion

    #region Invoke Tests - Single Policy

    [Fact]
    public async Task Invoke_WithPolicyReturningOk_ShouldCallNext()
    {
        // Arrange
        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var policies = new List<ISecurityPolicy> { mockPolicy.Object };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
        mockPolicy.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithPolicyReturningError_ShouldNotCallNext()
    {
        // Arrange
        var error = new UnauthenticatedError("Access denied");
        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new ErrorResponse(error));

        var policies = new List<ISecurityPolicy> { mockPolicy.Object };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeFalse();
        mockPolicy.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithPolicyReturningError_ShouldSetErrorsInContext()
    {
        // Arrange
        var error = new UnauthenticatedError("Test error message");
        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new ErrorResponse(error));

        var policies = new List<ISecurityPolicy> { mockPolicy.Object };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        var errors = context.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Message.Should().Be("Test error message");
    }

    #endregion

    #region Invoke Tests - Multiple Policies

    [Fact]
    public async Task Invoke_WithMultiplePoliciesAllOk_ShouldCallAllAndNext()
    {
        // Arrange
        var mockPolicy1 = new Mock<ISecurityPolicy>();
        mockPolicy1
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var mockPolicy2 = new Mock<ISecurityPolicy>();
        mockPolicy2
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var mockPolicy3 = new Mock<ISecurityPolicy>();
        mockPolicy3
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var policies = new List<ISecurityPolicy>
        {
            mockPolicy1.Object,
            mockPolicy2.Object,
            mockPolicy3.Object
        };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
        mockPolicy1.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
        mockPolicy2.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
        mockPolicy3.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithFirstPolicyReturningError_ShouldStopAndNotCallOthers()
    {
        // Arrange
        var error = new UnauthenticatedError("First policy denied");
        var mockPolicy1 = new Mock<ISecurityPolicy>();
        mockPolicy1
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new ErrorResponse(error));

        var mockPolicy2 = new Mock<ISecurityPolicy>();
        mockPolicy2
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var policies = new List<ISecurityPolicy>
        {
            mockPolicy1.Object,
            mockPolicy2.Object
        };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeFalse();
        mockPolicy1.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
        mockPolicy2.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task Invoke_WithSecondPolicyReturningError_ShouldCallFirstAndStopAtSecond()
    {
        // Arrange
        var error = new UnauthenticatedError("Second policy denied");
        var mockPolicy1 = new Mock<ISecurityPolicy>();
        mockPolicy1
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var mockPolicy2 = new Mock<ISecurityPolicy>();
        mockPolicy2
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new ErrorResponse(error));

        var mockPolicy3 = new Mock<ISecurityPolicy>();
        mockPolicy3
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var policies = new List<ISecurityPolicy>
        {
            mockPolicy1.Object,
            mockPolicy2.Object,
            mockPolicy3.Object
        };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeFalse();
        mockPolicy1.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
        mockPolicy2.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
        mockPolicy3.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()), Times.Never);
    }

    [Fact]
    public async Task Invoke_WithLastPolicyReturningError_ShouldCallAllPoliciesButNotNext()
    {
        // Arrange
        var error = new UnauthenticatedError("Last policy denied");
        var mockPolicy1 = new Mock<ISecurityPolicy>();
        mockPolicy1
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var mockPolicy2 = new Mock<ISecurityPolicy>();
        mockPolicy2
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new OkResponse());

        var mockPolicy3 = new Mock<ISecurityPolicy>();
        mockPolicy3
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new ErrorResponse(error));

        var policies = new List<ISecurityPolicy>
        {
            mockPolicy1.Object,
            mockPolicy2.Object,
            mockPolicy3.Object
        };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeFalse();
        mockPolicy1.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
        mockPolicy2.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
        mockPolicy3.Verify(x => x.Security(It.IsAny<DownstreamRoute>(), context), Times.Once);
    }

    #endregion

    #region Invoke Tests - DownstreamRoute Context

    [Fact]
    public async Task Invoke_ShouldPassDownstreamRouteToPolicy()
    {
        // Arrange
        DownstreamRoute capturedRoute = null;
        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Callback<DownstreamRoute, HttpContext>((route, ctx) => capturedRoute = route)
            .Returns(new OkResponse());

        var policies = new List<ISecurityPolicy> { mockPolicy.Object };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);

        var expectedRoute = CreateDownstreamRoute();
        var context = CreateHttpContext(expectedRoute);

        // Act
        await middleware.Invoke(context);

        // Assert
        capturedRoute.Should().NotBeNull();
        capturedRoute.Should().Be(expectedRoute);
    }

    [Fact]
    public async Task Invoke_ShouldPassHttpContextToPolicy()
    {
        // Arrange
        HttpContext capturedContext = null;
        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Callback<DownstreamRoute, HttpContext>((route, ctx) => capturedContext = ctx)
            .Returns(new OkResponse());

        var policies = new List<ISecurityPolicy> { mockPolicy.Object };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);

        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        capturedContext.Should().NotBeNull();
        capturedContext.Should().Be(context);
    }

    #endregion

    #region Invoke Tests - Error Response Handling

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldSetAllErrorsInContext()
    {
        // Arrange
        var errors = new List<Error>
        {
            new UnauthenticatedError("Error 1"),
            new UnauthenticatedError("Error 2")
        };
        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new ErrorResponse(errors));

        var policies = new List<ISecurityPolicy> { mockPolicy.Object };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        var contextErrors = context.Items.Errors();
        contextErrors.Should().HaveCount(2);
        contextErrors[0].Message.Should().Be("Error 1");
        contextErrors[1].Message.Should().Be("Error 2");
    }

    [Fact]
    public async Task Invoke_WithDifferentErrorTypes_ShouldPreserveErrorType()
    {
        // Arrange
        var error = new UnauthenticatedError("Unauthenticated");
        var mockPolicy = new Mock<ISecurityPolicy>();
        mockPolicy
            .Setup(x => x.Security(It.IsAny<DownstreamRoute>(), It.IsAny<HttpContext>()))
            .Returns(new ErrorResponse(error));

        var policies = new List<ISecurityPolicy> { mockPolicy.Object };
        var middleware = new SecurityMiddleware(
            _next.Object,
            _loggerFactory.Object,
            policies);
        var context = CreateHttpContext();

        // Act
        await middleware.Invoke(context);

        // Assert
        var contextErrors = context.Items.Errors();
        contextErrors[0].Should().BeOfType<UnauthenticatedError>();
        contextErrors[0].Code.Should().Be(OcelotErrorCode.UnauthenticatedError);
    }

    #endregion

    #region Helper Methods

    private static HttpContext CreateHttpContext(DownstreamRoute downstreamRoute = null)
    {
        var context = new DefaultHttpContext();
        var route = downstreamRoute ?? CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);
        return context;
    }

    private static DownstreamRoute CreateDownstreamRoute()
    {
        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .Build();
    }

    #endregion
}
