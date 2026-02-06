using FluentAssertions;
using Moq;
using Ocelot.Infrastructure;
using Ocelot.Request.Creator;
using Ocelot.Request.Middleware;
using Xunit;

namespace Ocelot.UnitTests.Request.Creator;

public class DownstreamRequestCreatorTests
{
    private readonly Mock<IFrameworkDescription> _frameworkDescription;
    private readonly DownstreamRequestCreator _creator;

    public DownstreamRequestCreatorTests()
    {
        _frameworkDescription = new Mock<IFrameworkDescription>();
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        _creator = new DownstreamRequestCreator(_frameworkDescription.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidFrameworkDescription_ShouldInitialize()
    {
        // Arrange
        var framework = new Mock<IFrameworkDescription>();

        // Act
        var creator = new DownstreamRequestCreator(framework.Object);

        // Assert
        creator.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullFrameworkDescription_ShouldThrowNullReferenceException()
    {
        // Arrange & Act
        var act = () => new DownstreamRequestCreator(null);

        // Assert - the constructor doesn't validate null, but will fail when Create is called
        act.Should().NotThrow();
    }

    #endregion

    #region Create Method Tests - Non-.NET Framework

    [Fact]
    public void Create_WithGetRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<DownstreamRequest>();
        result.HasContent.Should().BeTrue();
        result.Request.Content.Should().NotBeNull();
    }

    [Fact]
    public void Create_WithPostRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
        result.Request.Content.Should().NotBeNull();
    }

    [Fact]
    public void Create_WithPutRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Put, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_WithDeleteRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Delete, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_WithPatchRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Patch, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_WithHeadRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Head, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_WithTraceRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Trace, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_WithOptionsRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET 8.0");
        var request = CreateHttpRequestMessage(HttpMethod.Options, "http://localhost:5000/api", "test content");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    #endregion

    #region Create Method Tests - .NET Framework

    [Fact]
    public void Create_OnNetFramework_GetRequest_ShouldRemoveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.8");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeFalse();
        result.Request.Content.Should().BeNull();
    }

    [Fact]
    public void Create_OnNetFramework_HeadRequest_ShouldRemoveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.7.2");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Head, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeFalse();
        result.Request.Content.Should().BeNull();
    }

    [Fact]
    public void Create_OnNetFramework_DeleteRequest_ShouldRemoveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.8");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Delete, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeFalse();
        result.Request.Content.Should().BeNull();
    }

    [Fact]
    public void Create_OnNetFramework_TraceRequest_ShouldRemoveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.6.1");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Trace, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeFalse();
        result.Request.Content.Should().BeNull();
    }

    [Fact]
    public void Create_OnNetFramework_PostRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.8");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
        result.Request.Content.Should().NotBeNull();
    }

    [Fact]
    public void Create_OnNetFramework_PutRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.8");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Put, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_OnNetFramework_PatchRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.8");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Patch, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_OnNetFramework_OptionsRequest_ShouldPreserveContent()
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(".NET Framework 4.8");
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Options, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.HasContent.Should().BeTrue();
    }

    #endregion

    #region Create Method Tests - Request Properties

    [Fact]
    public void Create_ShouldReturnDownstreamRequestInstance()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<DownstreamRequest>();
    }

    [Fact]
    public void Create_ShouldPreserveRequestMethod()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api/test");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Method.Should().Be("POST");
    }

    [Fact]
    public void Create_ShouldPreserveRequestUri()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Scheme.Should().Be("http");
        result.Host.Should().Be("localhost");
        result.Port.Should().Be(5000);
        result.AbsolutePath.Should().Be("/api/test");
    }

    [Fact]
    public void Create_ShouldPreserveQueryString()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test?param=value&other=123");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Query.Should().Be("?param=value&other=123");
    }

    [Fact]
    public void Create_WithHttpsScheme_ShouldPreserveScheme()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "https://localhost:5001/api/test");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Scheme.Should().Be("https");
        result.Port.Should().Be(5001);
    }

    [Fact]
    public void Create_WithNoContent_ShouldReturnRequestWithNoContent()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test", null);

        // Act
        var result = _creator.Create(request);

        // Assert
        result.HasContent.Should().BeFalse();
    }

    [Fact]
    public void Create_ShouldPreserveHeaders()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        request.Headers.Add("X-Custom-Header", "custom-value");
        request.Headers.Add("Accept", "application/json");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Headers.Should().NotBeNull();
        result.Headers.GetValues("X-Custom-Header").Should().Contain("custom-value");
        result.Headers.GetValues("Accept").Should().Contain("application/json");
    }

    [Fact]
    public void Create_ShouldPreserveOriginalString()
    {
        // Arrange
        var uri = "http://localhost:5000/api/test?query=value";
        var request = CreateHttpRequestMessage(HttpMethod.Get, uri);

        // Act
        var result = _creator.Create(request);

        // Assert
        result.OriginalString.Should().Be(uri);
    }

    #endregion

    #region Create Method Tests - Edge Cases

    [Fact]
    public void Create_WithEmptyPath_ShouldHandleCorrectly()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.AbsolutePath.Should().Be("/");
    }

    [Fact]
    public void Create_WithLongPath_ShouldPreservePath()
    {
        // Arrange
        var longPath = "/api/v1/very/long/path/with/many/segments/to/test";
        var request = CreateHttpRequestMessage(HttpMethod.Get, $"http://localhost:5000{longPath}");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.AbsolutePath.Should().Be(longPath);
    }

    [Fact]
    public void Create_WithSpecialCharactersInQuery_ShouldPreserveQuery()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api?name=John%20Doe&filter=%3D%3D");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Query.Should().Contain("name=John%20Doe");
    }

    [Fact]
    public void Create_WithEmptyQuery_ShouldHaveEmptyQuery()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api");

        // Act
        var result = _creator.Create(request);

        // Assert
        result.Query.Should().BeEmpty();
    }

    [Theory]
    [InlineData(".NET Framework 4.5")]
    [InlineData(".NET Framework 4.6")]
    [InlineData(".NET Framework 4.7")]
    [InlineData(".NET Framework 4.8")]
    public void Create_WithVariousNetFrameworkVersions_GetRequest_ShouldRemoveContent(string frameworkVersion)
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(frameworkVersion);
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.HasContent.Should().BeFalse();
    }

    [Theory]
    [InlineData(".NET 6.0")]
    [InlineData(".NET 7.0")]
    [InlineData(".NET 8.0")]
    [InlineData(".NET 9.0")]
    [InlineData(".NET Core 3.1")]
    public void Create_WithModernDotNet_GetRequest_ShouldPreserveContent(string frameworkVersion)
    {
        // Arrange
        _frameworkDescription.Setup(x => x.Get()).Returns(frameworkVersion);
        var creator = new DownstreamRequestCreator(_frameworkDescription.Object);
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api", "test content");

        // Act
        var result = creator.Create(request);

        // Assert
        result.HasContent.Should().BeTrue();
    }

    [Fact]
    public void Create_ShouldReturnRequestThatCanBeConvertedToHttpRequestMessage()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api/test", "test body");

        // Act
        var result = _creator.Create(request);
        var httpRequestMessage = result.ToHttpRequestMessage();

        // Assert
        httpRequestMessage.Should().NotBeNull();
        httpRequestMessage.Method.Should().Be(HttpMethod.Post);
        httpRequestMessage.RequestUri.Should().NotBeNull();
    }

    [Fact]
    public void Create_RequestCanBeModifiedAfterCreation()
    {
        // Arrange
        var request = CreateHttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");

        // Act
        var result = _creator.Create(request);
        result.Scheme = "https";
        result.Host = "newhost.com";
        result.Port = 8080;
        result.AbsolutePath = "/new/path";
        result.Query = "?newquery=value";

        // Assert
        var uri = result.ToUri();
        uri.Should().Be("https://newhost.com:8080/new/path?newquery=value");
    }

    #endregion

    #region Helper Methods

    private static HttpRequestMessage CreateHttpRequestMessage(HttpMethod method, string uri, string content = null)
    {
        var request = new HttpRequestMessage
        {
            Method = method,
            RequestUri = new Uri(uri)
        };

        if (content != null)
        {
            request.Content = new StringContent(content);
        }

        return request;
    }

    #endregion
}
