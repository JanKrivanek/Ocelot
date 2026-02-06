using FluentAssertions;
using Ocelot.Request.Middleware;
using Xunit;

namespace Ocelot.UnitTests.Request.Middleware;

public class DownstreamRequestTests
{
    #region Constructor Tests

    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Arrange & Act
        var request = new DownstreamRequest();

        // Assert
        request.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithHttpRequestMessage_ShouldInitializeProperties()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test?param=value");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Should().NotBeNull();
        request.Method.Should().Be("GET");
        request.Scheme.Should().Be("http");
        request.Host.Should().Be("localhost");
        request.Port.Should().Be(5000);
        request.AbsolutePath.Should().Be("/api/test");
        request.Query.Should().Be("?param=value");
    }

    [Fact]
    public void Constructor_WithHttpRequestMessage_ShouldStoreOriginalString()
    {
        // Arrange
        var uri = "http://localhost:5000/api/test?param=value";
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, uri);

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.OriginalString.Should().Be(uri);
    }

    [Fact]
    public void Constructor_WithHttpRequestMessage_ShouldPreserveRequest()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api/test");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Request.Should().BeSameAs(httpRequest);
    }

    #endregion

    #region Properties Tests

    [Fact]
    public void Method_ShouldReturnHttpMethod()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api");
        var request = new DownstreamRequest(httpRequest);

        // Act & Assert
        request.Method.Should().Be("POST");
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public void Method_WithDifferentHttpMethods_ShouldReturnCorrectMethod(string method)
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(new HttpMethod(method), "http://localhost:5000/api");
        var request = new DownstreamRequest(httpRequest);

        // Act & Assert
        request.Method.Should().Be(method);
    }

    [Fact]
    public void Scheme_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");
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
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.Host = "newhost.com";

        // Assert
        request.Host.Should().Be("newhost.com");
    }

    [Fact]
    public void Port_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");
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
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.AbsolutePath = "/new/path";

        // Assert
        request.AbsolutePath.Should().Be("/new/path");
    }

    [Fact]
    public void Query_ShouldBeSettable()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.Query = "?newparam=newvalue";

        // Assert
        request.Query.Should().Be("?newparam=newvalue");
    }

    [Fact]
    public void Headers_ShouldReturnRequestHeaders()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");
        httpRequest.Headers.Add("X-Custom-Header", "custom-value");
        var request = new DownstreamRequest(httpRequest);

        // Act & Assert
        request.Headers.Should().NotBeNull();
        request.Headers.GetValues("X-Custom-Header").Should().Contain("custom-value");
    }

    [Fact]
    public void HasContent_WithContent_ShouldReturnTrue()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api")
        {
            Content = new StringContent("test body")
        };
        var request = new DownstreamRequest(httpRequest);

        // Act & Assert
        request.HasContent.Should().BeTrue();
    }

    [Fact]
    public void HasContent_WithoutContent_ShouldReturnFalse()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");
        var request = new DownstreamRequest(httpRequest);

        // Act & Assert
        request.HasContent.Should().BeFalse();
    }

    [Fact]
    public void HasContent_WithNullContent_ShouldReturnFalse()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api")
        {
            Content = null
        };
        var request = new DownstreamRequest(httpRequest);

        // Act & Assert
        request.HasContent.Should().BeFalse();
    }

    #endregion

    #region ToHttpRequestMessage Tests

    [Fact]
    public void ToHttpRequestMessage_ShouldReturnConfiguredRequest()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.Should().NotBeNull();
        result.Method.Should().Be(HttpMethod.Get);
        result.RequestUri.Should().NotBeNull();
    }

    [Fact]
    public void ToHttpRequestMessage_AfterModification_ShouldReflectChanges()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Modify properties
        request.Scheme = "https";
        request.Host = "newhost.com";
        request.Port = 8443;
        request.AbsolutePath = "/new/path";
        request.Query = "?new=query";

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Scheme.Should().Be("https");
        result.RequestUri.Host.Should().Be("newhost.com");
        result.RequestUri.Port.Should().Be(8443);
        result.RequestUri.AbsolutePath.Should().Be("/new/path");
        result.RequestUri.Query.Should().Be("?new=query");
    }

    [Fact]
    public void ToHttpRequestMessage_ShouldReturnSameInstance()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.Should().BeSameAs(httpRequest);
    }

    [Fact]
    public void ToHttpRequestMessage_WithQueryStartingWithQuestionMark_ShouldRemoveLeadingQuestionMark()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);
        request.Query = "?param=value";

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Query.Should().Be("?param=value");
    }

    [Fact]
    public void ToHttpRequestMessage_WithEmptyQuery_ShouldHandleCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);
        request.Query = "";

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Query.Should().BeEmpty();
    }

    [Fact]
    public void ToHttpRequestMessage_WithNullQuery_ShouldHandleCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);
        request.Query = null;

        // Act
        var result = request.ToHttpRequestMessage();

        // Assert
        result.RequestUri.Query.Should().BeEmpty();
    }

    #endregion

    #region ToUri Tests

    [Fact]
    public void ToUri_ShouldReturnFullUri()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test?param=value");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToUri();

        // Assert
        result.Should().Be("http://localhost:5000/api/test?param=value");
    }

    [Fact]
    public void ToUri_AfterModification_ShouldReflectChanges()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        request.Scheme = "https";
        request.Host = "example.com";
        request.Port = 443;
        request.AbsolutePath = "/new/endpoint";
        request.Query = "?key=value";

        // Act
        var result = request.ToUri();

        // Assert
        result.Should().Be("https://example.com/new/endpoint?key=value");
    }

    [Fact]
    public void ToUri_WithDefaultHttpPort_ShouldNotIncludePort()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");
        var request = new DownstreamRequest(httpRequest);
        request.Scheme = "http";
        request.Port = 80;

        // Act
        var result = request.ToUri();

        // Assert
        result.Should().Be("http://localhost/api/test");
    }

    [Fact]
    public void ToUri_WithDefaultHttpsPort_ShouldNotIncludePort()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "https://localhost/api/test");
        var request = new DownstreamRequest(httpRequest);
        request.Scheme = "https";
        request.Port = 443;

        // Act
        var result = request.ToUri();

        // Assert
        result.Should().Be("https://localhost/api/test");
    }

    [Fact]
    public void ToUri_WithNonStandardPort_ShouldIncludePort()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:8080/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToUri();

        // Assert
        result.Should().Contain(":8080");
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_ShouldReturnUri()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test?param=value");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result = request.ToString();

        // Assert
        result.Should().Be("http://localhost:5000/api/test?param=value");
    }

    [Fact]
    public void ToString_ShouldBeSameAsToUri()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test?param=value");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var toStringResult = request.ToString();
        var toUriResult = request.ToUri();

        // Assert
        toStringResult.Should().Be(toUriResult);
    }

    #endregion

    #region Edge Cases Tests

    [Fact]
    public void Constructor_WithHttps_ShouldParseCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "https://secure.example.com:8443/api/test");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Scheme.Should().Be("https");
        request.Host.Should().Be("secure.example.com");
        request.Port.Should().Be(8443);
    }

    [Fact]
    public void Constructor_WithComplexQuery_ShouldParseCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api?key1=value1&key2=value2&key3=value%20with%20spaces");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Query.Should().Contain("key1=value1");
        request.Query.Should().Contain("key2=value2");
        request.Query.Should().Contain("key3=value%20with%20spaces");
    }

    [Fact]
    public void Constructor_WithEncodedPath_ShouldPreservePath()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/path%20with%20spaces/test");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.AbsolutePath.Should().Contain("/api/path");
    }

    [Fact]
    public void Constructor_WithRootPath_ShouldHandleCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.AbsolutePath.Should().Be("/");
    }

    [Fact]
    public void Constructor_WithNoPath_ShouldHandleCorrectly()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000");

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.AbsolutePath.Should().Be("/");
    }

    [Fact]
    public void MultipleModifications_ShouldAllBeReflected()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Act - multiple modifications
        request.Scheme = "https";
        request.Host = "api.example.com";
        request.Port = 443;
        request.AbsolutePath = "/v2/products";
        request.Query = "?category=electronics&limit=10";

        // Assert
        var uri = request.ToUri();
        uri.Should().Contain("https://");
        uri.Should().Contain("api.example.com");
        uri.Should().Contain("/v2/products");
        uri.Should().Contain("category=electronics");
        uri.Should().Contain("limit=10");
    }

    [Fact]
    public void Request_WithContent_ShouldPreserveContent()
    {
        // Arrange
        var content = new StringContent("test body content");
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api/test")
        {
            Content = content
        };

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.HasContent.Should().BeTrue();
        request.Request.Content.Should().BeSameAs(content);
    }

    [Fact]
    public void Headers_CanBeAddedToRequest()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Act
        request.Headers.Add("X-Request-Id", "12345");
        request.Headers.Add("Authorization", "Bearer token123");

        // Assert
        request.Headers.GetValues("X-Request-Id").Should().Contain("12345");
        request.Headers.GetValues("Authorization").Should().Contain("Bearer token123");
    }

    [Fact]
    public void ToHttpRequestMessage_MultipleCalls_ShouldReturnSameInstance()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var request = new DownstreamRequest(httpRequest);

        // Act
        var result1 = request.ToHttpRequestMessage();
        var result2 = request.ToHttpRequestMessage();

        // Assert
        result1.Should().BeSameAs(result2);
    }

    [Theory]
    [InlineData("http", 80)]
    [InlineData("https", 443)]
    [InlineData("http", 8080)]
    [InlineData("https", 8443)]
    public void Constructor_WithVariousSchemeAndPortCombinations_ShouldParseCorrectly(string scheme, int port)
    {
        // Arrange
        var uri = $"{scheme}://localhost:{port}/api/test";
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, uri);

        // Act
        var request = new DownstreamRequest(httpRequest);

        // Assert
        request.Scheme.Should().Be(scheme);
        request.Port.Should().Be(port);
    }

    #endregion
}
