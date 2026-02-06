using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Errors;
using Ocelot.Headers;
using Ocelot.Headers.Middleware;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Headers.Middleware;

/// <summary>
/// Tests for <see cref="HttpHeadersTransformationMiddleware"/>.
/// </summary>
public class HttpHeadersTransformationMiddlewareTests
{
    private readonly Mock<IHttpContextRequestHeaderReplacer> _mockPreReplacer;
    private readonly Mock<IHttpResponseHeaderReplacer> _mockPostReplacer;
    private readonly Mock<IAddHeadersToResponse> _mockAddHeadersToResponse;
    private readonly Mock<IAddHeadersToRequest> _mockAddHeadersToRequest;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public HttpHeadersTransformationMiddlewareTests()
    {
        _mockPreReplacer = new Mock<IHttpContextRequestHeaderReplacer>();
        _mockPostReplacer = new Mock<IHttpResponseHeaderReplacer>();
        _mockAddHeadersToResponse = new Mock<IAddHeadersToResponse>();
        _mockAddHeadersToRequest = new Mock<IAddHeadersToRequest>();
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
        List<HeaderFindAndReplace> upstreamHeadersFindAndReplace = null,
        List<HeaderFindAndReplace> downstreamHeadersFindAndReplace = null,
        List<AddHeader> addHeadersToDownstream = null,
        List<AddHeader> addHeadersToUpstream = null)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithUpstreamHeaderFindAndReplace(upstreamHeadersFindAndReplace ?? new List<HeaderFindAndReplace>())
            .WithDownstreamHeaderFindAndReplace(downstreamHeadersFindAndReplace ?? new List<HeaderFindAndReplace>())
            .WithAddHeadersToDownstream(addHeadersToDownstream ?? new List<AddHeader>())
            .WithAddHeadersToUpstream(addHeadersToUpstream ?? new List<AddHeader>())
            .Build();

        _httpContext.Items.UpsertDownstreamRoute(downstreamRoute);
    }

    private void GivenADownstreamResponse()
    {
        var response = new DownstreamResponse(
            new StringContent("test"),
            System.Net.HttpStatusCode.OK,
            new List<Header>(),
            "OK");
        _httpContext.Items.UpsertDownstreamResponse(response);
    }

    private void GivenNoErrors()
    {
        // Default state - no errors
    }

    private void GivenErrors()
    {
        var error = new FakeError("Test error");
        _httpContext.Items.SetError(error);
    }

    [Fact]
    public async Task Invoke_ShouldCallPreReplacerWithUpstreamHeadersFindAndReplace()
    {
        // Arrange
        var upstreamFAndRs = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("X-Custom-Header", "find", "replace", 0)
        };
        GivenADownstreamRoute(upstreamHeadersFindAndReplace: upstreamFAndRs);
        GivenADownstreamResponse();
        GivenNoErrors();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockPreReplacer.Verify(
            x => x.Replace(_httpContext, It.Is<List<HeaderFindAndReplace>>(l => l.Count == 1)),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldCallAddHeadersToRequestWithUpstreamHeaders()
    {
        // Arrange
        var addHeaders = new List<AddHeader>
        {
            new AddHeader("X-Added-Header", "value")
        };
        GivenADownstreamRoute(addHeadersToUpstream: addHeaders);
        GivenADownstreamResponse();
        GivenNoErrors();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockAddHeadersToRequest.Verify(
            x => x.SetHeadersOnDownstreamRequest(It.Is<IEnumerable<AddHeader>>(h => h.Count() == 1), _httpContext),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_ShouldCallNext()
    {
        // Arrange
        GivenADownstreamRoute();
        GivenADownstreamResponse();
        GivenNoErrors();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenErrorsExist_ShouldNotCallPostReplacerOrAddHeaders()
    {
        // Arrange
        GivenADownstreamRoute(
            downstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>
            {
                new HeaderFindAndReplace("Header", "find", "replace", 0)
            },
            addHeadersToDownstream: new List<AddHeader>
            {
                new AddHeader("Header", "value")
            });

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        // Add error during next delegate
        var middleware = new HttpHeadersTransformationMiddleware(
            context =>
            {
                _nextCalled = true;
                context.Items.SetError(new FakeError("Error"));
                return Task.CompletedTask;
            },
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
        _mockPostReplacer.Verify(
            x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()),
            Times.Never);
        _mockAddHeadersToResponse.Verify(
            x => x.Add(It.IsAny<List<AddHeader>>(), It.IsAny<DownstreamResponse>()),
            Times.Never);
    }

    [Fact]
    public async Task Invoke_WhenNoErrors_ShouldCallPostReplacerWithDownstreamHeadersFindAndReplace()
    {
        // Arrange
        var downstreamFAndRs = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("X-Response-Header", "find", "replace", 0)
        };
        GivenADownstreamRoute(downstreamHeadersFindAndReplace: downstreamFAndRs);
        GivenADownstreamResponse();
        GivenNoErrors();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockPostReplacer.Verify(
            x => x.Replace(_httpContext, It.Is<List<HeaderFindAndReplace>>(l => l.Count == 1)),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WhenNoErrors_ShouldCallAddHeadersToResponse()
    {
        // Arrange
        var addHeaders = new List<AddHeader>
        {
            new AddHeader("X-Added-Response-Header", "value")
        };
        GivenADownstreamRoute(addHeadersToDownstream: addHeaders);
        GivenADownstreamResponse();
        GivenNoErrors();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockAddHeadersToResponse.Verify(
            x => x.Add(It.Is<List<AddHeader>>(h => h.Count == 1), It.IsAny<DownstreamResponse>()),
            Times.Once);
    }

    [Fact]
    public void Constructor_ShouldInitializeMiddleware()
    {
        // Act
        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("HttpHeadersTransformationMiddleware");
    }

    [Fact]
    public async Task Invoke_WhenEmptyFindAndReplaceLists_ShouldStillCallReplacers()
    {
        // Arrange
        GivenADownstreamRoute(
            upstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>(),
            downstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>());
        GivenADownstreamResponse();
        GivenNoErrors();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockPreReplacer.Verify(
            x => x.Replace(_httpContext, It.Is<List<HeaderFindAndReplace>>(l => l.Count == 0)),
            Times.Once);
        _mockPostReplacer.Verify(
            x => x.Replace(_httpContext, It.Is<List<HeaderFindAndReplace>>(l => l.Count == 0)),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_WithMultipleHeaderTransformations_ShouldApplyAll()
    {
        // Arrange
        var upstreamFAndRs = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("Header1", "find1", "replace1", 0),
            new HeaderFindAndReplace("Header2", "find2", "replace2", 0)
        };
        var downstreamFAndRs = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("Header3", "find3", "replace3", 0),
            new HeaderFindAndReplace("Header4", "find4", "replace4", 0)
        };
        var addHeadersUpstream = new List<AddHeader>
        {
            new AddHeader("AddedUpstream1", "value1"),
            new AddHeader("AddedUpstream2", "value2")
        };
        var addHeadersDownstream = new List<AddHeader>
        {
            new AddHeader("AddedDownstream1", "value1"),
            new AddHeader("AddedDownstream2", "value2")
        };

        GivenADownstreamRoute(
            upstreamHeadersFindAndReplace: upstreamFAndRs,
            downstreamHeadersFindAndReplace: downstreamFAndRs,
            addHeadersToUpstream: addHeadersUpstream,
            addHeadersToDownstream: addHeadersDownstream);
        GivenADownstreamResponse();
        GivenNoErrors();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockPreReplacer.Verify(
            x => x.Replace(_httpContext, It.Is<List<HeaderFindAndReplace>>(l => l.Count == 2)),
            Times.Once);
        _mockPostReplacer.Verify(
            x => x.Replace(_httpContext, It.Is<List<HeaderFindAndReplace>>(l => l.Count == 2)),
            Times.Once);
        _mockAddHeadersToRequest.Verify(
            x => x.SetHeadersOnDownstreamRequest(It.Is<IEnumerable<AddHeader>>(h => h.Count() == 2), _httpContext),
            Times.Once);
        _mockAddHeadersToResponse.Verify(
            x => x.Add(It.Is<List<AddHeader>>(h => h.Count == 2), It.IsAny<DownstreamResponse>()),
            Times.Once);
    }

    [Fact]
    public async Task Invoke_PreTransformationOccursBeforeNext()
    {
        // Arrange
        GivenADownstreamRoute(
            upstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>
            {
                new HeaderFindAndReplace("Header", "find", "replace", 0)
            });
        GivenADownstreamResponse();
        GivenNoErrors();

        var callOrder = new List<string>();

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Callback(() => callOrder.Add("PreReplacer"))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Callback(() => callOrder.Add("PostReplacer"))
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            context =>
            {
                callOrder.Add("Next");
                return Task.CompletedTask;
            },
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        callOrder.Should().ContainInOrder("PreReplacer", "Next", "PostReplacer");
    }

    [Fact]
    public async Task Invoke_PostTransformationOccursAfterNext()
    {
        // Arrange
        GivenADownstreamRoute(
            downstreamHeadersFindAndReplace: new List<HeaderFindAndReplace>
            {
                new HeaderFindAndReplace("Header", "find", "replace", 0)
            });
        GivenADownstreamResponse();
        GivenNoErrors();

        var postReplacerCalled = false;
        var nextCompleted = false;

        _mockPreReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Returns(new OkResponse());
        _mockPostReplacer
            .Setup(x => x.Replace(It.IsAny<HttpContext>(), It.IsAny<List<HeaderFindAndReplace>>()))
            .Callback(() =>
            {
                postReplacerCalled = true;
                nextCompleted.Should().BeTrue();
            })
            .Returns(new OkResponse());

        var middleware = new HttpHeadersTransformationMiddleware(
            context =>
            {
                nextCompleted = true;
                return Task.CompletedTask;
            },
            _mockLoggerFactory.Object,
            _mockPreReplacer.Object,
            _mockPostReplacer.Object,
            _mockAddHeadersToResponse.Object,
            _mockAddHeadersToRequest.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        postReplacerCalled.Should().BeTrue();
    }

    private class FakeError : Error
    {
        public FakeError(string message)
            : base(message, OcelotErrorCode.UnknownError, 500)
        {
        }
    }
}
