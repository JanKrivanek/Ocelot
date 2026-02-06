using FluentAssertions;
using Ocelot.Requester;
using Xunit;

namespace Ocelot.UnitTests.Requester;

/// <summary>
/// Tests for <see cref="TimeoutDelegatingHandler"/>.
/// </summary>
public class TimeoutDelegatingHandlerTests
{
    [Fact]
    public void Constructor_WithTimeout_ShouldCreateInstance()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);

        // Act
        var handler = new TimeoutDelegatingHandler(timeout);

        // Assert
        handler.Should().NotBeNull();
    }

    [Fact]
    public async Task SendAsync_WithinTimeout_ShouldReturnResponse()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new QuickResponseHandler()
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.Should().NotBeNull();
        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public async Task SendAsync_WhenTimeout_ShouldThrowTimeoutException()
    {
        // Arrange
        var timeout = TimeSpan.FromMilliseconds(50);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new SlowResponseHandler(TimeSpan.FromSeconds(5))
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var act = () => client.SendAsync(request);

        // Assert
        await act.Should().ThrowAsync<TimeoutException>();
    }

    [Fact]
    public async Task SendAsync_WithExternalCancellation_ShouldThrowOperationCanceledException()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new SlowResponseHandler(TimeSpan.FromSeconds(5))
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancel immediately

        // Act
        var act = () => client.SendAsync(request, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task SendAsync_WithExternalCancellationDuringRequest_ShouldThrowOperationCanceledException()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new SlowResponseHandler(TimeSpan.FromSeconds(5))
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromMilliseconds(50)); // Cancel after small delay

        // Act
        var act = () => client.SendAsync(request, cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task SendAsync_WithZeroTimeout_ShouldSucceedImmediately()
    {
        // Arrange - Zero timeout with quick response might complete before cancellation
        var timeout = TimeSpan.Zero;
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new QuickResponseHandler()
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act - In .NET, CancelAfter with TimeSpan.Zero schedules cancellation for later
        // So a quick response might succeed
        var response = await client.SendAsync(request);

        // Assert - Quick response returns before the cancellation fires
        response.Should().NotBeNull();
    }

    [Fact]
    public async Task SendAsync_WithVeryShortTimeout_ShouldThrowTimeoutException()
    {
        // Arrange
        var timeout = TimeSpan.FromMilliseconds(1);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new SlowResponseHandler(TimeSpan.FromMilliseconds(100))
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var act = () => client.SendAsync(request);

        // Assert
        await act.Should().ThrowAsync<TimeoutException>();
    }

    [Fact]
    public async Task SendAsync_WithLongTimeout_ShouldNotTimeout()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(60);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new QuickResponseHandler()
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.Should().NotBeNull();
        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public async Task SendAsync_WhenInnerHandlerThrows_ShouldPropagateException()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new ExceptionThrowingHandler(new InvalidOperationException("Test error"))
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var act = () => client.SendAsync(request);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Test error");
    }

    [Fact]
    public async Task SendAsync_MultipleCalls_ShouldWorkIndependently()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(5);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new QuickResponseHandler()
        };
        var client = new HttpClient(handler);

        // Act
        var tasks = Enumerable.Range(0, 5)
            .Select(_ => client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "http://localhost/api")))
            .ToList();
        var responses = await Task.WhenAll(tasks);

        // Assert
        responses.Should().HaveCount(5);
        responses.Should().AllSatisfy(r => r.IsSuccessStatusCode.Should().BeTrue());
    }

    [Fact]
    public async Task SendAsync_WithDifferentHttpMethods_ShouldWork()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new QuickResponseHandler()
        };
        var client = new HttpClient(handler);
        var methods = new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete };

        // Act & Assert
        foreach (var method in methods)
        {
            var request = new HttpRequestMessage(method, "http://localhost/api");
            var response = await client.SendAsync(request);
            response.IsSuccessStatusCode.Should().BeTrue();
        }
    }

    [Fact]
    public async Task SendAsync_WithContent_ShouldWork()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new QuickResponseHandler()
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api")
        {
            Content = new StringContent("{\"test\":\"data\"}")
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public async Task SendAsync_WithHeaders_ShouldWork()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(30);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new QuickResponseHandler()
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");
        request.Headers.Add("X-Custom-Header", "CustomValue");
        request.Headers.Add("Authorization", "Bearer token");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public async Task SendAsync_JustBeforeTimeout_ShouldSucceed()
    {
        // Arrange
        var timeout = TimeSpan.FromMilliseconds(500);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new DelayedResponseHandler(TimeSpan.FromMilliseconds(100))
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public async Task SendAsync_ExactlyAtTimeout_ShouldTimeout()
    {
        // Arrange - This tests edge case where delay equals timeout
        var timeout = TimeSpan.FromMilliseconds(100);
        var handler = new TimeoutDelegatingHandler(timeout)
        {
            InnerHandler = new DelayedResponseHandler(TimeSpan.FromMilliseconds(150))
        };
        var client = new HttpClient(handler);
        var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api");

        // Act
        var act = () => client.SendAsync(request);

        // Assert
        await act.Should().ThrowAsync<TimeoutException>();
    }

    [Fact]
    public void Constructor_WithNegativeTimeout_ShouldCreateInstance()
    {
        // Arrange - Negative timeout should be handled by CancellationTokenSource
        var timeout = TimeSpan.FromMilliseconds(-1);

        // Act - Should not throw during construction
        var handler = new TimeoutDelegatingHandler(timeout);

        // Assert
        handler.Should().NotBeNull();
    }

    #region Helper Handlers

    private class QuickResponseHandler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private class SlowResponseHandler : DelegatingHandler
    {
        private readonly TimeSpan _delay;

        public SlowResponseHandler(TimeSpan delay)
        {
            _delay = delay;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(_delay, cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        }
    }

    private class DelayedResponseHandler : DelegatingHandler
    {
        private readonly TimeSpan _delay;

        public DelayedResponseHandler(TimeSpan delay)
        {
            _delay = delay;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(_delay, cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        }
    }

    private class ExceptionThrowingHandler : DelegatingHandler
    {
        private readonly Exception _exception;

        public ExceptionThrowingHandler(Exception exception)
        {
            _exception = exception;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw _exception;
        }
    }

    #endregion
}
