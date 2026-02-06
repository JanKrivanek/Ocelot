using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Request.Creator;
using Ocelot.Request.Mapper;
using Ocelot.Request.Middleware;
using Xunit;

namespace Ocelot.UnitTests.Request.Middleware;

public class DownstreamRequestInitialiserMiddlewareTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IRequestMapper> _requestMapper;
    private readonly Mock<IDownstreamRequestCreator> _creator;
    private readonly Mock<RequestDelegate> _next;
    private bool _nextCalled;

    public DownstreamRequestInitialiserMiddlewareTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _requestMapper = new Mock<IRequestMapper>();
        _creator = new Mock<IDownstreamRequestCreator>();
        _next = new Mock<RequestDelegate>();
        _nextCalled = false;

        _loggerFactory
            .Setup(x => x.CreateLogger<DownstreamRequestInitialiserMiddleware>())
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
        // Arrange & Act
        var middleware = new DownstreamRequestInitialiserMiddleware(
            _next.Object,
            _loggerFactory.Object,
            _requestMapper.Object,
            _creator.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().Be(_logger.Object);
        middleware.MiddlewareName.Should().Be(nameof(DownstreamRequestInitialiserMiddleware));
    }

    [Fact]
    public void Constructor_WithNullLoggerFactory_ShouldThrowNullReferenceException()
    {
        // Arrange & Act
        var act = () => new DownstreamRequestInitialiserMiddleware(
            _next.Object,
            null,
            _requestMapper.Object,
            _creator.Object);

        // Assert
        act.Should().Throw<NullReferenceException>();
    }

    [Fact]
    public void Constructor_WithNullRequestMapper_ShouldNotThrow()
    {
        // Arrange & Act - constructor doesn't validate null
        var middleware = new DownstreamRequestInitialiserMiddleware(
            _next.Object,
            _loggerFactory.Object,
            null,
            _creator.Object);

        // Assert
        middleware.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullCreator_ShouldNotThrow()
    {
        // Arrange & Act - constructor doesn't validate null
        var middleware = new DownstreamRequestInitialiserMiddleware(
            _next.Object,
            _loggerFactory.Object,
            _requestMapper.Object,
            null);

        // Assert
        middleware.Should().NotBeNull();
    }

    #endregion

    #region Invoke Tests - Happy Path

    [Fact]
    public async Task Invoke_WithValidRequest_ShouldMapAndCreateDownstreamRequest()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
        _requestMapper.Verify(x => x.Map(context.Request, route), Times.Once);
        _creator.Verify(x => x.Create(httpRequestMessage), Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldUpsertDownstreamRequestInContext()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        var savedRequest = context.Items.DownstreamRequest();
        savedRequest.Should().NotBeNull();
        savedRequest.Should().BeSameAs(downstreamRequest);
    }

    [Fact]
    public async Task Invoke_ShouldCallNextMiddleware()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_ShouldPassCorrectRouteToMapper()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/specific")
            .WithDownstreamScheme("https")
            .Build();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        DownstreamRoute capturedRoute = null;
        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Callback<HttpRequest, DownstreamRoute>((req, r) => capturedRoute = r)
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        capturedRoute.Should().NotBeNull();
        capturedRoute.Should().BeSameAs(route);
        capturedRoute.DownstreamPathTemplate.Value.Should().Be("/api/specific");
        capturedRoute.DownstreamScheme.Should().Be("https");
    }

    #endregion

    #region Invoke Tests - Error Handling

    [Fact]
    public async Task Invoke_WhenMapperThrowsException_ShouldSetErrorInContext()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var exception = new InvalidOperationException("Mapping failed");
        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Throws(exception);

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeFalse();
        var errors = context.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Should().BeOfType<UnmappableRequestError>();
    }

    [Fact]
    public async Task Invoke_WhenMapperThrowsException_ShouldNotCallNext()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Throws(new Exception("Generic error"));

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeFalse();
        _creator.Verify(x => x.Create(It.IsAny<HttpRequestMessage>()), Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenMapperThrowsException_ShouldReturnImmediately()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var exception = new ArgumentNullException("request");
        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Throws(exception);

        // Act
        await middleware.Invoke(context);

        // Assert
        // Should return without throwing
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Invoke_WhenMapperThrowsDifferentExceptionTypes_ShouldWrapInUnmappableRequestError()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Throws(new FormatException("Invalid format"));

        // Act
        await middleware.Invoke(context);

        // Assert
        var errors = context.Items.Errors();
        errors.Should().ContainSingle();
        errors[0].Should().BeOfType<UnmappableRequestError>();
        errors[0].Message.Should().Contain("Invalid format");
    }

    #endregion

    #region Invoke Tests - HTTP Methods

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public async Task Invoke_WithDifferentHttpMethods_ShouldProcessCorrectly(string method)
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        context.Request.Method = method;
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(new HttpMethod(method), "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    #endregion

    #region Invoke Tests - Request Properties

    [Fact]
    public async Task Invoke_ShouldPassHttpRequestToMapper()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        context.Request.Path = "/api/test";
        context.Request.QueryString = new QueryString("?param=value");
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        HttpRequest capturedRequest = null;
        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Callback<HttpRequest, DownstreamRoute>((req, r) => capturedRequest = req)
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        capturedRequest.Should().NotBeNull();
        capturedRequest.Path.Value.Should().Be("/api/test");
        capturedRequest.QueryString.Value.Should().Be("?param=value");
    }

    [Fact]
    public async Task Invoke_ShouldPassCreatedMessageToCreator()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api/test")
        {
            Content = new StringContent("test body")
        };
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        HttpRequestMessage capturedMessage = null;
        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(It.IsAny<HttpRequestMessage>()))
            .Callback<HttpRequestMessage>(msg => capturedMessage = msg)
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        capturedMessage.Should().NotBeNull();
        capturedMessage.Should().BeSameAs(httpRequestMessage);
    }

    #endregion

    #region Invoke Tests - Context Items

    [Fact]
    public async Task Invoke_WhenDownstreamRouteAlreadyInContext_ShouldUseIt()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var existingRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/existing/path")
            .WithDownstreamScheme("http")
            .Build();
        context.Items.UpsertDownstreamRoute(existingRoute);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), existingRoute))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        _requestMapper.Verify(x => x.Map(It.IsAny<HttpRequest>(), existingRoute), Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldUpdateContextWithNewDownstreamRequest()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        // Set an existing downstream request
        var existingRequest = new DownstreamRequest(new HttpRequestMessage(HttpMethod.Get, "http://old.url/"));
        context.Items.UpsertDownstreamRequest(existingRequest);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://new.url/api/test");
        var newDownstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(newDownstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        var currentRequest = context.Items.DownstreamRequest();
        currentRequest.Should().BeSameAs(newDownstreamRequest);
        currentRequest.Should().NotBeSameAs(existingRequest);
    }

    #endregion

    #region Integration-like Tests

    [Fact]
    public async Task Invoke_FullFlow_ShouldMapCreateAndContinue()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/products";
        context.Request.QueryString = new QueryString("?category=electronics");
        context.Request.Headers["Content-Type"] = "application/json";
        
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/downstream/products")
            .WithDownstreamScheme("https")
            .Build();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, "https://downstream:5001/downstream/products?category=electronics");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(context.Request, route))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);

        // Act
        await middleware.Invoke(context);

        // Assert
        _nextCalled.Should().BeTrue();
        var resultRequest = context.Items.DownstreamRequest();
        resultRequest.Should().NotBeNull();
        resultRequest.Method.Should().Be("POST");
        resultRequest.Scheme.Should().Be("https");
    }

    [Fact]
    public async Task Invoke_WhenNextMiddlewareThrows_ShouldPropagateException()
    {
        // Arrange
        var middleware = CreateMiddleware();
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();
        context.Items.UpsertDownstreamRoute(route);

        var httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var downstreamRequest = new DownstreamRequest(httpRequestMessage);

        _requestMapper
            .Setup(x => x.Map(It.IsAny<HttpRequest>(), It.IsAny<DownstreamRoute>()))
            .Returns(httpRequestMessage);
        _creator
            .Setup(x => x.Create(httpRequestMessage))
            .Returns(downstreamRequest);
        _next
            .Setup(x => x.Invoke(It.IsAny<HttpContext>()))
            .ThrowsAsync(new InvalidOperationException("Next middleware failed"));

        // Act
        var act = async () => await middleware.Invoke(context);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Next middleware failed");
    }

    #endregion

    #region Helper Methods

    private DownstreamRequestInitialiserMiddleware CreateMiddleware()
    {
        return new DownstreamRequestInitialiserMiddleware(
            _next.Object,
            _loggerFactory.Object,
            _requestMapper.Object,
            _creator.Object);
    }

    private static HttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost", 5000);
        context.Request.Path = "/api/test";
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
