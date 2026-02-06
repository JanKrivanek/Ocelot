using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Infrastructure.RequestData;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.RequestId;
using Ocelot.RequestId.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.RequestId.Middleware;

/// <summary>
/// Tests for <see cref="RequestIdMiddleware"/>.
/// </summary>
public class RequestIdMiddlewareTests
{
    private readonly Mock<IRequestScopedDataRepository> _mockRequestScopedDataRepository;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public RequestIdMiddlewareTests()
    {
        _mockRequestScopedDataRepository = new Mock<IRequestScopedDataRepository>();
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

    private void GivenADownstreamRoute(string requestIdKey = null)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithRequestIdKey(requestIdKey)
            .WithDownstreamPathTemplate("/test")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private DownstreamRequest GivenADownstreamRequest()
    {
        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);
        _httpContext.Items.UpsertDownstreamRequest(downstreamRequest);
        return downstreamRequest;
    }

    private void GivenUpstreamRequestIdHeader(string key, string value)
    {
        _httpContext.Request.Headers[key] = value;
    }

    [Fact]
    public async Task Invoke_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenADownstreamRequest();

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithUpstreamRequestIdHeader_ShouldSetTraceIdentifier()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        GivenADownstreamRequest();
        GivenUpstreamRequestIdHeader("X-Request-Id", "upstream-request-123");

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        _mockRequestScopedDataRepository
            .Setup(x => x.Add(RequestIdMiddleware.RequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.TraceIdentifier.Should().Be("upstream-request-123");
    }

    [Fact]
    public async Task Invoke_WithUpstreamRequestIdHeader_ShouldAddRequestIdToRepository()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        GivenADownstreamRequest();
        GivenUpstreamRequestIdHeader("X-Request-Id", "upstream-request-123");

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        _mockRequestScopedDataRepository
            .Setup(x => x.Add(RequestIdMiddleware.RequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestScopedDataRepository.Verify(
            x => x.Add(RequestIdMiddleware.RequestIdName, "upstream-request-123"),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithExistingDifferentRequestId_ShouldStorePreviousAndUpdateCurrent()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        GivenADownstreamRequest();
        GivenUpstreamRequestIdHeader("X-Request-Id", "new-request-123");

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new OkResponse<string>("previous-request-456"));

        _mockRequestScopedDataRepository
            .Setup(x => x.Add(RequestIdMiddleware.PreviousRequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        _mockRequestScopedDataRepository
            .Setup(x => x.Update(RequestIdMiddleware.RequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestScopedDataRepository.Verify(
            x => x.Add(RequestIdMiddleware.PreviousRequestIdName, "previous-request-456"),
            Times.Once);
        _mockRequestScopedDataRepository.Verify(
            x => x.Update(RequestIdMiddleware.RequestIdName, "new-request-123"),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithRequestIdKey_ShouldAddRequestIdHeaderToDownstreamRequest()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        var downstreamRequest = GivenADownstreamRequest();

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        downstreamRequest.Headers.Contains("X-Request-Id").Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithNoRequestIdKey_ShouldNotAddRequestIdHeaderToDownstreamRequest()
    {
        // Arrange
        GivenADownstreamRoute(null); // No request ID key
        var downstreamRequest = GivenADownstreamRequest();

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        // Should not add custom request ID header when key is not specified
        downstreamRequest.Headers.Contains("X-Request-Id").Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WithDefaultRequestIdKey_ShouldUseDefaultKey()
    {
        // Arrange
        GivenADownstreamRoute(null); // Will use default "RequestId"
        GivenADownstreamRequest();
        GivenUpstreamRequestIdHeader(DefaultRequestIdKey.Value, "default-request-123");

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        _mockRequestScopedDataRepository
            .Setup(x => x.Add(RequestIdMiddleware.RequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.TraceIdentifier.Should().Be("default-request-123");
    }

    [Fact]
    public async Task Invoke_WithRequestIdAlreadyInDownstreamHeaders_ShouldNotAddDuplicate()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        var downstreamRequest = GivenADownstreamRequest();
        downstreamRequest.Headers.Add("X-Request-Id", "existing-request-id");

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        // Should only have one X-Request-Id header
        downstreamRequest.Headers.TryGetValues("X-Request-Id", out var values);
        values.Count().Should().Be(1);
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Arrange & Act
        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("RequestIdMiddleware");
    }

    [Fact]
    public void RequestIdName_ShouldBeCorrectValue()
    {
        // Assert
        RequestIdMiddleware.RequestIdName.Should().Be("RequestId");
    }

    [Fact]
    public void PreviousRequestIdName_ShouldBeCorrectValue()
    {
        // Assert
        RequestIdMiddleware.PreviousRequestIdName.Should().Be("PreviousRequestId");
    }

    [Fact]
    public async Task Invoke_WithExistingSameRequestId_ShouldNotStorePreviousAndShouldAdd()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        GivenADownstreamRequest();
        GivenUpstreamRequestIdHeader("X-Request-Id", "same-request-123");

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new OkResponse<string>("same-request-123"));

        _mockRequestScopedDataRepository
            .Setup(x => x.Add(RequestIdMiddleware.RequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        // Should NOT add previous request ID since they are the same
        _mockRequestScopedDataRepository.Verify(
            x => x.Add(RequestIdMiddleware.PreviousRequestIdName, It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithEmptyPreviousRequestId_ShouldAddNewRequestId()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        GivenADownstreamRequest();
        GivenUpstreamRequestIdHeader("X-Request-Id", "new-request-123");

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new OkResponse<string>(string.Empty)); // Empty previous request ID

        _mockRequestScopedDataRepository
            .Setup(x => x.Add(RequestIdMiddleware.RequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestScopedDataRepository.Verify(
            x => x.Add(RequestIdMiddleware.RequestIdName, "new-request-123"),
            Times.Once);
        _mockRequestScopedDataRepository.Verify(
            x => x.Add(RequestIdMiddleware.PreviousRequestIdName, It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithNoUpstreamRequestIdHeader_ShouldUseTraceIdentifier()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        var downstreamRequest = GivenADownstreamRequest();
        var originalTraceIdentifier = _httpContext.TraceIdentifier;

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        // Should add request ID header with the TraceIdentifier value
        downstreamRequest.Headers.TryGetValues("X-Request-Id", out var values);
        values.Should().NotBeNull();
        values.First().Should().Be(originalTraceIdentifier);
    }

    [Fact]
    public async Task Invoke_WithMultipleRequestIdHeaders_ShouldUseFirstValue()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        GivenADownstreamRequest();
        _httpContext.Request.Headers["X-Request-Id"] = new Microsoft.Extensions.Primitives.StringValues(new[] { "first-id", "second-id" });

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        _mockRequestScopedDataRepository
            .Setup(x => x.Add(RequestIdMiddleware.RequestIdName, It.IsAny<string>()))
            .Returns(new OkResponse());

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.TraceIdentifier.Should().Be("first-id");
    }

    [Fact]
    public async Task Invoke_WithEmptyRequestIdValue_ShouldNotAddToDownstreamHeaders()
    {
        // Arrange
        GivenADownstreamRoute("X-Request-Id");
        var downstreamRequest = GivenADownstreamRequest();

        // Set trace identifier to empty
        _httpContext.TraceIdentifier = string.Empty;

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        // Should not add header when value is empty
        downstreamRequest.Headers.Contains("X-Request-Id").Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WithCustomRequestIdKey_ShouldUseCustomKey()
    {
        // Arrange
        GivenADownstreamRoute("X-Correlation-Id");
        var downstreamRequest = GivenADownstreamRequest();

        _mockRequestScopedDataRepository
            .Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new TestError("Not found", Ocelot.Errors.OcelotErrorCode.CannotFindDataError, 404)));

        var middleware = new RequestIdMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestScopedDataRepository.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        downstreamRequest.Headers.Contains("X-Correlation-Id").Should().BeTrue();
        downstreamRequest.Headers.Contains("X-Request-Id").Should().BeFalse();
    }

    private class TestError : Ocelot.Errors.Error
    {
        public TestError(string message, Ocelot.Errors.OcelotErrorCode code, int httpStatusCode)
            : base(message, code, httpStatusCode)
        {
        }
    }
}
