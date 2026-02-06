using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Ocelot.QualityOfService;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.QualityOfService;

public class QosFactoryTests
{
    private readonly Mock<IServiceProvider> _serviceProvider;
    private readonly Mock<IHttpContextAccessor> _contextAccessor;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly QoSFactory _factory;

    public QosFactoryTests()
    {
        _serviceProvider = new Mock<IServiceProvider>();
        _contextAccessor = new Mock<IHttpContextAccessor>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();

        _factory = new QoSFactory(
            _serviceProvider.Object,
            _contextAccessor.Object,
            _loggerFactory.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var factory = new QoSFactory(
            _serviceProvider.Object,
            _contextAccessor.Object,
            _loggerFactory.Object);

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullServiceProvider_ShouldNotThrow()
    {
        // Arrange & Act - constructor doesn't validate null, but Get() will fail
        var factory = new QoSFactory(
            null,
            _contextAccessor.Object,
            _loggerFactory.Object);

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullContextAccessor_ShouldNotThrow()
    {
        // Arrange & Act
        var factory = new QoSFactory(
            _serviceProvider.Object,
            null,
            _loggerFactory.Object);

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullLoggerFactory_ShouldNotThrow()
    {
        // Arrange & Act
        var factory = new QoSFactory(
            _serviceProvider.Object,
            _contextAccessor.Object,
            null);

        // Assert
        factory.Should().NotBeNull();
    }

    #endregion

    #region Get Method Tests - With Registered Delegate

    [Fact]
    public void Get_WithRegisteredQosDelegatingHandlerDelegate_ShouldReturnOkResponse()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var expectedHandler = new NoQosDelegatingHandler();
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) => expectedHandler;

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OkResponse<DelegatingHandler>>();
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(expectedHandler);
    }

    [Fact]
    public void Get_WithRegisteredDelegate_ShouldPassCorrectRouteParameter()
    {
        // Arrange
        var route = CreateDownstreamRoute("http", "/api/test");
        DownstreamRoute capturedRoute = null;
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) =>
        {
            capturedRoute = r;
            return new NoQosDelegatingHandler();
        };

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        _factory.Get(route);

        // Assert
        capturedRoute.Should().Be(route);
    }

    [Fact]
    public void Get_WithRegisteredDelegate_ShouldPassCorrectContextAccessor()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        IHttpContextAccessor capturedContextAccessor = null;
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) =>
        {
            capturedContextAccessor = c;
            return new NoQosDelegatingHandler();
        };

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        _factory.Get(route);

        // Assert
        capturedContextAccessor.Should().Be(_contextAccessor.Object);
    }

    [Fact]
    public void Get_WithRegisteredDelegate_ShouldPassCorrectLoggerFactory()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        IOcelotLoggerFactory capturedLoggerFactory = null;
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) =>
        {
            capturedLoggerFactory = l;
            return new NoQosDelegatingHandler();
        };

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        _factory.Get(route);

        // Assert
        capturedLoggerFactory.Should().Be(_loggerFactory.Object);
    }

    [Fact]
    public void Get_ReturnedHandler_ShouldBeConfiguredByDelegate()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var customHandler = new TestDelegatingHandler();
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) => customHandler;

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Data.Should().BeOfType<TestDelegatingHandler>();
    }

    [Fact]
    public void Get_MultipleCalls_ShouldInvokeDelegateEachTime()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        var callCount = 0;
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) =>
        {
            callCount++;
            return new NoQosDelegatingHandler();
        };

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        _factory.Get(route);
        _factory.Get(route);
        _factory.Get(route);

        // Assert
        callCount.Should().Be(3);
    }

    #endregion

    #region Get Method Tests - Without Registered Delegate

    [Fact]
    public void Get_WithNoRegisteredDelegate_ShouldReturnErrorResponse()
    {
        // Arrange
        var route = CreateDownstreamRoute("http", "/api/test");

        _serviceProvider
            .Setup(x => x.GetService(typeof(QosDelegatingHandlerDelegate)))
            .Returns(null);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<ErrorResponse<DelegatingHandler>>();
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_ErrorResponse_ShouldContainUnableToFindQoSProviderError()
    {
        // Arrange
        var route = CreateDownstreamRoute("http", "/api/test");

        _serviceProvider
            .Setup(x => x.GetService(typeof(QosDelegatingHandlerDelegate)))
            .Returns(null);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Should().BeOfType<UnableToFindQoSProviderError>();
    }

    [Fact]
    public void Get_ErrorResponse_ShouldContainRouteInformationInMessage()
    {
        // Arrange
        var route = CreateDownstreamRoute("https", "/api/products");

        _serviceProvider
            .Setup(x => x.GetService(typeof(QosDelegatingHandlerDelegate)))
            .Returns(null);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Errors[0].Message.Should().Contain("https");
        result.Errors[0].Message.Should().Contain("/api/products");
    }

    [Fact]
    public void Get_WithNullServiceProviderResult_ShouldReturnErrorResponse()
    {
        // Arrange
        var route = CreateDownstreamRoute();

        _serviceProvider
            .Setup(x => x.GetService(typeof(QosDelegatingHandlerDelegate)))
            .Returns((QosDelegatingHandlerDelegate)null);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.IsError.Should().BeTrue();
        result.Data.Should().BeNull();
    }

    #endregion

    #region Get Method Tests - Edge Cases

    [Fact]
    public void Get_WithRouteHavingMultipleDownstreamAddresses_ShouldWork()
    {
        // Arrange
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithDownstreamAddresses(new List<DownstreamHostAndPort>
            {
                new("localhost", 5000),
                new("localhost", 5001)
            })
            .Build();

        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) => new NoQosDelegatingHandler();

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Get_WithQosOptionsConfigured_ShouldPassRouteWithQosOptions()
    {
        // Arrange
        var qosOptions = new QoSOptions(1000, 5000);
        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithQosOptions(qosOptions)
            .Build();

        DownstreamRoute capturedRoute = null;
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) =>
        {
            capturedRoute = r;
            return new NoQosDelegatingHandler();
        };

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        _factory.Get(route);

        // Assert
        capturedRoute.QosOptions.Should().Be(qosOptions);
    }

    [Fact]
    public void Get_DelegateThrowsException_ShouldPropagateException()
    {
        // Arrange
        var route = CreateDownstreamRoute();
        QosDelegatingHandlerDelegate handlerDelegate = (r, c, l) =>
            throw new InvalidOperationException("Test exception");

        SetupServiceProviderWithDelegate(handlerDelegate);

        // Act
        var act = () => _factory.Get(route);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Test exception");
    }

    #endregion

    #region Helper Methods

    private void SetupServiceProviderWithDelegate(QosDelegatingHandlerDelegate handlerDelegate)
    {
        _serviceProvider
            .Setup(x => x.GetService(typeof(QosDelegatingHandlerDelegate)))
            .Returns((object)handlerDelegate);
    }

    private static DownstreamRoute CreateDownstreamRoute(
        string scheme = "http",
        string pathTemplate = "/api/test")
    {
        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate(pathTemplate)
            .WithDownstreamScheme(scheme)
            .Build();
    }

    #endregion

    #region Test Helpers

    private class TestDelegatingHandler : DelegatingHandler
    {
    }

    #endregion
}
