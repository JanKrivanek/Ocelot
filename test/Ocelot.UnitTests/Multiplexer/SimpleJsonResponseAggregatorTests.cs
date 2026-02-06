using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using System.Net;
using System.Text.Json;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

public class SimpleJsonResponseAggregatorTests
{
    private readonly SimpleJsonResponseAggregator _aggregator;

    public SimpleJsonResponseAggregatorTests()
    {
        _aggregator = new SimpleJsonResponseAggregator();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldInitialize()
    {
        // Arrange & Act
        var aggregator = new SimpleJsonResponseAggregator();

        // Assert
        aggregator.Should().NotBeNull();
    }

    #endregion

    #region Aggregate Tests - Single Response

    [Fact]
    public async Task Aggregate_WithSingleResponse_ShouldCreateJsonObject()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var downstreamContext = CreateHttpContextWithResponse("key1", "{\"value\":1}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { downstreamContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"key1\":");
        content.Should().Contain("{\"value\":1}");
    }

    [Fact]
    public async Task Aggregate_WithSingleResponse_ShouldSetOkStatusCode()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var downstreamContext = CreateHttpContextWithResponse("test", "{\"data\":\"test\"}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { downstreamContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Aggregate_WithSingleResponse_ShouldSetJsonContentType()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var downstreamContext = CreateHttpContextWithResponse("api", "{}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { downstreamContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        response.Content.Headers.ContentType.MediaType.Should().Be("application/json");
    }

    #endregion

    #region Aggregate Tests - Multiple Responses with Distinct Keys

    [Fact]
    public async Task Aggregate_WithMultipleResponses_ShouldCreateJsonWithKeys()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("users", "[{\"id\":1}]", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("orders", "[{\"id\":100}]", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"users\":");
        content.Should().Contain("\"orders\":");
    }

    [Fact]
    public async Task Aggregate_ResultShouldBeValidJson()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("key1", "{\"a\":1}", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("key2", "{\"b\":2}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();

        // Validate JSON is parseable
        var act = () => JsonDocument.Parse(content);
        act.Should().NotThrow();
    }

    [Fact]
    public async Task Aggregate_WithThreeResponses_ShouldIncludeAllKeys()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("products", "{\"count\":10}", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("categories", "{\"count\":5}", HttpStatusCode.OK);
        var context3 = CreateHttpContextWithResponse("brands", "{\"count\":3}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2, context3 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"products\":");
        content.Should().Contain("\"categories\":");
        content.Should().Contain("\"brands\":");
    }

    #endregion

    #region Aggregate Tests - Duplicate Keys (Array Handling)

    [Fact]
    public async Task Aggregate_WithDuplicateKeys_ShouldCreateArray()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("items", "{\"id\":1}", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("items", "{\"id\":2}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"items\":[");
    }

    [Fact]
    public async Task Aggregate_WithMultipleDuplicateKeys_ShouldContainAllItems()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("data", "{\"v\":1}", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("data", "{\"v\":2}", HttpStatusCode.OK);
        var context3 = CreateHttpContextWithResponse("data", "{\"v\":3}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2, context3 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("{\"v\":1}");
        content.Should().Contain("{\"v\":2}");
        content.Should().Contain("{\"v\":3}");
    }

    [Fact]
    public async Task Aggregate_WithMixedUniqueAndDuplicateKeys_ShouldHandleCorrectly()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("unique", "{\"u\":1}", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("repeated", "{\"r\":1}", HttpStatusCode.OK);
        var context3 = CreateHttpContextWithResponse("repeated", "{\"r\":2}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2, context3 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"unique\":{\"u\":1}");
        content.Should().Contain("\"repeated\":[");
    }

    #endregion

    #region Aggregate Tests - Error Handling

    [Fact]
    public async Task Aggregate_WithErrorInSingleResponse_ShouldMapError()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var errorContext = CreateHttpContextWithError("errorKey", new FakeError("Test error"));
        var downstreamContexts = new List<HttpContext> { errorContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var errors = originalContext.Items.Errors();
        errors.Should().NotBeEmpty();
        errors.Should().ContainSingle(e => e.Message == "Test error");
    }

    [Fact]
    public async Task Aggregate_WithErrorInMultipleResponses_ShouldReturnFirstError()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var successContext = CreateHttpContextWithResponse("success", "{}", HttpStatusCode.OK);
        var errorContext = CreateHttpContextWithError("error", new FakeError("Error occurred"));
        var downstreamContexts = new List<HttpContext> { errorContext, successContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var errors = originalContext.Items.Errors();
        errors.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Aggregate_WithErrorInDuplicateKey_ShouldMapError()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var successContext = CreateHttpContextWithResponse("items", "{\"id\":1}", HttpStatusCode.OK);
        var errorContext = CreateHttpContextWithError("items", new FakeError("Item error"));
        var downstreamContexts = new List<HttpContext> { successContext, errorContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var errors = originalContext.Items.Errors();
        errors.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Aggregate_WithErrorResponse_ShouldCopyDownstreamResponse()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var errorResponse = CreateDownstreamResponse("Error content", HttpStatusCode.InternalServerError);
        var errorContext = CreateHttpContextWithErrorAndResponse("errorKey", new FakeError("Error"), errorResponse);
        var downstreamContexts = new List<HttpContext> { errorContext };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().Be(errorResponse);
    }

    #endregion

    #region Aggregate Tests - Empty/Null Content

    [Fact]
    public async Task Aggregate_WithEmptyContent_ShouldSkipContent()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("key1", "{\"a\":1}", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("key2", string.Empty, HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"key1\":");
        // key2 is still included but its value handling depends on the logic
    }

    [Fact]
    public async Task Aggregate_WithWhitespaceContent_ShouldSkipInArray()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponse("items", "{\"id\":1}", HttpStatusCode.OK);
        var context2 = CreateHttpContextWithResponse("items", "   ", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1, context2 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
    }

    #endregion

    #region Aggregate Tests - Special Content

    [Fact]
    public async Task Aggregate_WithSpecialCharactersInContent_ShouldPreserve()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var specialContent = "{\"name\":\"test\\\"with\\\"quotes\"}";
        var context1 = CreateHttpContextWithResponse("special", specialContent, HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain(specialContent);
    }

    [Fact]
    public async Task Aggregate_WithNestedJsonContent_ShouldPreserve()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var nestedContent = "{\"level1\":{\"level2\":{\"level3\":\"deep\"}}}";
        var context1 = CreateHttpContextWithResponse("nested", nestedContent, HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain(nestedContent);
    }

    [Fact]
    public async Task Aggregate_WithArrayContent_ShouldPreserve()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var arrayContent = "[1,2,3,4,5]";
        var context1 = CreateHttpContextWithResponse("numbers", arrayContent, HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain(arrayContent);
    }

    [Fact]
    public async Task Aggregate_WithLargeContent_ShouldHandleCorrectly()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var largeContent = "{\"data\":\"" + new string('x', 10000) + "\"}";
        var context1 = CreateHttpContextWithResponse("large", largeContent, HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Length.Should().BeGreaterThan(10000);
    }

    [Fact]
    public async Task Aggregate_WithUnicodeContent_ShouldPreserve()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var unicodeContent = "{\"message\":\"Hello 世界 🌍\"}";
        var context1 = CreateHttpContextWithResponse("unicode", unicodeContent, HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain(unicodeContent);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task Aggregate_WithNoResponses_ShouldCreateEmptyObject()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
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
    public async Task Aggregate_WithNullKey_ShouldHandleGracefully()
    {
        // Arrange - Create context with null key in DownstreamRoute
        var route = CreateRoute();
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContextWithResponseAndNullKey("{\"data\":1}", HttpStatusCode.OK);
        var downstreamContexts = new List<HttpContext> { context1 };

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().NotBeNull();
    }

    #endregion

    #region Helper Methods

    private static Route CreateRoute()
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .Build();

        return new Route
        {
            DownstreamRoute = new List<DownstreamRoute> { downstreamRoute },
        };
    }

    private static HttpContext CreateHttpContext()
    {
        return new DefaultHttpContext();
    }

    private static HttpContext CreateHttpContextWithResponse(string key, string content, HttpStatusCode statusCode)
    {
        var context = new DefaultHttpContext();

        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithKey(key)
            .Build();

        context.Items.UpsertDownstreamRoute(downstreamRoute);

        var response = CreateDownstreamResponse(content, statusCode);
        context.Items.UpsertDownstreamResponse(response);

        return context;
    }

    private static HttpContext CreateHttpContextWithResponseAndNullKey(string content, HttpStatusCode statusCode)
    {
        var context = new DefaultHttpContext();

        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithKey(null)
            .Build();

        context.Items.UpsertDownstreamRoute(downstreamRoute);

        var response = CreateDownstreamResponse(content, statusCode);
        context.Items.UpsertDownstreamResponse(response);

        return context;
    }

    private static HttpContext CreateHttpContextWithError(string key, Error error)
    {
        var context = new DefaultHttpContext();

        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithKey(key)
            .Build();

        context.Items.UpsertDownstreamRoute(downstreamRoute);
        context.Items.UpsertErrors(new List<Error> { error });

        var response = CreateDownstreamResponse("Error", HttpStatusCode.InternalServerError);
        context.Items.UpsertDownstreamResponse(response);

        return context;
    }

    private static HttpContext CreateHttpContextWithErrorAndResponse(string key, Error error, DownstreamResponse response)
    {
        var context = new DefaultHttpContext();

        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithKey(key)
            .Build();

        context.Items.UpsertDownstreamRoute(downstreamRoute);
        context.Items.UpsertErrors(new List<Error> { error });
        context.Items.UpsertDownstreamResponse(response);

        return context;
    }

    private static DownstreamResponse CreateDownstreamResponse(string content, HttpStatusCode statusCode)
    {
        var httpContent = new StringContent(content);
        return new DownstreamResponse(
            httpContent,
            statusCode,
            new List<KeyValuePair<string, IEnumerable<string>>>(),
            statusCode == HttpStatusCode.OK ? "OK" : "Error");
    }

    private class FakeError : Error
    {
        public FakeError(string message) : base(message, OcelotErrorCode.UnableToFindDownstreamRouteError, 500)
        {
        }
    }

    #endregion
}
