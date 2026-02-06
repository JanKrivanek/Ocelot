using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Request.Mapper;
using System.Text;
using Xunit;

namespace Ocelot.UnitTests.Request.Mapper;

public class RequestMapperTests
{
    private readonly RequestMapper _mapper;

    public RequestMapperTests()
    {
        _mapper = new RequestMapper();
    }

    #region Map Method Tests - Basic

    [Fact]
    public void Map_WithValidRequest_ShouldReturnHttpRequestMessage()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<HttpRequestMessage>();
    }

    [Fact]
    public void Map_ShouldSetRequestMethod()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Post);
    }

    [Fact]
    public void Map_ShouldSetRequestUri()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test", "?param=value");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.RequestUri.Should().NotBeNull();
        result.RequestUri.AbsoluteUri.Should().Contain("/api/test");
        result.RequestUri.Query.Should().Be("?param=value");
    }

    #endregion

    #region Map Method Tests - HTTP Methods

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public void Map_WithDifferentHttpMethods_ShouldMapCorrectly(string method)
    {
        // Arrange
        var context = CreateHttpContext(method, "http", "localhost", 5000, "/api/test");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Method.Method.Should().Be(method);
    }

    [Fact]
    public void Map_WithDownstreamHttpMethod_ShouldOverrideRequestMethod()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownStreamHttpMethod("POST")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .Build();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Post);
    }

    [Fact]
    public void Map_WithEmptyDownstreamHttpMethod_ShouldUseRequestMethod()
    {
        // Arrange
        var context = CreateHttpContext("PUT", "http", "localhost", 5000, "/api/test");
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownStreamHttpMethod("")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .Build();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Put);
    }

    [Fact]
    public void Map_WithNullDownstreamHttpMethod_ShouldUseRequestMethod()
    {
        // Arrange
        var context = CreateHttpContext("DELETE", "http", "localhost", 5000, "/api/test");
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownStreamHttpMethod(null)
            .WithDownstreamHttpVersion(new Version(1, 1))
            .Build();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Delete);
    }

    #endregion

    #region Map Method Tests - Headers

    [Fact]
    public void Map_ShouldCopyRequestHeaders()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        context.Request.Headers["X-Custom-Header"] = "custom-value";
        context.Request.Headers["Accept"] = "application/json";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Headers.GetValues("X-Custom-Header").Should().Contain("custom-value");
        result.Headers.GetValues("Accept").Should().Contain("application/json");
    }

    [Fact]
    public void Map_ShouldNotCopyHostHeader()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        context.Request.Headers["Host"] = "original-host.com";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Headers.Contains("Host").Should().BeFalse();
    }

    [Fact]
    public void Map_ShouldNotCopyTransferEncodingHeader()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        context.Request.Headers["Transfer-Encoding"] = "chunked";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Headers.Contains("Transfer-Encoding").Should().BeFalse();
    }

    [Fact]
    public void Map_ShouldCopyMultipleValuesForSameHeader()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        context.Request.Headers["Accept-Language"] = new[] { "en-US", "en", "fr" };
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        var acceptLanguage = result.Headers.GetValues("Accept-Language").ToList();
        acceptLanguage.Should().Contain("en-US");
        acceptLanguage.Should().Contain("en");
        acceptLanguage.Should().Contain("fr");
    }

    [Fact]
    public void Map_ShouldHandleCaseInsensitiveHostHeader()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        context.Request.Headers["HOST"] = "original-host.com";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Headers.Contains("HOST").Should().BeFalse();
        result.Headers.Contains("host").Should().BeFalse();
    }

    #endregion

    #region Map Method Tests - Content

    [Fact]
    public void Map_WithNoBody_ShouldReturnNullContent()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().BeNull();
    }

    [Fact]
    public void Map_WithContentLength_ShouldMapContent()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        var body = "test body content";
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        context.Request.Body = new MemoryStream(bodyBytes);
        context.Request.ContentLength = bodyBytes.Length;
        context.Request.ContentType = "text/plain";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
    }

    [Fact]
    public void Map_WithZeroContentLength_ShouldReturnByteArrayContent()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        context.Request.Body = new MemoryStream();
        context.Request.ContentLength = 0;
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Should().BeOfType<ByteArrayContent>();
    }

    [Fact]
    public void Map_WithContentType_ShouldSetContentTypeHeader()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        var body = "test body";
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        context.Request.Body = new MemoryStream(bodyBytes);
        context.Request.ContentLength = bodyBytes.Length;
        context.Request.ContentType = "application/json";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentType.Should().NotBeNull();
        result.Content.Headers.ContentType.MediaType.Should().Be("application/json");
    }

    [Fact]
    public void Map_WithTransferEncodingChunked_ShouldMapContent()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        var body = "chunked body";
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        context.Request.Body = new MemoryStream(bodyBytes);
        context.Request.Headers["Transfer-Encoding"] = "chunked";
        context.Request.ContentType = "text/plain";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
    }

    #endregion

    #region Map Method Tests - Content Headers

    [Fact]
    public void Map_WithContentLengthHeader_ShouldSetContentHeader()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        var body = "test body";
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        context.Request.Body = new MemoryStream(bodyBytes);
        context.Request.ContentLength = bodyBytes.Length;
        context.Request.Headers["Content-Length"] = bodyBytes.Length.ToString();
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentLength.Should().Be(bodyBytes.Length);
    }

    [Fact]
    public void Map_WithContentLanguageHeader_ShouldSetContentHeader()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        var body = "test body";
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        context.Request.Body = new MemoryStream(bodyBytes);
        context.Request.ContentLength = bodyBytes.Length;
        context.Request.Headers["Content-Language"] = "en-US";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentLanguage.Should().Contain("en-US");
    }

    [Fact]
    public void Map_WithContentEncodingHeader_ShouldSetContentHeader()
    {
        // Arrange
        var context = CreateHttpContext("POST", "http", "localhost", 5000, "/api/test");
        var body = "test body";
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        context.Request.Body = new MemoryStream(bodyBytes);
        context.Request.ContentLength = bodyBytes.Length;
        context.Request.Headers["Content-Encoding"] = "gzip";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentEncoding.Should().Contain("gzip");
    }

    #endregion

    #region Map Method Tests - Version

    [Fact]
    public void Map_ShouldSetHttpVersion()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownstreamHttpVersion(new Version(2, 0))
            .Build();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Version.Should().Be(new Version(2, 0));
    }

    [Fact]
    public void Map_ShouldSetHttpVersionPolicy()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownstreamHttpVersion(new Version(2, 0))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrHigher)
            .Build();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.VersionPolicy.Should().Be(HttpVersionPolicy.RequestVersionOrHigher);
    }

    #endregion

    #region Map Method Tests - Edge Cases

    [Fact]
    public void Map_WithComplexQueryString_ShouldPreserveQueryString()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test", "?key1=value1&key2=value2&special=%26%3D%3F");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.RequestUri.Query.Should().Contain("key1=value1");
        result.RequestUri.Query.Should().Contain("key2=value2");
    }

    [Fact]
    public void Map_WithEmptyQueryString_ShouldHandleCorrectly()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test", "");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.RequestUri.Query.Should().BeEmpty();
    }

    [Fact]
    public void Map_WithLongPath_ShouldPreservePath()
    {
        // Arrange
        var longPath = "/api/v1/very/long/path/with/many/segments/to/resource";
        var context = CreateHttpContext("GET", "http", "localhost", 5000, longPath);
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.RequestUri.AbsolutePath.Should().Be(longPath);
    }

    [Fact]
    public void Map_WithManyHeaders_ShouldCopyAllNonExcludedHeaders()
    {
        // Arrange
        var context = CreateHttpContext("GET", "http", "localhost", 5000, "/api/test");
        context.Request.Headers["X-Header-1"] = "value1";
        context.Request.Headers["X-Header-2"] = "value2";
        context.Request.Headers["X-Header-3"] = "value3";
        context.Request.Headers["Authorization"] = "Bearer token";
        context.Request.Headers["Accept"] = "application/json";
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.Headers.Count().Should().BeGreaterThanOrEqualTo(5);
        result.Headers.GetValues("X-Header-1").Should().Contain("value1");
        result.Headers.GetValues("Authorization").Should().Contain("Bearer token");
    }

    [Fact]
    public void Map_WithHttpsScheme_ShouldMapCorrectly()
    {
        // Arrange
        var context = CreateHttpContext("GET", "https", "secure.example.com", 443, "/api/secure");
        var route = CreateDownstreamRoute();

        // Act
        var result = _mapper.Map(context.Request, route);

        // Assert
        result.RequestUri.Scheme.Should().Be("https");
    }

    #endregion

    #region Helper Methods

    private static HttpContext CreateHttpContext(
        string method,
        string scheme,
        string host,
        int port,
        string path,
        string queryString = "")
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host, port);
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(queryString);
        return context;
    }

    private static DownstreamRoute CreateDownstreamRoute()
    {
        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .Build();
    }

    #endregion
}
