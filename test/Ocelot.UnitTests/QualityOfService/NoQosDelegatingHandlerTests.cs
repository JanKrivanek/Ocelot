using FluentAssertions;
using Ocelot.QualityOfService;
using Xunit;

namespace Ocelot.UnitTests.QualityOfService;

public class NoQosDelegatingHandlerTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Arrange & Act
        var handler = new NoQosDelegatingHandler();

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldInheritFromDelegatingHandler()
    {
        // Arrange & Act
        var handler = new NoQosDelegatingHandler();

        // Assert
        handler.Should().BeAssignableTo<DelegatingHandler>();
    }

    #endregion

    #region InnerHandler Tests

    [Fact]
    public void InnerHandler_WhenNotSet_ShouldBeNull()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();

        // Act
        var innerHandler = handler.InnerHandler;

        // Assert
        innerHandler.Should().BeNull();
    }

    [Fact]
    public void InnerHandler_WhenSet_ShouldReturnSetValue()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        var innerHandler = new HttpClientHandler();

        // Act
        handler.InnerHandler = innerHandler;

        // Assert
        handler.InnerHandler.Should().Be(innerHandler);
    }

    [Fact]
    public void InnerHandler_CanBeChained()
    {
        // Arrange
        var outerHandler = new NoQosDelegatingHandler();
        var middleHandler = new NoQosDelegatingHandler();
        var innerHandler = new HttpClientHandler();

        // Act
        outerHandler.InnerHandler = middleHandler;
        middleHandler.InnerHandler = innerHandler;

        // Assert
        outerHandler.InnerHandler.Should().Be(middleHandler);
        middleHandler.InnerHandler.Should().Be(innerHandler);
    }

    #endregion

    #region SendAsync Tests

    [Fact]
    public async Task SendAsync_WithInnerHandler_ShouldDelegateToInnerHandler()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        var mockHandler = new TestableHttpMessageHandler();
        handler.InnerHandler = mockHandler;

        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        mockHandler.WasCalled.Should().BeTrue();
        response.Should().NotBeNull();
    }

    [Fact]
    public async Task SendAsync_WithInnerHandler_ShouldPassThroughRequest()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        var mockHandler = new TestableHttpMessageHandler();
        handler.InnerHandler = mockHandler;

        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5000/api/products");
        request.Headers.Add("X-Custom-Header", "test-value");

        // Act
        await client.SendAsync(request);

        // Assert
        mockHandler.LastRequest.Method.Should().Be(HttpMethod.Post);
        mockHandler.LastRequest.RequestUri.Should().Be(new Uri("http://localhost:5000/api/products"));
        mockHandler.LastRequest.Headers.GetValues("X-Custom-Header").Should().Contain("test-value");
    }

    [Fact]
    public async Task SendAsync_WithInnerHandler_ShouldReturnResponse()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        var expectedResponse = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent("test response")
        };
        var mockHandler = new TestableHttpMessageHandler(expectedResponse);
        handler.InnerHandler = mockHandler;

        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("test response");
    }

    [Fact]
    public async Task SendAsync_WithCancellationToken_ShouldPassThroughCancellationToken()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        var mockHandler = new TestableHttpMessageHandler();
        handler.InnerHandler = mockHandler;

        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var cancellationToken = new CancellationTokenSource().Token;

        // Act
        await client.SendAsync(request, cancellationToken);

        // Assert
        mockHandler.LastCancellationToken.Should().NotBe(CancellationToken.None);
    }

    [Fact]
    public async Task SendAsync_WithCancelledToken_ShouldThrowTaskCanceledException()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        var mockHandler = new TestableHttpMessageHandler();
        handler.InnerHandler = mockHandler;

        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/test");
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act
        var act = async () => await client.SendAsync(request, cts.Token);

        // Assert
        await act.Should().ThrowAsync<TaskCanceledException>();
    }

    #endregion

    #region Disposal Tests

    [Fact]
    public void Dispose_ShouldNotThrow()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();

        // Act
        var act = () => handler.Dispose();

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Dispose_WithInnerHandler_ShouldNotThrow()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        handler.InnerHandler = new HttpClientHandler();

        // Act
        var act = () => handler.Dispose();

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Dispose_MultipleTimes_ShouldNotThrow()
    {
        // Arrange
        var handler = new NoQosDelegatingHandler();
        handler.InnerHandler = new HttpClientHandler();

        // Act
        var act = () =>
        {
            handler.Dispose();
            handler.Dispose();
        };

        // Assert
        act.Should().NotThrow();
    }

    #endregion

    #region Multiple Instance Tests

    [Fact]
    public void MultipleInstances_ShouldBeIndependent()
    {
        // Arrange
        var handler1 = new NoQosDelegatingHandler();
        var handler2 = new NoQosDelegatingHandler();
        var innerHandler1 = new HttpClientHandler();
        var innerHandler2 = new HttpClientHandler();

        // Act
        handler1.InnerHandler = innerHandler1;
        handler2.InnerHandler = innerHandler2;

        // Assert
        handler1.Should().NotBeSameAs(handler2);
        handler1.InnerHandler.Should().NotBeSameAs(handler2.InnerHandler);
    }

    #endregion

    #region Helper Classes

    private class TestableHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;

        public bool WasCalled { get; private set; }
        public HttpRequestMessage LastRequest { get; private set; }
        public CancellationToken LastCancellationToken { get; private set; }

        public TestableHttpMessageHandler()
            : this(new HttpResponseMessage(System.Net.HttpStatusCode.OK))
        {
        }

        public TestableHttpMessageHandler(HttpResponseMessage response)
        {
            _response = response;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            WasCalled = true;
            LastRequest = request;
            LastCancellationToken = cancellationToken;

            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(_response);
        }
    }

    #endregion
}
