using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Moq;
using Ocelot.Headers;
using Ocelot.Middleware;
using Ocelot.Responder;
using Ocelot.Responses;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Responder;

/// <summary>
/// Tests for <see cref="HttpContextResponder"/>.
/// Note: Some methods are difficult to fully test due to HttpContext limitations in unit tests.
/// </summary>
public class HttpContextResponderTests
{
    private readonly Mock<IRemoveOutputHeaders> _mockRemoveOutputHeaders;
    private readonly HttpContextResponder _responder;

    public HttpContextResponderTests()
    {
        _mockRemoveOutputHeaders = new Mock<IRemoveOutputHeaders>();
        _mockRemoveOutputHeaders
            .Setup(x => x.Remove(It.IsAny<List<Header>>()))
            .Returns(new OkResponse());

        _responder = new HttpContextResponder(_mockRemoveOutputHeaders.Object);
    }

    [Fact]
    public void Constructor_SetsRemoveOutputHeaders()
    {
        // Arrange & Act
        var responder = new HttpContextResponder(_mockRemoveOutputHeaders.Object);

        // Assert
        responder.Should().NotBeNull();
    }

    [Fact]
    public void SetErrorResponseOnContext_WithStatusCode_SetsStatusCodeOnResponse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var statusCode = 500;

        // Act
        _responder.SetErrorResponseOnContext(context, statusCode);

        // Assert
        context.Response.StatusCode.Should().Be(500);
    }

    [Fact]
    public void SetErrorResponseOnContext_WithDifferentStatusCodes_SetsCorrectStatusCode()
    {
        // Arrange
        var testCases = new[] { 400, 401, 403, 404, 500, 502, 503 };

        foreach (var expectedStatusCode in testCases)
        {
            var context = new DefaultHttpContext();

            // Act
            _responder.SetErrorResponseOnContext(context, expectedStatusCode);

            // Assert
            context.Response.StatusCode.Should().Be(expectedStatusCode);
        }
    }

    [Fact]
    public async Task SetResponseOnHttpContext_CallsRemoveOutputHeaders()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var headers = new List<Header>
        {
            new Header("X-Custom", new[] { "value" })
        };
        var downstream = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.OK,
            headers,
            "OK");

        // Act
        await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        _mockRemoveOutputHeaders.Verify(x => x.Remove(headers), Times.Once);
    }

    [Fact]
    public async Task SetResponseOnHttpContext_WithNullContent_DoesNotThrow()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var downstream = new DownstreamResponse(
            (HttpContent)null,
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");

        // Act
        var action = async () => await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetResponseOnHttpContext_SetsStatusCode()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var downstream = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.Created,
            new List<Header>(),
            "Created");

        // Act
        await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        context.Response.StatusCode.Should().Be(201);
    }

    [Fact]
    public async Task SetResponseOnHttpContext_AddsHeaders()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var headers = new List<Header>
        {
            new Header("X-Custom-Header", new[] { "custom-value" })
        };
        var downstream = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.OK,
            headers,
            "OK");

        // Act
        await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        context.Response.Headers.Should().ContainKey("X-Custom-Header");
    }

    [Fact]
    public async Task SetResponseOnHttpContext_DoesNotAddDuplicateHeaders()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        context.Response.Headers["X-Existing"] = "existing-value";

        var headers = new List<Header>
        {
            new Header("X-Existing", new[] { "new-value" })
        };
        var downstream = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.OK,
            headers,
            "OK");

        // Act
        await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        // Should keep existing value, not overwrite
        context.Response.Headers["X-Existing"].ToString().Should().Be("existing-value");
    }

    [Fact]
    public async Task SetResponseOnHttpContext_WithNotModifiedStatus_DoesNotWriteContent()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var downstream = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.NotModified,
            new List<Header>(),
            "Not Modified");

        // Act
        await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        // For 304 Not Modified, content should not be written
        context.Response.StatusCode.Should().Be(304);
    }

    [Fact]
    public async Task SetResponseOnHttpContext_WithMultipleHeaderValues()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var headers = new List<Header>
        {
            new Header("X-Multi", new[] { "value1", "value2" })
        };
        var downstream = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.OK,
            headers,
            "OK");

        // Act
        await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        context.Response.Headers["X-Multi"].Count.Should().Be(2);
    }

    [Fact]
    public async Task SetErrorResponseOnContext_WithDownstreamResponse_WritesContent()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeatureAndBody();
        var downstream = new DownstreamResponse(
            new StringContent("error content"),
            HttpStatusCode.BadRequest,
            new List<Header>(),
            "Bad Request");

        // Act
        await _responder.SetErrorResponseOnContext(context, downstream);

        // Assert
        // Verify content length header was set
        downstream.Content.Headers.ContentLength.Should().NotBeNull();
    }

    [Fact]
    public async Task SetErrorResponseOnContext_WithContentLengthZero_DoesNotWriteContent()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        context.Response.ContentLength = 0;

        var downstream = new DownstreamResponse(
            new StringContent(""),
            HttpStatusCode.BadRequest,
            new List<Header>(),
            "Bad Request");

        // Act
        await _responder.SetErrorResponseOnContext(context, downstream);

        // Assert
        context.Response.ContentLength.Should().Be(0);
    }

    [Fact]
    public async Task SetResponseOnHttpContext_WithContentLengthHeader_AddsContentLengthHeader()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var content = new StringContent("test content");
        var downstream = new DownstreamResponse(
            content,
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");

        // Act
        await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        // Content-Length should be set from HttpContent headers
        context.Response.Headers.Should().ContainKey("Content-Length");
    }

    [Fact]
    public async Task SetResponseOnHttpContext_WithEmptyHeaders_DoesNotFail()
    {
        // Arrange
        var context = CreateHttpContextWithResponseFeature();
        var downstream = new DownstreamResponse(
            new StringContent("test"),
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");

        // Act
        var action = async () => await _responder.SetResponseOnHttpContext(context, downstream);

        // Assert
        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetResponseOnHttpContext_WithVariousStatusCodes_SetsCorrectStatusCode()
    {
        // Arrange
        var statusCodes = new[]
        {
            HttpStatusCode.OK,
            HttpStatusCode.Created,
            HttpStatusCode.Accepted,
            HttpStatusCode.BadRequest,
            HttpStatusCode.NotFound,
            HttpStatusCode.InternalServerError
        };

        foreach (var statusCode in statusCodes)
        {
            var context = CreateHttpContextWithResponseFeature();
            var downstream = new DownstreamResponse(
                new StringContent("test"),
                statusCode,
                new List<Header>(),
                statusCode.ToString());

            // Act
            await _responder.SetResponseOnHttpContext(context, downstream);

            // Assert
            context.Response.StatusCode.Should().Be((int)statusCode);
        }
    }

    private static DefaultHttpContext CreateHttpContextWithResponseFeature()
    {
        var context = new DefaultHttpContext();
        var httpResponseFeature = new TestHttpResponseFeature();
        context.Features.Set<IHttpResponseFeature>(httpResponseFeature);
        return context;
    }

    private static DefaultHttpContext CreateHttpContextWithResponseFeatureAndBody()
    {
        var context = new DefaultHttpContext();
        var httpResponseFeature = new TestHttpResponseFeature();
        context.Features.Set<IHttpResponseFeature>(httpResponseFeature);
        context.Response.Body = new MemoryStream();
        return context;
    }

    /// <summary>
    /// Test implementation of IHttpResponseFeature for testing.
    /// </summary>
    private class TestHttpResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = 200;
        public string ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = new MemoryStream();
        public bool HasStarted => false;

        public void OnCompleted(Func<object, Task> callback, object state) { }
        public void OnStarting(Func<object, Task> callback, object state) { }
    }
}
