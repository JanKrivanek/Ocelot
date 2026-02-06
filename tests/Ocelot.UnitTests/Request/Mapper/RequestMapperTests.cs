using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Request.Mapper;
using Xunit;

namespace Ocelot.UnitTests.Request.Mapper;

/// <summary>
/// Tests for <see cref="RequestMapper"/>.
/// </summary>
public class RequestMapperTests
{
    private readonly RequestMapper _sut;

    public RequestMapperTests()
    {
        _sut = new RequestMapper();
    }

    private static HttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost", 5000);
        context.Request.Path = "/api/test";
        context.Request.Method = "GET";
        return context;
    }

    private static DownstreamRoute CreateDownstreamRoute(
        string downstreamHttpMethod = null,
        Version httpVersion = null,
        HttpVersionPolicy? httpVersionPolicy = null)
    {
        var builder = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownstreamHttpVersion(httpVersion ?? new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(httpVersionPolicy ?? HttpVersionPolicy.RequestVersionOrLower);

        if (!string.IsNullOrEmpty(downstreamHttpMethod))
        {
            builder.WithDownStreamHttpMethod(downstreamHttpMethod);
        }

        return builder.Build();
    }

    [Fact]
    public void Map_ShouldReturnHttpRequestMessage()
    {
        // Arrange
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<HttpRequestMessage>();
    }

    [Fact]
    public void Map_ShouldSetRequestUri()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Path = "/api/values";
        context.Request.QueryString = new QueryString("?id=123");
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.RequestUri.Should().NotBeNull();
        result.RequestUri.AbsoluteUri.Should().Contain("/api/values");
        result.RequestUri.Query.Should().Be("?id=123");
    }

    [Fact]
    public void Map_ShouldSetMethodFromRequest_WhenNoDownstreamHttpMethod()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Method = "POST";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Post);
    }

    [Fact]
    public void Map_ShouldSetMethodFromDownstreamRoute_WhenDownstreamHttpMethodProvided()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Method = "GET";
        var route = CreateDownstreamRoute(downstreamHttpMethod: "PUT");

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Put);
    }

    [Fact]
    public void Map_ShouldSetHttpVersion_FromDownstreamRoute()
    {
        // Arrange
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute(httpVersion: new Version(2, 0));

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Version.Should().Be(new Version(2, 0));
    }

    [Fact]
    public void Map_ShouldSetHttpVersionPolicy_FromDownstreamRoute()
    {
        // Arrange
        var context = CreateHttpContext();
        var route = CreateDownstreamRoute(httpVersionPolicy: HttpVersionPolicy.RequestVersionExact);

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.VersionPolicy.Should().Be(HttpVersionPolicy.RequestVersionExact);
    }

    [Fact]
    public void Map_ShouldMapHeaders_ExcludingHostAndTransferEncoding()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Headers["X-Custom-Header"] = "CustomValue";
        context.Request.Headers["Authorization"] = "Bearer token123";
        context.Request.Headers["host"] = "should-be-removed";
        context.Request.Headers["transfer-encoding"] = "chunked";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Headers.Contains("X-Custom-Header").Should().BeTrue();
        result.Headers.Contains("Authorization").Should().BeTrue();
        result.Headers.Contains("host").Should().BeFalse();
        result.Headers.Contains("transfer-encoding").Should().BeFalse();
    }

    [Fact]
    public void Map_ShouldExcludeUnsupportedHeaders_CaseInsensitive()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Headers["Host"] = "should-be-removed";
        context.Request.Headers["HOST"] = "should-be-removed-uppercase";
        context.Request.Headers["Transfer-Encoding"] = "chunked";
        context.Request.Headers["TRANSFER-ENCODING"] = "chunked-uppercase";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Headers.Contains("Host").Should().BeFalse();
        result.Headers.Contains("HOST").Should().BeFalse();
        result.Headers.Contains("Transfer-Encoding").Should().BeFalse();
        result.Headers.Contains("TRANSFER-ENCODING").Should().BeFalse();
    }

    [Fact]
    public void Map_ShouldReturnNullContent_WhenNoBody()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Body = null;
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().BeNull();
    }

    [Fact]
    public void Map_ShouldReturnNullContent_WhenNoContentLengthAndNoTransferEncoding()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Body = new MemoryStream();
        context.Request.ContentLength = null;
        // No transfer-encoding header set
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().BeNull();
    }

    [Fact]
    public void Map_ShouldReturnByteArrayContent_WhenContentLengthIsZero()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Body = new MemoryStream();
        context.Request.ContentLength = 0;
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Should().BeOfType<ByteArrayContent>();
    }

    [Fact]
    public void Map_ShouldReturnStreamHttpContent_WhenContentLengthIsGreaterThanZero()
    {
        // Arrange
        var context = CreateHttpContext();
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("test body");
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Should().BeOfType<StreamHttpContent>();
    }

    [Fact]
    public void Map_ShouldSetContentType_WhenPresent()
    {
        // Arrange
        var context = CreateHttpContext();
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("{\"test\":\"data\"}");
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        context.Request.ContentType = "application/json";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentType.Should().NotBeNull();
        result.Content.Headers.ContentType.MediaType.Should().Be("application/json");
    }

    [Fact]
    public void Map_ShouldNotSetContentType_WhenEmpty()
    {
        // Arrange
        var context = CreateHttpContext();
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("test");
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        context.Request.ContentType = string.Empty;
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentType.Should().BeNull();
    }

    [Fact]
    public void Map_ShouldMapContentHeaders()
    {
        // Arrange
        var context = CreateHttpContext();
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("test body");
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        context.Request.Headers["Content-Language"] = "en-US";
        context.Request.Headers["Content-Encoding"] = "gzip";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentLanguage.Should().Contain("en-US");
        result.Content.Headers.ContentEncoding.Should().Contain("gzip");
    }

    [Fact]
    public void Map_ShouldMapAllSupportedContentHeaders()
    {
        // Arrange
        var context = CreateHttpContext();
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("test body");
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        context.Request.Headers["Content-Language"] = "en-US";
        context.Request.Headers["Content-Location"] = "/api/test";
        context.Request.Headers["Content-MD5"] = "abc123";
        context.Request.Headers["Content-Disposition"] = "attachment; filename=test.txt";
        context.Request.Headers["Content-Encoding"] = "gzip";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentLanguage.Should().Contain("en-US");
        result.Content.Headers.ContentLocation.Should().NotBeNull();
        result.Content.Headers.ContentLocation.OriginalString.Should().Be("/api/test");
        result.Content.Headers.ContentDisposition.Should().NotBeNull();
        result.Content.Headers.ContentDisposition.DispositionType.Should().Be("attachment");
        result.Content.Headers.ContentEncoding.Should().Contain("gzip");
    }

    [Fact]
    public void Map_ShouldWorkWithTransferEncodingChunked()
    {
        // Arrange
        var context = CreateHttpContext();
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("test body");
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = null;
        context.Request.Headers["Transfer-Encoding"] = "chunked";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Should().BeOfType<StreamHttpContent>();
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("OPTIONS")]
    [InlineData("HEAD")]
    public void Map_ShouldMapHttpMethod_FromRequest(string method)
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Method = method;
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Method.Method.Should().Be(method);
    }

    [Fact]
    public void Map_ShouldHandleMultipleHeaderValues()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Headers.Append("Accept", "application/json");
        context.Request.Headers.Append("Accept", "text/plain");
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Headers.Contains("Accept").Should().BeTrue();
        result.Headers.GetValues("Accept").Should().Contain("application/json");
        result.Headers.GetValues("Accept").Should().Contain("text/plain");
    }

    [Fact]
    public void Map_ShouldPreserveQueryString()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.QueryString = new QueryString("?param1=value1&param2=value2");
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.RequestUri.Query.Should().Contain("param1=value1");
        result.RequestUri.Query.Should().Contain("param2=value2");
    }

    [Fact]
    public void Map_ShouldHandleEmptyQueryString()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.QueryString = new QueryString();
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.RequestUri.Query.Should().BeEmpty();
    }

    [Fact]
    public void Map_ShouldCreateValidRequestUri_WithAllParts()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("api.example.com", 8443);
        context.Request.Path = "/api/v1/users";
        context.Request.QueryString = new QueryString("?page=1&size=10");
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.RequestUri.Scheme.Should().Be("https");
        result.RequestUri.Host.Should().Be("api.example.com");
        result.RequestUri.Port.Should().Be(8443);
        result.RequestUri.AbsolutePath.Should().Be("/api/v1/users");
        result.RequestUri.Query.Should().Be("?page=1&size=10");
    }

    [Fact]
    public void Map_ShouldHandleSpecialCharactersInPath()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Path = "/api/users/test%40example.com";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.RequestUri.Should().NotBeNull();
    }

    [Fact]
    public void Map_ShouldHandleSpecialCharactersInQueryString()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.QueryString = new QueryString("?email=test%40example.com");
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.RequestUri.Should().NotBeNull();
        result.RequestUri.Query.Should().Contain("email=");
    }

    [Theory]
    [InlineData("1.0")]
    [InlineData("1.1")]
    [InlineData("2.0")]
    public void Map_ShouldSetHttpVersion(string versionString)
    {
        // Arrange
        var context = CreateHttpContext();
        var version = Version.Parse(versionString);
        var route = CreateDownstreamRoute(httpVersion: version);

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Version.Should().Be(version);
    }

    [Fact]
    public void Map_ShouldHandleLargeHeaderValue()
    {
        // Arrange
        var context = CreateHttpContext();
        var largeValue = new string('x', 8192); // 8KB header value
        context.Request.Headers["X-Large-Header"] = largeValue;
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Headers.Contains("X-Large-Header").Should().BeTrue();
        result.Headers.GetValues("X-Large-Header").First().Should().Be(largeValue);
    }

    [Fact]
    public void Map_ShouldHandleManyHeaders()
    {
        // Arrange
        var context = CreateHttpContext();
        for (int i = 0; i < 50; i++)
        {
            context.Request.Headers[$"X-Header-{i}"] = $"Value-{i}";
        }
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        for (int i = 0; i < 50; i++)
        {
            result.Headers.Contains($"X-Header-{i}").Should().BeTrue();
        }
    }

    [Fact]
    public void Map_ShouldHandleContentRange()
    {
        // Arrange
        var context = CreateHttpContext();
        var bodyContent = System.Text.Encoding.UTF8.GetBytes("partial content");
        context.Request.Body = new MemoryStream(bodyContent);
        context.Request.ContentLength = bodyContent.Length;
        context.Request.Headers["Content-Range"] = "bytes 0-14/100";
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Content.Should().NotBeNull();
        result.Content.Headers.ContentRange.Should().NotBeNull();
    }

    [Fact]
    public void Map_WithNullDownstreamRoute_ShouldUseRequestMethod()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Method = "DELETE";
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrLower)
            .Build();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Delete);
    }

    [Fact]
    public void Map_WithEmptyDownstreamHttpMethod_ShouldUseRequestMethod()
    {
        // Arrange
        var context = CreateHttpContext();
        context.Request.Method = "PATCH";
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownStreamHttpMethod(string.Empty)
            .WithDownstreamHttpVersion(new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrLower)
            .Build();

        // Act
        var result = _sut.Map(context.Request, route);

        // Assert
        result.Method.Should().Be(HttpMethod.Patch);
    }
}
