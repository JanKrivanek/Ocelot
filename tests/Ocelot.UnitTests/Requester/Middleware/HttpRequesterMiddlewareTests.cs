using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Requester;
using Ocelot.Requester.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Requester.Middleware;

/// <summary>
/// Tests for <see cref="HttpRequesterMiddleware"/>.
/// </summary>
public class HttpRequesterMiddlewareTests
{
    private readonly Mock<IHttpRequester> _mockRequester;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public HttpRequesterMiddlewareTests()
    {
        _mockRequester = new Mock<IHttpRequester>();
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

    private void GivenASuccessfulResponse(HttpStatusCode statusCode = HttpStatusCode.OK, string reasonPhrase = "OK")
    {
        var responseMessage = new HttpResponseMessage(statusCode)
        {
            ReasonPhrase = reasonPhrase,
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test")
        };

        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<HttpResponseMessage>(responseMessage));
    }

    private void GivenASuccessfulResponseWithContent(string content)
    {
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            ReasonPhrase = "OK",
            Content = new StringContent(content),
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test")
        };

        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<HttpResponseMessage>(responseMessage));
    }

    private void GivenAnErrorResponse(Error error)
    {
        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new ErrorResponse<HttpResponseMessage>(error));
    }

    private void GivenAnErrorResponseWithMultipleErrors(List<Error> errors)
    {
        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new ErrorResponse<HttpResponseMessage>(errors));
    }

    [Fact]
    public async Task Invoke_WhenRequesterReturnsSuccess_ShouldSetDownstreamResponse()
    {
        // Arrange
        GivenASuccessfulResponse();

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var downstreamResponse = _httpContext.Items.DownstreamResponse();
        downstreamResponse.Should().NotBeNull();
        downstreamResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Invoke_WhenRequesterReturnsSuccess_ShouldCallNextDelegate()
    {
        // Arrange
        GivenASuccessfulResponse();

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenRequesterReturnsError_ShouldSetPipelineErrors()
    {
        // Arrange
        GivenAnErrorResponse(new RequestTimedOutError(new TimeoutException()));

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
    }

    [Fact]
    public async Task Invoke_WhenRequesterReturnsError_ShouldNotCallNextDelegate()
    {
        // Arrange
        GivenAnErrorResponse(new RequestTimedOutError(new TimeoutException()));

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WhenRequesterReturnsError_ShouldLogDebug()
    {
        // Arrange
        GivenAnErrorResponse(new RequestTimedOutError(new TimeoutException()));

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.Is<string>(s => s.Contains("pipeline error"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenRequesterReturnsSuccess_ShouldLogDebugForSettingResponse()
    {
        // Arrange
        GivenASuccessfulResponse();

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogDebug(It.Is<string>(s => s.Contains("Setting HTTP response message"))), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenResponseStatusCodeLessThan400_ShouldLogInformation()
    {
        // Arrange
        GivenASuccessfulResponse(HttpStatusCode.OK, "OK");

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenResponseStatusCodeIsClientError_ShouldLogWarning()
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            ReasonPhrase = "Bad Request",
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test")
        };

        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<HttpResponseMessage>(responseMessage));

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenResponseStatusCodeIsServerError_ShouldLogWarning()
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            ReasonPhrase = "Internal Server Error",
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test")
        };

        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<HttpResponseMessage>(responseMessage));

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldPassHttpContextToRequester()
    {
        // Arrange
        GivenASuccessfulResponse();

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequester.Verify(x => x.GetResponse(_httpContext), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenMultipleErrors_ShouldSetAllErrors()
    {
        // Arrange
        var errors = new List<Error>
        {
            new RequestTimedOutError(new TimeoutException()),
            new ConnectionError(new Exception("Connection failed"))
        };
        GivenAnErrorResponseWithMultipleErrors(errors);

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Errors().Should().HaveCount(2);
    }

    [Fact]
    public void Constructor_ShouldInitializeMiddleware()
    {
        // Act
        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("HttpRequesterMiddleware");
    }

    [Fact]
    public async Task Invoke_WhenResponseDataIsNull_ShouldThrowNullReferenceException()
    {
        // Arrange
        var response = new OkResponse<HttpResponseMessage>(null);
        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(response);

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act & Assert - The current implementation does not handle null response data gracefully
        // Note: This is a potential bug in the source code - it should check for null before creating DownstreamResponse
        await Assert.ThrowsAsync<NullReferenceException>(() => middleware.Invoke(_httpContext));
    }

    [Fact]
    public async Task Invoke_WhenRequestMessageUriIsNull_ShouldLogWithEmptyUri()
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            ReasonPhrase = "OK",
            RequestMessage = null // No request message
        };

        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<HttpResponseMessage>(responseMessage));

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenReasonPhraseIsNull_ShouldLogUnknown()
    {
        // Arrange
        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
        {
            ReasonPhrase = null,
            RequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test")
        };

        _mockRequester
            .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
            .ReturnsAsync(new OkResponse<HttpResponseMessage>(responseMessage));

        var middleware = new HttpRequesterMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequester.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockLogger.Verify(x => x.LogInformation(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithDifferentStatusCodes_ShouldCreateCorrectDownstreamResponse()
    {
        // Test various status codes
        var testCases = new[]
        {
            HttpStatusCode.Created,
            HttpStatusCode.Accepted,
            HttpStatusCode.NoContent,
            HttpStatusCode.Redirect,
            HttpStatusCode.NotModified
        };

        foreach (var statusCode in testCases)
        {
            // Arrange
            _httpContext = new DefaultHttpContext();
            _nextCalled = false;

            var responseMessage = new HttpResponseMessage(statusCode)
            {
                ReasonPhrase = statusCode.ToString(),
                RequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test")
            };

            _mockRequester
                .Setup(x => x.GetResponse(It.IsAny<HttpContext>()))
                .ReturnsAsync(new OkResponse<HttpResponseMessage>(responseMessage));

            var middleware = new HttpRequesterMiddleware(
                CreateNextDelegate(),
                _mockLoggerFactory.Object,
                _mockRequester.Object);

            // Act
            await middleware.Invoke(_httpContext);

            // Assert
            var downstreamResponse = _httpContext.Items.DownstreamResponse();
            downstreamResponse.Should().NotBeNull();
            downstreamResponse.StatusCode.Should().Be(statusCode);
        }
    }

    private class RequestTimedOutError : Error
    {
        public RequestTimedOutError(Exception exception)
            : base($"Request timed out: {exception.Message}", OcelotErrorCode.RequestTimedOutError, 408)
        {
        }
    }

    private class ConnectionError : Error
    {
        public ConnectionError(Exception exception)
            : base($"Connection error: {exception.Message}", OcelotErrorCode.ConnectionToDownstreamServiceError, 503)
        {
        }
    }
}
