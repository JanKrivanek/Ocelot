using FluentAssertions;
using Ocelot.Request.Middleware;
using Xunit;

namespace Ocelot.UnitTests.Request.Middleware;

/// <summary>
/// Tests for <see cref="DownstreamRequest"/>.
/// </summary>
public class DownstreamRequestTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var request = new DownstreamRequest();

        // Assert
        request.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithHttpRequestMessage_ShouldSetPropertiesFromRequest()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test?id=123");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Method.Should().Be("GET");
        request.Scheme.Should().Be("http");
        request.Host.Should().Be("localhost");
        request.Port.Should().Be(5000);
        request.AbsolutePath.Should().Be("/api/test");
        request.Query.Should().Be("?id=123");
    }

    [Fact]
    public void Constructor_ShouldSetOriginalString()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.example.com/users");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.OriginalString.Should().Be("https://api.example.com/users");
    }

    [Fact]
    public void Headers_ShouldReturnRequestHeaders()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        httpRequest.Headers.Add("X-Custom-Header", "CustomValue");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Headers.Should().NotBeNull();
        request.Headers.Contains("X-Custom-Header").Should().BeTrue();
        request.Headers.GetValues("X-Custom-Header").First().Should().Be("CustomValue");
    }

    [Fact]
    public void HasContent_WithContent_ShouldReturnTrue()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api");
        httpRequest.Content = new StringContent("test content");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.HasContent.Should().BeTrue();
    }

    [Fact]
    public void HasContent_WithoutContent_ShouldReturnFalse()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.HasContent.Should().BeFalse();
    }

    [Fact]
    public void Request_ShouldReturnUnderlyingHttpRequestMessage()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Put, "http://localhost/api/users");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Request.Should().BeSameAs(httpRequest);
    }

    [Fact]
    public void Scheme_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.Scheme = "https";

        // Assert
        request.Scheme.Should().Be("https");
    }

    [Fact]
    public void Host_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.Host = "api.example.com";

        // Assert
        request.Host.Should().Be("api.example.com");
    }

    [Fact]
    public void Port_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.Port = 8080;

        // Assert
        request.Port.Should().Be(8080);
    }

    [Fact]
    public void AbsolutePath_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.AbsolutePath = "/api/v2/users";

        // Assert
        request.AbsolutePath.Should().Be("/api/v2/users");
    }

    [Fact]
    public void Query_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.Query = "?page=1&size=10";

        // Assert
        request.Query.Should().Be("?page=1&size=10");
    }

    [Fact]
    public void ToHttpRequestMessage_ShouldUpdateUriWithModifiedProperties()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Scheme = "https";
        request.Host = "api.example.com";
        request.Port = 443;
        request.AbsolutePath = "/api/v2/users";
        request.Query = "?id=123";

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Scheme.Should().Be("https");
        result.RequestUri.Host.Should().Be("api.example.com");
        result.RequestUri.Port.Should().Be(443);
        result.RequestUri.AbsolutePath.Should().Be("/api/v2/users");
        result.RequestUri.Query.Should().Be("?id=123");
    }

    [Fact]
    public void ToHttpRequestMessage_ShouldReturnSameInstance()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.Should().BeSameAs(httpRequest);
    }

    [Fact]
    public void ToHttpRequestMessage_ShouldRemoveLeadingQuestionMarkFromQuery()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Query = "?param=value";

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        // UriBuilder handles the query properly
        result.RequestUri.Query.Should().Be("?param=value");
    }

    [Fact]
    public void ToHttpRequestMessage_WithQueryWithoutQuestionMark_ShouldHandleCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Query = "param=value";

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Query.Should().Be("?param=value");
    }

    [Fact]
    public void ToHttpRequestMessage_WithEmptyQuery_ShouldHandleCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Query = string.Empty;

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Query.Should().BeEmpty();
    }

    [Fact]
    public void ToHttpRequestMessage_WithNullQuery_ShouldHandleCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Query = null;

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Query.Should().BeEmpty();
    }

    [Fact]
    public void ToUri_ShouldReturnCorrectUri()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Scheme = "https";
        request.Host = "api.example.com";
        request.Port = 443;
        request.AbsolutePath = "/api/users";
        request.Query = "?page=1";

        // Act
        var result = request.ToUri();

        // Assert
        result.Should().Be("https://api.example.com/api/users?page=1");
    }

    [Fact]
    public void ToUri_WithNonDefaultPort_ShouldIncludePort()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Scheme = "http";
        request.Host = "localhost";
        request.Port = 8080;
        request.AbsolutePath = "/api";
        request.Query = string.Empty;

        // Act
        var result = request.ToUri();

        // Assert
        result.Should().Contain(":8080");
    }

    [Fact]
    public void ToString_ShouldReturnSameAsToUri()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var toUri = request.ToUri();
        var toString = request.ToString();

        // Assert
        toString.Should().Be(toUri);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("OPTIONS")]
    [InlineData("HEAD")]
    public void Method_ShouldBeExtractedCorrectly(string method)
    {
        // Arrange
        var httpMethod = new HttpMethod(method);
        var httpRequest = new HttpRequestMessage(httpMethod, "http://localhost/api");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Method.Should().Be(method);
    }

    [Fact]
    public void Constructor_WithComplexUri_ShouldExtractAllParts()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get,
            "https://api.example.com:8443/api/v1/users/123?include=orders&sort=desc#section");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Scheme.Should().Be("https");
        request.Host.Should().Be("api.example.com");
        request.Port.Should().Be(8443);
        request.AbsolutePath.Should().Be("/api/v1/users/123");
        request.Query.Should().Contain("include=orders");
        request.Query.Should().Contain("sort=desc");
    }

    [Fact]
    public void ToHttpRequestMessage_ShouldUpdateMethod()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.Method.Method.Should().Be(request.Method);
    }

    [Fact]
    public void HasContent_WithDefaultConstructor_ShouldReturnFalse()
    {
        // Arrange
        var request = new DownstreamRequest();

        // Act & Assert
        request.HasContent.Should().BeFalse();
    }

    [Fact]
    public void Headers_WithDefaultConstructor_ShouldThrowNullReferenceException()
    {
        // Arrange
        var request = new DownstreamRequest();

        // Act - The _request field is null, so accessing Headers throws
        var act = () => request.Headers;

        // Assert - Note: This tests current behavior; accessing Headers on default-constructed instance throws
        act.Should().Throw<NullReferenceException>();
    }

    [Fact]
    public void Request_WithDefaultConstructor_ShouldReturnNull()
    {
        // Arrange
        var request = new DownstreamRequest();

        // Act
        var innerRequest = request.Request;

        // Assert
        innerRequest.Should().BeNull();
    }

    [Fact]
    public void ToUri_WithQueryStartingWithQuestionMark_ShouldFormatCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Scheme = "http";
        request.Host = "localhost";
        request.Port = 80;
        request.AbsolutePath = "/api";
        request.Query = "?param=value";

        // Act
        var uri = request.ToUri();

        // Assert
        uri.Should().Contain("?param=value");
        uri.Should().NotContain("??"); // Should not have double question marks
    }

    [Fact]
    public void ToHttpRequestMessage_ShouldPreserveContent()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api");
        httpRequest.Content = new StringContent("test body");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.Content.Should().NotBeNull();
    }

    [Fact]
    public void ToHttpRequestMessage_ShouldPreserveHeaders()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        httpRequest.Headers.Add("Authorization", "Bearer token");
        httpRequest.Headers.Add("X-Custom", "value");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.Headers.Contains("Authorization").Should().BeTrue();
        result.Headers.Contains("X-Custom").Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithDefaultPort_ShouldExtractPortCorrectly()
    {
        // Arrange - HTTP default port 80
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Port.Should().Be(80);
    }

    [Fact]
    public void Constructor_WithDefaultHttpsPort_ShouldExtractPortCorrectly()
    {
        // Arrange - HTTPS default port 443
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "https://localhost/api");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Port.Should().Be(443);
    }

    [Fact]
    public void ToUri_WithDefaultHttpPort_ShouldNotIncludePort()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Port = 80;

        // Act
        var uri = request.ToUri();

        // Assert
        uri.Should().Be("http://localhost/api");
    }

    [Fact]
    public void ToUri_WithDefaultHttpsPort_ShouldNotIncludePort()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "https://localhost/api");
        var request = new DownstreamRequest(httpRequest);
        request.Scheme = "https";
        request.Port = 443;

        // Act
        var uri = request.ToUri();

        // Assert
        uri.Should().Be("https://localhost/api");
    }

    [Fact]
    public void ToHttpRequestMessage_CalledMultipleTimes_ShouldReturnSameInstance()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result1 = request.ToHttpRequestMessage();
        var result2 = request.ToHttpRequestMessage();

        // Assert
        result1.Should().BeSameAs(result2);
    }

    [Fact]
    public void Constructor_WithEncodedPath_ShouldExtractPathCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/users/test%40example.com");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.AbsolutePath.Should().Contain("test");
    }

    [Fact]
    public void Constructor_WithEncodedQuery_ShouldExtractQueryCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api?email=test%40example.com");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Query.Should().Contain("email=");
    }
}
