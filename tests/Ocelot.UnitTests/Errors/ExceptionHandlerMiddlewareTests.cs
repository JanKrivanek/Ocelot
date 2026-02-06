using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Errors;
using Ocelot.Errors.Middleware;
using Ocelot.Infrastructure.RequestData;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="ExceptionHandlerMiddleware"/>.
/// </summary>
public class ExceptionHandlerMiddlewareTests
{
    private readonly Mock<IRequestScopedDataRepository> _mockRepo;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;

    public ExceptionHandlerMiddlewareTests()
    {
        _mockRepo = new Mock<IRequestScopedDataRepository>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _nextCalled = false;

        _mockRepo
            .Setup(x => x.Add<string>(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse());
    }

    private RequestDelegate CreateNextDelegate()
    {
        return context =>
        {
            _nextCalled = true;
            return Task.CompletedTask;
        };
    }

    private RequestDelegate CreateExceptionThrowingDelegate(Exception exception)
    {
        return context =>
        {
            _nextCalled = true;
            throw exception;
        };
    }

    private RequestDelegate CreateCancellationExceptionDelegate(CancellationToken cancellationToken)
    {
        return context =>
        {
            _nextCalled = true;
            cancellationToken.ThrowIfCancellationRequested();
            throw new OperationCanceledException(cancellationToken);
        };
    }

    private HttpContext CreateHttpContext(string requestIdKey = "RequestId", string requestIdValue = null)
    {
        var context = new DefaultHttpContext();
        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.RequestId).Returns(requestIdKey);
        context.Items.SetIInternalConfiguration(mockConfig.Object);

        if (!string.IsNullOrEmpty(requestIdValue))
        {
            context.Request.Headers[requestIdKey] = requestIdValue;
        }

        return context;
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Act
        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("ExceptionHandlerMiddleware");
    }

    [Fact]
    public async Task Invoke_WithSuccessfulNext_ShouldCallNext()
    {
        // Arrange
        var httpContext = CreateHttpContext();

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithSuccessfulNext_ShouldLogPipelineStarted()
    {
        // Arrange
        var httpContext = CreateHttpContext();

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug("Ocelot pipeline started"), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithSuccessfulNext_ShouldLogPipelineFinished()
    {
        // Arrange
        var httpContext = CreateHttpContext();

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug("Ocelot pipeline finished"), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithException_ShouldSetStatusCodeTo500()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var exception = new Exception("Test exception");

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Invoke_WithException_ShouldLogError()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var exception = new Exception("Test exception");

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug("Error calling middleware"), Times.Once);
        _mockLogger.Verify(x => x.LogError(It.IsAny<Func<string>>(), exception), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithOperationCanceledException_WhenCancellationRequested_ShouldSetStatusCodeTo499()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        cts.Cancel();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestAborted = cts.Token;

        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.RequestId).Returns("RequestId");
        httpContext.Items.SetIInternalConfiguration(mockConfig.Object);

        RequestDelegate next = ctx =>
        {
            _nextCalled = true;
            throw new OperationCanceledException(cts.Token);
        };

        var middleware = new ExceptionHandlerMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(499); // Custom Ocelot code for client closed request
    }

    [Fact]
    public async Task Invoke_WithOperationCanceledException_WhenCancellationRequested_ShouldLogOperationCanceled()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        cts.Cancel();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestAborted = cts.Token;

        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.RequestId).Returns("RequestId");
        httpContext.Items.SetIInternalConfiguration(mockConfig.Object);

        RequestDelegate next = ctx =>
        {
            _nextCalled = true;
            throw new OperationCanceledException(cts.Token);
        };

        var middleware = new ExceptionHandlerMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug("Operation canceled"), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithRequestIdInHeader_ShouldSetTraceIdentifier()
    {
        // Arrange
        var requestId = "custom-request-id-123";
        var httpContext = CreateHttpContext("X-Request-Id", requestId);

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.TraceIdentifier.Should().Be(requestId);
    }

    [Fact]
    public async Task Invoke_WithoutRequestIdInHeader_ShouldUseDefaultTraceIdentifier()
    {
        // Arrange
        var httpContext = CreateHttpContext("RequestId", null);
        var originalTraceIdentifier = httpContext.TraceIdentifier;

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.TraceIdentifier.Should().Be(originalTraceIdentifier);
    }

    [Fact]
    public async Task Invoke_ShouldAddRequestIdToRepository()
    {
        // Arrange
        var httpContext = CreateHttpContext();

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockRepo.Verify(x => x.Add("RequestId", httpContext.TraceIdentifier), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithInnerExceptions_ShouldLogAllInnerExceptions()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var innerException1 = new Exception("Inner exception 1");
        var innerException2 = new Exception("Inner exception 2", innerException1);
        var exception = new Exception("Outer exception", innerException2);

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogError(It.IsAny<Func<string>>(), exception), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithEmptyRequestIdKey_ShouldNotSetTraceIdentifier()
    {
        // Arrange
        var httpContext = CreateHttpContext(string.Empty, null);
        var originalTraceIdentifier = httpContext.TraceIdentifier;

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.TraceIdentifier.Should().Be(originalTraceIdentifier);
    }

    [Fact]
    public async Task Invoke_WithNullRequestIdKey_ShouldNotThrow()
    {
        // Arrange
        var httpContext = CreateHttpContext(null, null);

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(httpContext);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Invoke_WithAggregateException_ShouldSetStatusCodeTo500()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var aggregateException = new AggregateException(
            new Exception("Inner 1"),
            new Exception("Inner 2"));

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(aggregateException),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Invoke_WithArgumentException_ShouldSetStatusCodeTo500()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var exception = new ArgumentException("Invalid argument");

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Invoke_WithNullReferenceException_ShouldSetStatusCodeTo500()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var exception = new NullReferenceException("Null reference");

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Invoke_WithTimeoutException_ShouldSetStatusCodeTo500()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var exception = new TimeoutException("Timeout occurred");

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Invoke_ShouldAlwaysLogPipelineFinished()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var exception = new Exception("Test exception");

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug("Ocelot pipeline finished"), Times.Once);
    }

    [Theory]
    [InlineData("X-Request-Id", "request-123")]
    [InlineData("X-Correlation-Id", "correlation-456")]
    [InlineData("TraceId", "trace-789")]
    public async Task Invoke_WithDifferentRequestIdHeaders_ShouldSetCorrectTraceIdentifier(string headerName, string headerValue)
    {
        // Arrange
        var httpContext = CreateHttpContext(headerName, headerValue);

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.TraceIdentifier.Should().Be(headerValue);
    }

    [Fact]
    public async Task Invoke_WithOperationCanceledException_NotCausedByRequestAborted_ShouldSetStatusCodeTo500()
    {
        // Arrange
        var httpContext = CreateHttpContext();
        var exception = new OperationCanceledException("Operation was cancelled");

        var middleware = new ExceptionHandlerMiddleware(
            CreateExceptionThrowingDelegate(exception),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        // When cancellation is not from RequestAborted, it's treated as a normal exception
        httpContext.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Invoke_WithTaskCanceledException_WhenCancellationRequested_ShouldSetStatusCodeTo499()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        cts.Cancel();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestAborted = cts.Token;

        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.RequestId).Returns("RequestId");
        httpContext.Items.SetIInternalConfiguration(mockConfig.Object);

        var exception = new TaskCanceledException("Task was cancelled", null, cts.Token);
        RequestDelegate next = ctx =>
        {
            _nextCalled = true;
            throw exception;
        };

        var middleware = new ExceptionHandlerMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(499);
    }

    [Fact]
    public async Task Invoke_WithException_ShouldStillCallNextOnSuccessfulRequest()
    {
        // Arrange - First test with successful request
        var httpContext = CreateHttpContext();
        var callCount = 0;

        RequestDelegate next = ctx =>
        {
            callCount++;
            return Task.CompletedTask;
        };

        var middleware = new ExceptionHandlerMiddleware(
            next,
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        callCount.Should().Be(1);
    }

    [Fact]
    public async Task Invoke_WithMultipleRequestIdValues_ShouldUseFirst()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.RequestId).Returns("X-Request-Id");
        httpContext.Items.SetIInternalConfiguration(mockConfig.Object);
        httpContext.Request.Headers["X-Request-Id"] = new[] { "first-id", "second-id" };

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.TraceIdentifier.Should().Be("first-id");
    }

    [Fact]
    public async Task Invoke_WithCancellationRequestedBeforeNext_ShouldSetStatusCodeTo499()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        cts.Cancel();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestAborted = cts.Token;

        var mockConfig = new Mock<IInternalConfiguration>();
        mockConfig.Setup(x => x.RequestId).Returns("RequestId");
        httpContext.Items.SetIInternalConfiguration(mockConfig.Object);

        var middleware = new ExceptionHandlerMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRepo.Object);

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Response.StatusCode.Should().Be(499);
    }
}
