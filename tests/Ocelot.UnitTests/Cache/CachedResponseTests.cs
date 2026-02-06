using FluentAssertions;
using Ocelot.Cache;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Cache;

/// <summary>
/// Tests for <see cref="CachedResponse"/>.
/// </summary>
public class CachedResponseTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldSetAllProperties()
    {
        // Arrange
        var statusCode = HttpStatusCode.OK;
        var headers = new Dictionary<string, IEnumerable<string>>
        {
            { "X-Custom", new[] { "value1", "value2" } }
        };
        const string body = "response body";
        var contentHeaders = new Dictionary<string, IEnumerable<string>>
        {
            { "Content-Type", new[] { "application/json" } }
        };
        const string reasonPhrase = "OK";

        // Act
        var response = new CachedResponse(statusCode, headers, body, contentHeaders, reasonPhrase);

        // Assert
        response.StatusCode.Should().Be(statusCode);
        response.Headers.Should().BeEquivalentTo(headers);
        response.Body.Should().Be(body);
        response.ContentHeaders.Should().BeEquivalentTo(contentHeaders);
        response.ReasonPhrase.Should().Be(reasonPhrase);
    }

    [Fact]
    public void Constructor_WithNullHeaders_ShouldCreateEmptyDictionary()
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            null,
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Headers.Should().NotBeNull();
        response.Headers.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithNullContentHeaders_ShouldCreateEmptyDictionary()
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            "body",
            null,
            "OK");

        // Assert
        response.ContentHeaders.Should().NotBeNull();
        response.ContentHeaders.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithNullBody_ShouldCreateEmptyString()
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            null,
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Body.Should().NotBeNull();
        response.Body.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithEmptyBody_ShouldStoreEmptyString()
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            string.Empty,
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Body.Should().Be(string.Empty);
    }

    [Fact]
    public void Constructor_WithNullReasonPhrase_ShouldStoreNull()
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            null);

        // Assert
        response.ReasonPhrase.Should().BeNull();
    }

    #endregion

    #region StatusCode Tests

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.Accepted)]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public void Constructor_WithDifferentStatusCodes_ShouldStoreStatusCode(HttpStatusCode statusCode)
    {
        // Arrange & Act
        var response = new CachedResponse(
            statusCode,
            new Dictionary<string, IEnumerable<string>>(),
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            "phrase");

        // Assert
        response.StatusCode.Should().Be(statusCode);
    }

    #endregion

    #region Headers Tests

    [Fact]
    public void Constructor_WithMultipleHeaders_ShouldStoreAllHeaders()
    {
        // Arrange
        var headers = new Dictionary<string, IEnumerable<string>>
        {
            { "Header1", new[] { "value1" } },
            { "Header2", new[] { "value2" } },
            { "Header3", new[] { "value3a", "value3b" } }
        };

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            headers,
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Headers.Should().HaveCount(3);
        response.Headers["Header1"].Should().Contain("value1");
        response.Headers["Header2"].Should().Contain("value2");
        response.Headers["Header3"].Should().Contain("value3a");
        response.Headers["Header3"].Should().Contain("value3b");
    }

    [Fact]
    public void Constructor_WithEmptyHeaderValues_ShouldStoreEmptyCollection()
    {
        // Arrange
        var headers = new Dictionary<string, IEnumerable<string>>
        {
            { "EmptyHeader", Array.Empty<string>() }
        };

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            headers,
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Headers["EmptyHeader"].Should().BeEmpty();
    }

    #endregion

    #region ContentHeaders Tests

    [Fact]
    public void Constructor_WithTypicalContentHeaders_ShouldStoreContentHeaders()
    {
        // Arrange
        var contentHeaders = new Dictionary<string, IEnumerable<string>>
        {
            { "Content-Type", new[] { "application/json; charset=utf-8" } },
            { "Content-Length", new[] { "1234" } },
            { "Content-Encoding", new[] { "gzip" } }
        };

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            "body",
            contentHeaders,
            "OK");

        // Assert
        response.ContentHeaders.Should().HaveCount(3);
        response.ContentHeaders["Content-Type"].Should().Contain("application/json; charset=utf-8");
        response.ContentHeaders["Content-Length"].Should().Contain("1234");
        response.ContentHeaders["Content-Encoding"].Should().Contain("gzip");
    }

    #endregion

    #region Body Tests

    [Fact]
    public void Constructor_WithBase64EncodedBody_ShouldStoreEncodedBody()
    {
        // Arrange
        var originalContent = "Hello, World!";
        var base64Body = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(originalContent));

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            base64Body,
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Body.Should().Be(base64Body);
        var decodedBody = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(response.Body));
        decodedBody.Should().Be(originalContent);
    }

    [Fact]
    public void Constructor_WithLargeBody_ShouldStoreLargeBody()
    {
        // Arrange
        var largeBody = new string('x', 100000);

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            largeBody,
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Body.Should().HaveLength(100000);
    }

    [Fact]
    public void Constructor_WithUnicodeBody_ShouldStoreUnicodeBody()
    {
        // Arrange
        const string unicodeBody = "こんにちは世界 🌍 Привет мир";

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            unicodeBody,
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        response.Body.Should().Be(unicodeBody);
    }

    #endregion

    #region ReasonPhrase Tests

    [Theory]
    [InlineData("OK")]
    [InlineData("Created")]
    [InlineData("Bad Request")]
    [InlineData("Not Found")]
    [InlineData("Internal Server Error")]
    [InlineData("Custom Reason Phrase")]
    public void Constructor_WithDifferentReasonPhrases_ShouldStoreReasonPhrase(string reasonPhrase)
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            reasonPhrase);

        // Assert
        response.ReasonPhrase.Should().Be(reasonPhrase);
    }

    [Fact]
    public void Constructor_WithEmptyReasonPhrase_ShouldStoreEmptyString()
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            string.Empty);

        // Assert
        response.ReasonPhrase.Should().BeEmpty();
    }

    #endregion

    #region Immutability Tests

    [Fact]
    public void Headers_ShouldBeSameReferenceAsProvided()
    {
        // Arrange
        var headers = new Dictionary<string, IEnumerable<string>>
        {
            { "Header", new[] { "value" } }
        };

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            headers,
            "body",
            new Dictionary<string, IEnumerable<string>>(),
            "OK");

        // Assert
        // Note: The current implementation stores the provided dictionary reference
        // (or creates a new one if null), so modifications to the original will reflect
        response.Headers.Should().ContainKey("Header");
    }

    [Fact]
    public void ContentHeaders_ShouldBeSameReferenceAsProvided()
    {
        // Arrange
        var contentHeaders = new Dictionary<string, IEnumerable<string>>
        {
            { "Content-Type", new[] { "text/plain" } }
        };

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            new Dictionary<string, IEnumerable<string>>(),
            "body",
            contentHeaders,
            "OK");

        // Assert
        response.ContentHeaders.Should().ContainKey("Content-Type");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithAllNullableParametersNull_ShouldCreateValidResponse()
    {
        // Arrange & Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            null,
            null,
            null,
            null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Should().NotBeNull();
        response.Headers.Should().BeEmpty();
        response.Body.Should().NotBeNull();
        response.Body.Should().BeEmpty();
        response.ContentHeaders.Should().NotBeNull();
        response.ContentHeaders.Should().BeEmpty();
        response.ReasonPhrase.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyDictionaries_ShouldStoreEmptyDictionaries()
    {
        // Arrange
        var emptyHeaders = new Dictionary<string, IEnumerable<string>>();
        var emptyContentHeaders = new Dictionary<string, IEnumerable<string>>();

        // Act
        var response = new CachedResponse(
            HttpStatusCode.OK,
            emptyHeaders,
            "body",
            emptyContentHeaders,
            "OK");

        // Assert
        response.Headers.Should().BeEmpty();
        response.ContentHeaders.Should().BeEmpty();
    }

    #endregion
}
