using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Infrastructure;
using Ocelot.Infrastructure.RequestData;
using Ocelot.Middleware;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure;

/// <summary>
/// Tests for the Placeholders class.
/// </summary>
public class PlaceholdersTests
{
    private readonly Mock<IBaseUrlFinder> _baseUrlFinder;
    private readonly Mock<IRequestScopedDataRepository> _repo;
    private readonly Mock<IHttpContextAccessor> _contextAccessor;
    private readonly Placeholders _placeholders;

    public PlaceholdersTests()
    {
        _baseUrlFinder = new Mock<IBaseUrlFinder>();
        _repo = new Mock<IRequestScopedDataRepository>();
        _contextAccessor = new Mock<IHttpContextAccessor>();
        _placeholders = new Placeholders(_baseUrlFinder.Object, _repo.Object, _contextAccessor.Object);
    }

    #region Constants Tests

    [Fact]
    public void OpeningBrace_Constant_ShouldBeCorrect()
    {
        // Assert
        Placeholders.OpeningBrace.Should().Be('{');
    }

    [Fact]
    public void ClosingBrace_Constant_ShouldBeCorrect()
    {
        // Assert
        Placeholders.ClosingBrace.Should().Be('}');
    }

    #endregion

    #region Get(string key) Tests

    [Fact]
    public void Get_BaseUrl_ShouldReturnBaseUrlFromFinder()
    {
        // Arrange
        const string expectedBaseUrl = "https://api.example.com";
        _baseUrlFinder.Setup(x => x.Find()).Returns(expectedBaseUrl);

        // Act
        var result = _placeholders.Get("{BaseUrl}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(expectedBaseUrl);
    }

    [Fact]
    public void Get_TraceId_WhenFound_ShouldReturnTraceId()
    {
        // Arrange
        const string expectedTraceId = "abc-123-trace";
        _repo.Setup(x => x.Get<string>("TraceId"))
            .Returns(new OkResponse<string>(expectedTraceId));

        // Act
        var result = _placeholders.Get("{TraceId}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(expectedTraceId);
    }

    [Fact]
    public void Get_TraceId_WhenNotFound_ShouldReturnError()
    {
        // Arrange
        _repo.Setup(x => x.Get<string>("TraceId"))
            .Returns(new ErrorResponse<string>(new CannotFindDataError("TraceId not found")));

        // Act
        var result = _placeholders.Get("{TraceId}");

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_RemoteIpAddress_WhenAvailable_ShouldReturnIpAddress()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("192.168.1.100");
        _contextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _placeholders.Get("{RemoteIpAddress}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("192.168.1.100");
    }

    [Fact]
    public void Get_RemoteIpAddress_WhenIpv6_ShouldReturnIpv6Address()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.IPv6Loopback;
        _contextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _placeholders.Get("{RemoteIpAddress}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("::1");
    }

    [Fact]
    public void Get_RemoteIpAddress_WhenExceptionThrown_ShouldReturnError()
    {
        // Arrange
        _contextAccessor.Setup(x => x.HttpContext).Throws(new InvalidOperationException());

        // Act
        var result = _placeholders.Get("{RemoteIpAddress}");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindPlaceholderError>();
    }

    [Fact]
    public void Get_UpstreamHost_WhenHostHeaderExists_ShouldReturnHost()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["Host"] = "www.example.com";
        _contextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _placeholders.Get("{UpstreamHost}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("www.example.com");
    }

    [Fact]
    public void Get_UpstreamHost_WhenHostHeaderMissing_ShouldReturnError()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _contextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _placeholders.Get("{UpstreamHost}");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindPlaceholderError>();
    }

    [Fact]
    public void Get_UpstreamHost_WhenExceptionThrown_ShouldReturnError()
    {
        // Arrange
        _contextAccessor.Setup(x => x.HttpContext).Throws(new InvalidOperationException());

        // Act
        var result = _placeholders.Get("{UpstreamHost}");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindPlaceholderError>();
    }

    [Fact]
    public void Get_UnknownPlaceholder_ShouldReturnError()
    {
        // Arrange & Act
        var result = _placeholders.Get("{UnknownPlaceholder}");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindPlaceholderError>();
    }

    [Fact]
    public void Get_EmptyKey_ShouldReturnError()
    {
        // Arrange & Act
        var result = _placeholders.Get("");

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_NullKey_ShouldThrowOrReturnError()
    {
        // Arrange & Act
        // Note: The Get method with null may throw or return error depending on implementation
        // Since Dictionary.TryGetValue with null throws ArgumentNullException
        Action act = () => _placeholders.Get(null);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region Get(string key, DownstreamRequest request) Tests

    [Fact]
    public void Get_DownstreamBaseUrl_HttpPort80_ShouldReturnUrlWithoutPort()
    {
        // Arrange
        var request = CreateDownstreamRequest("http", "api.example.com", 80);

        // Act
        var result = _placeholders.Get("{DownstreamBaseUrl}", request);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("http://api.example.com/");
    }

    [Fact]
    public void Get_DownstreamBaseUrl_HttpsPort443_ShouldReturnUrlWithoutPort()
    {
        // Arrange
        var request = CreateDownstreamRequest("https", "api.example.com", 443);

        // Act
        var result = _placeholders.Get("{DownstreamBaseUrl}", request);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("https://api.example.com/");
    }

    [Fact]
    public void Get_DownstreamBaseUrl_CustomPort_ShouldReturnUrlWithPort()
    {
        // Arrange
        var request = CreateDownstreamRequest("http", "api.example.com", 8080);

        // Act
        var result = _placeholders.Get("{DownstreamBaseUrl}", request);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("http://api.example.com:8080/");
    }

    [Fact]
    public void Get_DownstreamBaseUrl_HttpsWithNonStandardPort_ShouldReturnUrlWithPort()
    {
        // Arrange
        var request = CreateDownstreamRequest("https", "api.example.com", 8443);

        // Act
        var result = _placeholders.Get("{DownstreamBaseUrl}", request);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("https://api.example.com:8443/");
    }

    [Fact]
    public void Get_UnknownRequestPlaceholder_ShouldReturnError()
    {
        // Arrange
        var request = CreateDownstreamRequest("http", "api.example.com", 80);

        // Act
        var result = _placeholders.Get("{UnknownRequestPlaceholder}", request);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindPlaceholderError>();
    }

    #endregion

    #region Add Tests

    [Fact]
    public void Add_NewPlaceholder_ShouldSucceed()
    {
        // Arrange
        Func<Response<string>> func = () => new OkResponse<string>("custom-value");

        // Act
        var result = _placeholders.Add("{CustomPlaceholder}", func);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Add_NewPlaceholder_ShouldBeRetrievable()
    {
        // Arrange
        const string customValue = "custom-value";
        Func<Response<string>> func = () => new OkResponse<string>(customValue);
        _placeholders.Add("{CustomPlaceholder}", func);

        // Act
        var result = _placeholders.Get("{CustomPlaceholder}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(customValue);
    }

    [Fact]
    public void Add_DuplicatePlaceholder_ShouldReturnError()
    {
        // Arrange
        Func<Response<string>> func = () => new OkResponse<string>("value");
        _placeholders.Add("{CustomPlaceholder}", func);

        // Act
        var result = _placeholders.Add("{CustomPlaceholder}", func);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotAddPlaceholderError>();
    }

    [Fact]
    public void Add_ExistingBuiltInPlaceholder_ShouldReturnError()
    {
        // Arrange
        Func<Response<string>> func = () => new OkResponse<string>("override-value");

        // Act
        var result = _placeholders.Add("{BaseUrl}", func);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotAddPlaceholderError>();
    }

    [Fact]
    public void Add_PlaceholderThatReturnsError_ShouldStillBeAddable()
    {
        // Arrange
        Func<Response<string>> func = () => new ErrorResponse<string>(new CouldNotFindPlaceholderError("error"));

        // Act
        var addResult = _placeholders.Add("{ErrorPlaceholder}", func);

        // Assert
        addResult.IsError.Should().BeFalse();
    }

    [Fact]
    public void Add_PlaceholderThatReturnsError_WhenRetrieved_ShouldReturnError()
    {
        // Arrange
        Func<Response<string>> func = () => new ErrorResponse<string>(new CouldNotFindPlaceholderError("error"));
        _placeholders.Add("{ErrorPlaceholder}", func);

        // Act
        var getResult = _placeholders.Get("{ErrorPlaceholder}");

        // Assert
        getResult.IsError.Should().BeTrue();
    }

    #endregion

    #region Remove Tests

    [Fact]
    public void Remove_ExistingPlaceholder_ShouldSucceed()
    {
        // Arrange
        Func<Response<string>> func = () => new OkResponse<string>("value");
        _placeholders.Add("{CustomPlaceholder}", func);

        // Act
        var result = _placeholders.Remove("{CustomPlaceholder}");

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Remove_ExistingPlaceholder_ShouldNoLongerBeRetrievable()
    {
        // Arrange
        Func<Response<string>> func = () => new OkResponse<string>("value");
        _placeholders.Add("{CustomPlaceholder}", func);
        _placeholders.Remove("{CustomPlaceholder}");

        // Act
        var result = _placeholders.Get("{CustomPlaceholder}");

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Remove_NonExistingPlaceholder_ShouldReturnError()
    {
        // Arrange & Act
        var result = _placeholders.Remove("{NonExistingPlaceholder}");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotRemovePlaceholderError>();
    }

    [Fact]
    public void Remove_BuiltInPlaceholder_ShouldSucceed()
    {
        // Arrange - {BaseUrl} is a built-in placeholder
        // Act
        var result = _placeholders.Remove("{BaseUrl}");

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Remove_BuiltInPlaceholder_ShouldNoLongerBeRetrievable()
    {
        // Arrange
        _placeholders.Remove("{BaseUrl}");

        // Act
        var result = _placeholders.Get("{BaseUrl}");

        // Assert
        result.IsError.Should().BeTrue();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Get_RemoteIpAddress_WhenHttpContextIsNull_ShouldReturnError()
    {
        // Arrange
        _contextAccessor.Setup(x => x.HttpContext).Returns((HttpContext)null);

        // Act
        var result = _placeholders.Get("{RemoteIpAddress}");

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_UpstreamHost_WhenHttpContextIsNull_ShouldReturnError()
    {
        // Arrange
        _contextAccessor.Setup(x => x.HttpContext).Returns((HttpContext)null);

        // Act
        var result = _placeholders.Get("{UpstreamHost}");

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_MultipleHostHeaders_ShouldReturnFirstValue()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["Host"] = new Microsoft.Extensions.Primitives.StringValues(new[] { "first.example.com", "second.example.com" });
        _contextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _placeholders.Get("{UpstreamHost}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("first.example.com");
    }

    #endregion

    #region Helper Methods

    private static DownstreamRequest CreateDownstreamRequest(string scheme, string host, int port)
    {
        var httpRequestMessage = new HttpRequestMessage
        {
            RequestUri = new Uri($"{scheme}://{host}:{port}/api/values")
        };
        return new DownstreamRequest(httpRequestMessage);
    }

    #endregion
}
