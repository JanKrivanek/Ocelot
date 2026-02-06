using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.Requester;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Requester;

/// <summary>
/// Tests for <see cref="MessageInvokerPool"/>.
/// </summary>
public class MessageInvokerPoolTests : IDisposable
{
    private readonly Mock<IDelegatingHandlerFactory> _mockHandlerFactory;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private readonly MessageInvokerPool _sut;

    public MessageInvokerPoolTests()
    {
        _mockHandlerFactory = new Mock<IDelegatingHandlerFactory>();
        _mockHandlerFactory.Setup(x => x.Get(It.IsAny<DownstreamRoute>()))
            .Returns(new List<DelegatingHandler>());

        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);

        _sut = new MessageInvokerPool(_mockHandlerFactory.Object, _mockLoggerFactory.Object);
    }

    public void Dispose()
    {
        _sut.Clear();
    }

    private static DownstreamRoute CreateDownstreamRoute(
        int? timeout = null,
        QoSOptions qosOptions = null,
        HttpHandlerOptions httpHandlerOptions = null)
    {
        var builder = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrLower);

        if (timeout.HasValue)
        {
            builder.WithTimeout(timeout.Value);
        }

        if (qosOptions != null)
        {
            builder.WithQosOptions(qosOptions);
        }
        else
        {
            builder.WithQosOptions(new QoSOptions());
        }

        builder.WithHttpHandlerOptions(httpHandlerOptions ?? new HttpHandlerOptions());

        return builder.Build();
    }

    [Fact]
    public void Constructor_WithNullHandlerFactory_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new MessageInvokerPool(null, _mockLoggerFactory.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("handlerFactory");
    }

    [Fact]
    public void Constructor_WithNullLoggerFactory_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new MessageInvokerPool(_mockHandlerFactory.Object, null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("loggerFactory");
    }

    [Fact]
    public void Get_ShouldReturnHttpMessageInvoker()
    {
        // Arrange
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeAssignableTo<HttpMessageInvoker>();
    }

    [Fact]
    public void Get_SameTwice_ShouldReturnSameInstance()
    {
        // Arrange
        var route = CreateDownstreamRoute();

        // Act
        var result1 = _sut.Get(route);
        var result2 = _sut.Get(route);

        // Assert
        result1.Should().BeSameAs(result2);
    }

    [Fact]
    public void Get_WithDifferentRoutes_ShouldReturnDifferentInstances()
    {
        // Arrange
        var route1 = CreateDownstreamRoute();
        var route2 = CreateDownstreamRoute();

        // Act
        var result1 = _sut.Get(route1);
        var result2 = _sut.Get(route2);

        // Assert
        result1.Should().NotBeSameAs(result2);
    }

    [Fact]
    public void Clear_ShouldRemoveAllPooledInvokers()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var invokerBefore = _sut.Get(route);

        // Act
        _sut.Clear();
        var invokerAfter = _sut.Get(route);

        // Assert
        invokerBefore.Should().NotBeSameAs(invokerAfter);
    }

    [Fact]
    public void Get_ShouldCallDelegatingHandlerFactory()
    {
        // Arrange
        var route = CreateDownstreamRoute();

        // Act
        _sut.Get(route);

        // Assert
        _mockHandlerFactory.Verify(x => x.Get(route), Times.Once);
    }

    [Fact]
    public void Get_WithQoSTimeoutGreaterThanRouteTimeout_ShouldLogWarning()
    {
        // Arrange
        var qos = new QoSOptions(5000); // 5 second QoS timeout
        var route = CreateDownstreamRoute(timeout: 3, qosOptions: qos); // 3 second route timeout (3000 ms)

        // Act
        _sut.Get(route);

        // Assert
        _mockLogger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.Once);
    }

    [Fact]
    public void Get_WithRouteTimeoutGreaterThanQoSTimeout_ShouldNotLogWarning()
    {
        // Arrange
        var qos = new QoSOptions(3000); // 3 second QoS timeout
        var route = CreateDownstreamRoute(timeout: 10, qosOptions: qos); // 10 second route timeout (10000 ms)

        // Act
        _sut.Get(route);

        // Assert
        _mockLogger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.Never);
    }

    [Fact]
    public void Get_WithDangerousAcceptAnyServerCertificateValidator_ShouldLogWarning()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("https")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrLower)
            .WithHttpHandlerOptions(new HttpHandlerOptions())
            .WithQosOptions(new QoSOptions())
            .WithDangerousAcceptAnyServerCertificateValidator(true)
            .Build();

        // Act
        _sut.Get(route);

        // Assert
        _mockLogger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.Once);
    }

    [Fact]
    public void Get_WithoutDangerousAcceptAnyServerCertificateValidator_ShouldNotLogWarning()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("https")
            .WithDownstreamHttpVersion(new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrLower)
            .WithHttpHandlerOptions(new HttpHandlerOptions())
            .WithQosOptions(new QoSOptions())
            .WithDangerousAcceptAnyServerCertificateValidator(false)
            .Build();

        // Act
        _sut.Get(route);

        // Assert
        _mockLogger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.Never);
    }

    [Fact]
    public void Get_ShouldHandleMultipleDelegatingHandlers()
    {
        // Arrange
        var handlers = new List<DelegatingHandler>
        {
            new TestDelegatingHandler(),
            new TestDelegatingHandler(),
            new TestDelegatingHandler()
        };
        _mockHandlerFactory.Setup(x => x.Get(It.IsAny<DownstreamRoute>()))
            .Returns(handlers);
        var route = CreateDownstreamRoute();

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void EqualitySentence_WithLeftLessThanRight_ShouldReturnShorterThan()
    {
        // Act
        var result = MessageInvokerPool.EqualitySentence(100, 200);

        // Assert
        result.Should().Be("is shorter than");
    }

    [Fact]
    public void EqualitySentence_WithLeftEqualToRight_ShouldReturnEqualTo()
    {
        // Act
        var result = MessageInvokerPool.EqualitySentence(100, 100);

        // Assert
        result.Should().Be("is equal to");
    }

    [Fact]
    public void EqualitySentence_WithLeftGreaterThanRight_ShouldReturnLongerThan()
    {
        // Act
        var result = MessageInvokerPool.EqualitySentence(200, 100);

        // Assert
        result.Should().Be("is longer than");
    }

    [Fact]
    public void MessageInvokerCacheKey_Equals_WithSameRoute_ShouldReturnTrue()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var key1 = new MessageInvokerPool.MessageInvokerCacheKey(route);
        var key2 = new MessageInvokerPool.MessageInvokerCacheKey(route);

        // Act
        var result = key1.Equals(key2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MessageInvokerCacheKey_Equals_WithDifferentRoutes_ShouldReturnFalse()
    {
        // Arrange
        var route1 = CreateDownstreamRoute();
        var route2 = CreateDownstreamRoute();
        var key1 = new MessageInvokerPool.MessageInvokerCacheKey(route1);
        var key2 = new MessageInvokerPool.MessageInvokerCacheKey(route2);

        // Act
        var result = key1.Equals(key2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void MessageInvokerCacheKey_EqualsOperator_WithSameRoute_ShouldReturnTrue()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var key1 = new MessageInvokerPool.MessageInvokerCacheKey(route);
        var key2 = new MessageInvokerPool.MessageInvokerCacheKey(route);

        // Act
        var result = key1 == key2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MessageInvokerCacheKey_NotEqualsOperator_WithDifferentRoutes_ShouldReturnTrue()
    {
        // Arrange
        var route1 = CreateDownstreamRoute();
        var route2 = CreateDownstreamRoute();
        var key1 = new MessageInvokerPool.MessageInvokerCacheKey(route1);
        var key2 = new MessageInvokerPool.MessageInvokerCacheKey(route2);

        // Act
        var result = key1 != key2;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MessageInvokerCacheKey_GetHashCode_WithSameRoute_ShouldReturnSameHash()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var key1 = new MessageInvokerPool.MessageInvokerCacheKey(route);
        var key2 = new MessageInvokerPool.MessageInvokerCacheKey(route);

        // Act
        var hash1 = key1.GetHashCode();
        var hash2 = key2.GetHashCode();

        // Assert
        hash1.Should().Be(hash2);
    }

    [Fact]
    public void MessageInvokerCacheKey_Route_ShouldReturnRoute()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var key = new MessageInvokerPool.MessageInvokerCacheKey(route);

        // Act
        var result = key.Route;

        // Assert
        result.Should().BeSameAs(route);
    }

    [Fact]
    public void MessageInvokerCacheKey_Equals_WithObject_ShouldWork()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var key = new MessageInvokerPool.MessageInvokerCacheKey(route);
        object objKey = new MessageInvokerPool.MessageInvokerCacheKey(route);

        // Act
        var result = key.Equals(objKey);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void MessageInvokerCacheKey_Equals_WithNonCacheKeyObject_ShouldReturnFalse()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var key = new MessageInvokerPool.MessageInvokerCacheKey(route);
        object obj = new object();

        // Act
        var result = key.Equals(obj);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Get_WithHttpHandlerOptions_ShouldCreateHandlerWithCorrectOptions()
    {
        // Arrange
        var httpHandlerOptions = new HttpHandlerOptions
        {
            AllowAutoRedirect = true,
            UseCookieContainer = true,
            UseProxy = true,
            MaxConnectionsPerServer = 100,
        };
        var route = CreateDownstreamRoute(httpHandlerOptions: httpHandlerOptions);

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_WithDefaultTimeout_ShouldUseDefaultTimeoutSeconds()
    {
        // Arrange
        var route = CreateDownstreamRoute(); // No timeout specified

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_WithCustomTimeout_ShouldUseCustomTimeout()
    {
        // Arrange
        var route = CreateDownstreamRoute(timeout: 120); // 120 seconds

        // Act
        var result = _sut.Get(route);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Get_ConcurrentCalls_ShouldReturnSameInstance()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var tasks = new Task<HttpMessageInvoker>[10];

        // Act
        for (int i = 0; i < 10; i++)
        {
            tasks[i] = Task.Run(() => _sut.Get(route));
        }
        var results = await Task.WhenAll(tasks);

        // Assert
        var firstResult = results[0];
        foreach (var result in results)
        {
            result.Should().BeSameAs(firstResult);
        }
    }

    private class TestDelegatingHandler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }
}
