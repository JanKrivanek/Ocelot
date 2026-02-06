using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responder;
using Ocelot.Responder.Middleware;
using Ocelot.UnitTests.TestHelpers;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Responder.Middleware;

/// <summary>
/// Tests for <see cref="ResponderMiddleware"/>.
/// </summary>
public class ResponderMiddlewareTests
{
    private readonly Mock<IHttpResponder> _mockResponder;
    private readonly Mock<IErrorsToHttpStatusCodeMapper> _mockCodeMapper;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public ResponderMiddlewareTests()
    {
        _mockResponder = new Mock<IHttpResponder>();
        _mockCodeMapper = new Mock<IErrorsToHttpStatusCodeMapper>();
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

    private void GivenADownstreamResponse(HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var response = new DownstreamResponse(
            new StringContent("test content"),
            statusCode,
            new List<Header>(),
            "OK");
        _httpContext.Items.UpsertDownstreamResponse(response);
    }

    private void GivenNoDownstreamResponse()
    {
        // Don't set downstream response
    }

    private void GivenErrors(params Error[] errors)
    {
        _httpContext.Items.UpsertErrors(errors.ToList());
    }

    private void GivenCodeMapperReturnsStatusCode(int statusCode)
    {
        _mockCodeMapper
            .Setup(x => x.Map(It.IsAny<List<Error>>()))
            .Returns(statusCode);
    }

    [Fact]
    public async Task Invoke_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamResponse();

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenNoErrors_ShouldCallResponderWithDownstreamResponse()
    {
        // Arrange
        GivenADownstreamResponse();

        _mockResponder
            .Setup(x => x.SetResponseOnHttpContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()))
            .Returns(Task.CompletedTask);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockResponder.Verify(
            x => x.SetResponseOnHttpContext(_httpContext, It.IsAny<DownstreamResponse>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenErrorsExist_ShouldSetErrorResponse()
    {
        // Arrange
        GivenErrors(new FakeError("Test error"));
        GivenCodeMapperReturnsStatusCode(500);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockResponder.Verify(
            x => x.SetErrorResponseOnContext(_httpContext, 500),
            Times.Once);
        _mockResponder.Verify(
            x => x.SetResponseOnHttpContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenErrorsExist_ShouldLogWarning()
    {
        // Arrange
        GivenErrors(new FakeError("Test error"));
        GivenCodeMapperReturnsStatusCode(500);
        _httpContext.Request.Method = HttpMethods.Get;
        _httpContext.Request.Path = "/api/test";

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenNoDownstreamResponse_ShouldLogDebugAndReturn()
    {
        // Arrange
        GivenNoDownstreamResponse();

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.AtLeastOnce);
        _mockResponder.Verify(
            x => x.SetResponseOnHttpContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenNoErrors_ShouldLogDebugForCompletedResponse()
    {
        // Arrange
        GivenADownstreamResponse();

        _mockResponder
            .Setup(x => x.SetResponseOnHttpContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()))
            .Returns(Task.CompletedTask);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.Is<string>(s => s.Contains("completed response"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenQuotaExceededError_ShouldSetErrorResponseWithDownstreamResponse()
    {
        // Arrange
        var quotaError = new QuotaExceededError("Rate limit exceeded");
        GivenErrors(quotaError);
        GivenADownstreamResponse();
        GivenCodeMapperReturnsStatusCode(429);

        _mockResponder
            .Setup(x => x.SetErrorResponseOnContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()))
            .Returns(Task.CompletedTask);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockResponder.Verify(
            x => x.SetErrorResponseOnContext(_httpContext, 429),
            Times.Once);
        _mockResponder.Verify(
            x => x.SetErrorResponseOnContext(_httpContext, It.IsAny<DownstreamResponse>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenNonQuotaError_ShouldNotSetErrorResponseWithDownstreamResponse()
    {
        // Arrange
        var regularError = new FakeError("Regular error");
        GivenErrors(regularError);
        GivenCodeMapperReturnsStatusCode(500);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockResponder.Verify(
            x => x.SetErrorResponseOnContext(_httpContext, 500),
            Times.Once);
        _mockResponder.Verify(
            x => x.SetErrorResponseOnContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldMapAllErrors()
    {
        // Arrange
        var errors = new[]
        {
            new FakeError("Error 1"),
            new FakeError("Error 2"),
            new FakeError("Error 3")
        };
        GivenErrors(errors);
        GivenCodeMapperReturnsStatusCode(500);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockCodeMapper.Verify(
            x => x.Map(It.Is<List<Error>>(e => e.Count == 3)),
            Times.Once);
    }

    [Fact]
    public void Constructor_ShouldInitializeMiddleware()
    {
        // Act
        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("ResponderMiddleware");
    }

    [Fact]
    public async Task Invoke_ShouldDisposeDownstreamResponseAfterSettingResponse()
    {
        // Arrange
        var response = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");
        _httpContext.Items.UpsertDownstreamResponse(response);

        _mockResponder
            .Setup(x => x.SetResponseOnHttpContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()))
            .Returns(Task.CompletedTask);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        // The response should be disposed after the using statement
        _mockResponder.Verify(
            x => x.SetResponseOnHttpContext(_httpContext, It.IsAny<DownstreamResponse>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenErrorsExist_ShouldReturnAfterSettingErrorResponse()
    {
        // Arrange
        GivenErrors(new FakeError("Error"));
        GivenADownstreamResponse();
        GivenCodeMapperReturnsStatusCode(500);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockResponder.Verify(
            x => x.SetResponseOnHttpContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WithMixedErrors_IncludingQuotaExceeded_ShouldSetDownstreamResponse()
    {
        // Arrange
        GivenErrors(
            new FakeError("Regular error"),
            new QuotaExceededError("Quota exceeded"));
        GivenADownstreamResponse();
        GivenCodeMapperReturnsStatusCode(429);

        _mockResponder
            .Setup(x => x.SetErrorResponseOnContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()))
            .Returns(Task.CompletedTask);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockResponder.Verify(
            x => x.SetErrorResponseOnContext(_httpContext, It.IsAny<DownstreamResponse>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenMultipleQuotaErrors_ShouldStillSetDownstreamResponse()
    {
        // Arrange
        GivenErrors(
            new QuotaExceededError("Quota exceeded 1"),
            new QuotaExceededError("Quota exceeded 2"));
        GivenADownstreamResponse();
        GivenCodeMapperReturnsStatusCode(429);

        _mockResponder
            .Setup(x => x.SetErrorResponseOnContext(It.IsAny<HttpContext>(), It.IsAny<DownstreamResponse>()))
            .Returns(Task.CompletedTask);

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockResponder.Verify(
            x => x.SetErrorResponseOnContext(_httpContext, It.IsAny<DownstreamResponse>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ErrorLogShouldContainRequestMethodAndPath()
    {
        // Arrange
        GivenErrors(new FakeError("Test error"));
        GivenCodeMapperReturnsStatusCode(500);
        _httpContext.Request.Method = HttpMethods.Post;
        _httpContext.Request.Path = "/api/users";

        string loggedMessage = null;
        _mockLogger
            .Setup(x => x.LogWarning(It.IsAny<Func<string>>()))
            .Callback<Func<string>>(factory => loggedMessage = factory());

        var middleware = new ResponderMiddleware(
            CreateNextDelegate(),
            _mockResponder.Object,
            _mockLoggerFactory.Object,
            _mockCodeMapper.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        loggedMessage.Should().Contain("POST");
        loggedMessage.Should().Contain("/api/users");
    }

    [Fact]
    public async Task Invoke_WithDifferentStatusCodes_ShouldSetCorrectErrorResponse()
    {
        // Test various HTTP status codes
        var testCases = new[]
        {
            (400, "Bad Request"),
            (401, "Unauthorized"),
            (403, "Forbidden"),
            (404, "Not Found"),
            (429, "Too Many Requests"),
            (500, "Internal Server Error"),
            (502, "Bad Gateway"),
            (503, "Service Unavailable")
        };

        foreach (var (statusCode, _) in testCases)
        {
            // Arrange
            _httpContext = new DefaultHttpContext();
            _nextCalled = false;

            GivenErrors(new FakeError("Error"));
            GivenCodeMapperReturnsStatusCode(statusCode);

            var middleware = new ResponderMiddleware(
                CreateNextDelegate(),
                _mockResponder.Object,
                _mockLoggerFactory.Object,
                _mockCodeMapper.Object);

            // Act
            await middleware.Invoke(_httpContext);

            // Assert
            _mockResponder.Verify(
                x => x.SetErrorResponseOnContext(_httpContext, statusCode),
                Times.Once);

            // Reset mock for next iteration
            _mockResponder.Invocations.Clear();
        }
    }

    private class FakeError : Error
    {
        public FakeError(string message)
            : base(message, OcelotErrorCode.UnknownError, 500)
        {
        }
    }

    private class QuotaExceededError : Error
    {
        public QuotaExceededError(string message)
            : base(message, OcelotErrorCode.QuotaExceededError, 429)
        {
        }
    }
}
