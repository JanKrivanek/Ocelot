using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Creator;
using Ocelot.Request.Mapper;
using Ocelot.Request.Middleware;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Request.Middleware;

/// <summary>
/// Tests for <see cref="DownstreamRequestInitialiserMiddleware"/>.
/// </summary>
public class DownstreamRequestInitialiserMiddlewareTests
{
    private readonly Mock<IRequestMapper> _mockRequestMapper;
    private readonly Mock<IDownstreamRequestCreator> _mockCreator;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public DownstreamRequestInitialiserMiddlewareTests()
    {
        _mockRequestMapper = new Mock<IRequestMapper>();
        _mockCreator = new Mock<IDownstreamRequestCreator>();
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
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenRequestMapperReturnsMessage()
    {
        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");

        _mockRequestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
    }

    private void GivenRequestMapperThrowsException(Exception exception)
    {
        _mockRequestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Throws(exception);
    }

    private void GivenCreatorReturnsDownstreamRequest()
    {
        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _mockCreator
            .Setup(x => x.Create(It.IsAny<HttpRequestMessage>()))
            .Returns(downstreamRequest);
    }

    [Fact]
    public async Task Invoke_ShouldCallRequestMapperWithHttpRequestAndDownstreamRoute()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperReturnsMessage();
        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestMapper.Verify(
            x => x.Map(_httpContext.Request, It.IsAny<DownstreamRoute>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldCallCreatorWithMappedRequestMessage()
    {
        // Arrange
        GivenADownstreamRoute();

        var expectedMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");
        _mockRequestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(expectedMessage);

        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockCreator.Verify(
            x => x.Create(expectedMessage),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldSetDownstreamRequestOnHttpContext()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperReturnsMessage();

        var expectedRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");
        var expectedDownstreamRequest = new DownstreamRequest(expectedRequestMessage);

        _mockCreator
            .Setup(x => x.Create(It.IsAny<HttpRequestMessage>()))
            .Returns(expectedDownstreamRequest);

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var downstreamRequest = _httpContext.Items.DownstreamRequest();
        downstreamRequest.Should().NotBeNull();
    }

    [Fact]
    public async Task Invoke_ShouldCallNextDelegate()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperReturnsMessage();
        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenRequestMapperThrowsException_ShouldSetError()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperThrowsException(new InvalidOperationException("Mapping failed"));

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Code.Should().Be(OcelotErrorCode.UnmappableRequestError);
    }

    [Fact]
    public async Task Invoke_WhenRequestMapperThrowsException_ShouldNotCallNext()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperThrowsException(new InvalidOperationException("Mapping failed"));

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WhenRequestMapperThrowsException_ShouldNotCallCreator()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperThrowsException(new InvalidOperationException("Mapping failed"));

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockCreator.Verify(
            x => x.Create(It.IsAny<HttpRequestMessage>()),
            Times.Never);
    }

    [Fact]
    public void Constructor_ShouldInitializeMiddleware()
    {
        // Act
        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("DownstreamRequestInitialiserMiddleware");
    }

    [Fact]
    public async Task Invoke_WithDifferentHttpMethods_ShouldMapCorrectly()
    {
        // Test various HTTP methods
        var httpMethods = new[] { "GET", "POST", "PUT", "DELETE", "PATCH", "OPTIONS", "HEAD" };

        foreach (var method in httpMethods)
        {
            // Arrange
            _httpContext = new DefaultHttpContext();
            _httpContext.Request.Method = method;
            _nextCalled = false;

            GivenADownstreamRoute();
            GivenRequestMapperReturnsMessage();
            GivenCreatorReturnsDownstreamRequest();

            var middleware = new DownstreamRequestInitialiserMiddleware(
                CreateNextDelegate(),
                _mockLoggerFactory.Object,
                _mockRequestMapper.Object,
                _mockCreator.Object);

            // Act
            await middleware.Invoke(_httpContext);

            // Assert
            _mockRequestMapper.Verify(
                x => x.Map(It.Is<HttpRequest>(r => r.Method == method), It.IsAny<DownstreamRoute>()),
                Times.Once);

            // Reset mocks for next iteration
            _mockRequestMapper.Invocations.Clear();
            _mockCreator.Invocations.Clear();
        }
    }

    [Fact]
    public async Task Invoke_WhenNullExceptionThrown_ShouldSetError()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperThrowsException(new NullReferenceException("Null reference"));

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Should().BeOfType<UnmappableRequestError>();
    }

    [Fact]
    public async Task Invoke_WhenArgumentExceptionThrown_ShouldSetError()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperThrowsException(new ArgumentException("Invalid argument"));

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Code.Should().Be(OcelotErrorCode.UnmappableRequestError);
    }

    [Fact]
    public async Task Invoke_ErrorShouldContainExceptionDetails()
    {
        // Arrange
        GivenADownstreamRoute();
        var expectedException = new InvalidOperationException("Detailed error message for testing");
        GivenRequestMapperThrowsException(expectedException);

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var errors = _httpContext.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Message.Should().Contain("Detailed error message for testing");
    }

    [Fact]
    public async Task Invoke_ShouldPassCorrectDownstreamRouteToMapper()
    {
        // Arrange
        var expectedDownstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/specific")
            .WithDownstreamScheme("https")
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(expectedDownstreamRoute);
        GivenRequestMapperReturnsMessage();
        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestMapper.Verify(
            x => x.Map(
                It.IsAny<HttpRequest>(),
                It.Is<DownstreamRoute>(r =>
                    r.DownstreamPathTemplate.Value == "/api/specific" &&
                    r.DownstreamScheme == "https")),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenSuccessful_ShouldNotSetAnyErrors()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenRequestMapperReturnsMessage();
        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _httpContext.Items.Errors().Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_WithRequestBody_ShouldMapRequestWithBody()
    {
        // Arrange
        GivenADownstreamRoute();
        _httpContext.Request.Method = HttpMethods.Post;
        _httpContext.Request.ContentType = "application/json";
        _httpContext.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("{\"test\":\"data\"}"));

        GivenRequestMapperReturnsMessage();
        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestMapper.Verify(
            x => x.Map(_httpContext.Request, It.IsAny<DownstreamRoute>()),
            Times.Once);
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WithQueryString_ShouldMapRequestWithQueryString()
    {
        // Arrange
        GivenADownstreamRoute();
        _httpContext.Request.QueryString = new QueryString("?param1=value1&param2=value2");

        GivenRequestMapperReturnsMessage();
        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestMapper.Verify(
            x => x.Map(
                It.Is<HttpRequest>(r => r.QueryString.HasValue),
                It.IsAny<DownstreamRoute>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithHeaders_ShouldMapRequestWithHeaders()
    {
        // Arrange
        GivenADownstreamRoute();
        _httpContext.Request.Headers["X-Custom-Header"] = "CustomValue";
        _httpContext.Request.Headers["Authorization"] = "Bearer token123";

        GivenRequestMapperReturnsMessage();
        GivenCreatorReturnsDownstreamRequest();

        var middleware = new DownstreamRequestInitialiserMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockRequestMapper.Object,
            _mockCreator.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockRequestMapper.Verify(
            x => x.Map(
                It.Is<HttpRequest>(r =>
                    r.Headers.ContainsKey("X-Custom-Header") &&
                    r.Headers.ContainsKey("Authorization")),
                It.IsAny<DownstreamRoute>()),
            Times.Once);
    }
}
