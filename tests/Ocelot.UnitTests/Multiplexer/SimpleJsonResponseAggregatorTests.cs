using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

/// <summary>
/// Tests for <see cref="SimpleJsonResponseAggregator"/>.
/// </summary>
public class SimpleJsonResponseAggregatorTests
{
    private readonly SimpleJsonResponseAggregator _aggregator;

    public SimpleJsonResponseAggregatorTests()
    {
        _aggregator = new SimpleJsonResponseAggregator();
    }

    [Fact]
    public async Task Aggregate_WithSingleDownstreamContext_ReturnsAggregatedJson()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamRoute = CreateDownstreamRoute("route1");
        var downstreamContext = CreateDownstreamContextWithResponse(
            downstreamRoute,
            "{\"id\": 1}",
            HttpStatusCode.OK);

        var downstreamContexts = new List<HttpContext> { downstreamContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"route1\"");
        content.Should().Contain("{\"id\": 1}");
    }

    [Fact]
    public async Task Aggregate_WithMultipleDownstreamContexts_DifferentKeys_ReturnsAggregatedJson()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");

        var context1 = CreateDownstreamContextWithResponse(downstreamRoute1, "{\"id\": 1}", HttpStatusCode.OK);
        var context2 = CreateDownstreamContextWithResponse(downstreamRoute2, "{\"id\": 2}", HttpStatusCode.OK);

        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"route1\"");
        content.Should().Contain("\"route2\"");
        content.Should().Contain("{\"id\": 1}");
        content.Should().Contain("{\"id\": 2}");
    }

    [Fact]
    public async Task Aggregate_WithMultipleDownstreamContexts_SameKey_ReturnsArrayInJson()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute = CreateDownstreamRoute("items");
        var context1 = CreateDownstreamContextWithResponse(downstreamRoute, "{\"id\": 1}", HttpStatusCode.OK);
        var context2 = CreateDownstreamContextWithResponse(downstreamRoute, "{\"id\": 2}", HttpStatusCode.OK);

        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"items\"");
        content.Should().Contain("["); // Array format
        content.Should().Contain("]");
    }

    [Fact]
    public async Task Aggregate_WithDownstreamError_PropagatesErrorToOriginalContext()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute = CreateDownstreamRoute("route1");
        var contextWithError = CreateDownstreamContextWithError(downstreamRoute, new TestError("Test error"));

        var downstreamContexts = new List<HttpContext> { contextWithError };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        originalContext.Items.Errors().Should().NotBeEmpty();
    }

    [Fact]
    public async Task Aggregate_WithDownstreamError_CopiesDownstreamResponse()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute = CreateDownstreamRoute("route1");
        var errorResponse = new DownstreamResponse(
            new StringContent("error content"),
            HttpStatusCode.BadRequest,
            new List<Header>(),
            "Bad Request");

        var contextWithError = CreateDownstreamContextWithResponseAndError(downstreamRoute, errorResponse, new TestError("Test error"));

        var downstreamContexts = new List<HttpContext> { contextWithError };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        originalContext.Items.DownstreamResponse().Should().Be(errorResponse);
    }

    [Fact]
    public async Task Aggregate_ReturnsJsonContentType()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute = CreateDownstreamRoute("route1");
        var context = CreateDownstreamContextWithResponse(downstreamRoute, "{\"id\": 1}", HttpStatusCode.OK);

        var downstreamContexts = new List<HttpContext> { context };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Content.Headers.ContentType.MediaType.Should().Be("application/json");
    }

    [Fact]
    public async Task Aggregate_WithEmptyDownstreamContent_HandlesGracefully()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute1 = CreateDownstreamRoute("items");
        var downstreamRoute2 = CreateDownstreamRoute("items");

        var context1 = CreateDownstreamContextWithResponse(downstreamRoute1, "{\"id\": 1}", HttpStatusCode.OK);
        var context2 = CreateDownstreamContextWithResponse(downstreamRoute2, "", HttpStatusCode.OK);

        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        // Empty content should be skipped but not cause failure
    }

    [Fact]
    public async Task Aggregate_WithWhitespaceContent_SkipsContent()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute1 = CreateDownstreamRoute("items");
        var downstreamRoute2 = CreateDownstreamRoute("items");

        var context1 = CreateDownstreamContextWithResponse(downstreamRoute1, "{\"id\": 1}", HttpStatusCode.OK);
        var context2 = CreateDownstreamContextWithResponse(downstreamRoute2, "   ", HttpStatusCode.OK);

        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
    }

    [Fact]
    public async Task Aggregate_WithEmptyDownstreamContexts_ReturnsEmptyJson()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>();

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();

        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("{}");
    }

    [Fact]
    public async Task Aggregate_WithErrorInSecondContext_StopsAggregationAndReturnsError()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();

        var downstreamRoute1 = CreateDownstreamRoute("route1");
        var downstreamRoute2 = CreateDownstreamRoute("route2");

        var context1 = CreateDownstreamContextWithResponse(downstreamRoute1, "{\"id\": 1}", HttpStatusCode.OK);
        var context2WithError = CreateDownstreamContextWithError(downstreamRoute2, new TestError("Error in second"));

        var downstreamContexts = new List<HttpContext> { context1, context2WithError };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        originalContext.Items.Errors().Should().NotBeEmpty();
    }

    private static Route CreateRoute()
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .Build();

        return new Route(downstreamRoute);
    }

    private static DownstreamRoute CreateDownstreamRoute(string key)
    {
        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .WithKey(key)
            .Build();
    }

    private static HttpContext CreateDownstreamContextWithResponse(
        DownstreamRoute downstreamRoute,
        string content,
        HttpStatusCode statusCode)
    {
        var context = new DefaultHttpContext();
        context.Items.UpsertDownstreamRoute(downstreamRoute);
        context.Items.UpsertDownstreamResponse(new DownstreamResponse(
            new StringContent(content),
            statusCode,
            new List<Header>(),
            statusCode.ToString()));
        return context;
    }

    private static HttpContext CreateDownstreamContextWithError(
        DownstreamRoute downstreamRoute,
        Error error)
    {
        var context = new DefaultHttpContext();
        context.Items.UpsertDownstreamRoute(downstreamRoute);
        context.Items.SetError(error);
        context.Items.UpsertDownstreamResponse(new DownstreamResponse(
            new StringContent("error"),
            HttpStatusCode.BadRequest,
            new List<Header>(),
            "Bad Request"));
        return context;
    }

    private static HttpContext CreateDownstreamContextWithResponseAndError(
        DownstreamRoute downstreamRoute,
        DownstreamResponse response,
        Error error)
    {
        var context = new DefaultHttpContext();
        context.Items.UpsertDownstreamRoute(downstreamRoute);
        context.Items.SetError(error);
        context.Items.UpsertDownstreamResponse(response);
        return context;
    }

    private class TestError : Error
    {
        public TestError(string message)
            : base(message, OcelotErrorCode.UnknownError, 500)
        {
        }
    }
}
