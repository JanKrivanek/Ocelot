using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Logging;
using Polly;
using Polly.Registry;
using System.Net;
using Xunit;

namespace Ocelot.Provider.Polly.UnitTests;

public class PollyQoSResiliencePipelineProviderTests
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly ResiliencePipelineRegistry<OcelotResiliencePipelineKey> _registry;

    public PollyQoSResiliencePipelineProviderTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _registry = new ResiliencePipelineRegistry<OcelotResiliencePipelineKey>();

        _loggerFactory
            .Setup(x => x.CreateLogger<PollyQoSResiliencePipelineProvider>())
            .Returns(_logger.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Act
        var provider = new PollyQoSResiliencePipelineProvider(_loggerFactory.Object, _registry);

        // Assert
        provider.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullLoggerFactory_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new PollyQoSResiliencePipelineProvider(null, _registry);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("loggerFactory");
    }

    [Fact]
    public void Constructor_WithNullRegistry_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new PollyQoSResiliencePipelineProvider(_loggerFactory.Object, null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("registry");
    }

    [Fact]
    public void Constructor_ShouldCreateLogger()
    {
        // Act
        var provider = new PollyQoSResiliencePipelineProvider(_loggerFactory.Object, _registry);

        // Assert
        _loggerFactory.Verify(x => x.CreateLogger<PollyQoSResiliencePipelineProvider>(), Times.Once);
    }

    #endregion

    #region GetResiliencePipeline Tests

    [Fact]
    public void GetResiliencePipeline_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        var provider = CreateProvider();

        // Act
        var act = () => provider.GetResiliencePipeline(null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("route");
    }

    [Fact]
    public void GetResiliencePipeline_WithQosDisabled_ShouldReturnEmptyPipeline()
    {
        // Arrange
        var provider = CreateProvider();
        var route = CreateDownstreamRoute(useQos: false);

        // Act
        var result = provider.GetResiliencePipeline(route);

        // Assert
        result.Should().Be(ResiliencePipeline<HttpResponseMessage>.Empty);
    }

    [Fact]
    public void GetResiliencePipeline_WithQosEnabled_ShouldReturnConfiguredPipeline()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = 5000,
            BreakDuration = 5000,
            FailureRatio = 0.5,
            SamplingDuration = 10000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        var result = provider.GetResiliencePipeline(route);

        // Assert
        result.Should().NotBe(ResiliencePipeline<HttpResponseMessage>.Empty);
        result.Should().NotBeNull();
    }

    [Fact]
    public void GetResiliencePipeline_WithSameRoute_ShouldReturnCachedPipeline()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions, loadBalancerKey: "same-key");

        // Act
        var result1 = provider.GetResiliencePipeline(route);
        var result2 = provider.GetResiliencePipeline(route);

        // Assert
        result1.Should().BeSameAs(result2);
    }

    [Fact]
    public void GetResiliencePipeline_WithDifferentRoutes_ShouldReturnDifferentPipelines()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions1 = new QoSOptions { MinimumThroughput = 10, Timeout = 5000 };
        var qosOptions2 = new QoSOptions { MinimumThroughput = 20, Timeout = 10000 };
        var route1 = CreateDownstreamRoute(qosOptions: qosOptions1, loadBalancerKey: "route-1");
        var route2 = CreateDownstreamRoute(qosOptions: qosOptions2, loadBalancerKey: "route-2");

        // Act
        var result1 = provider.GetResiliencePipeline(route1);
        var result2 = provider.GetResiliencePipeline(route2);

        // Assert
        result1.Should().NotBeSameAs(result2);
    }

    [Fact]
    public void GetResiliencePipeline_WithOnlyTimeoutConfigured_ShouldReturnPipelineWithTimeout()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        var result = provider.GetResiliencePipeline(route);

        // Assert
        result.Should().NotBe(ResiliencePipeline<HttpResponseMessage>.Empty);
    }

    [Fact]
    public void GetResiliencePipeline_WithOnlyCircuitBreakerConfigured_ShouldReturnPipelineWithCircuitBreaker()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        var result = provider.GetResiliencePipeline(route);

        // Assert
        result.Should().NotBe(ResiliencePipeline<HttpResponseMessage>.Empty);
    }

    #endregion

    #region Circuit Breaker Configuration Validation Tests

    [Fact]
    public void GetResiliencePipeline_WithZeroMinimumThroughput_ShouldLogError()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 0,
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithNegativeMinimumThroughput_ShouldLogError()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = -1,
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithNullMinimumThroughput_ShouldLogError()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = null,
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert - Should log error for invalid circuit breaker config
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithInvalidBreakDuration_ShouldLogWarning()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            BreakDuration = 100, // Invalid: below LowBreakDuration (500)
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithInvalidFailureRatio_ShouldLogWarning()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            FailureRatio = 1.5, // Invalid: above HighFailureRatio (1.0)
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithInvalidSamplingDuration_ShouldLogWarning()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            SamplingDuration = 100, // Invalid: below LowSamplingDuration (500)
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithMinimumThroughputBelowLowThreshold_ShouldLogWarning()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 1, // Below LowMinimumThroughput (2) but positive
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    #endregion

    #region Timeout Configuration Validation Tests

    [Fact]
    public void GetResiliencePipeline_WithZeroTimeout_ShouldLogError()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = 0
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithNegativeTimeout_ShouldLogError()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = -1
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithNullTimeout_ShouldLogError()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = null
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public void GetResiliencePipeline_WithTimeoutOutsideValidRange_ShouldLogWarning()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = 5 // Invalid: below LowTimeout (10)
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    #endregion

    #region DefaultServerErrorCodes Tests

    [Fact]
    public void DefaultServerErrorCodes_ShouldContainExpectedStatusCodes()
    {
        // Assert
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.InternalServerError);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.NotImplemented);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.BadGateway);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.ServiceUnavailable);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.GatewayTimeout);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.HttpVersionNotSupported);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.VariantAlsoNegotiates);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.InsufficientStorage);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().Contain(HttpStatusCode.LoopDetected);
    }

    [Fact]
    public void DefaultServerErrorCodes_ShouldNotContain4xxCodes()
    {
        // Assert
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().NotContain(HttpStatusCode.BadRequest);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().NotContain(HttpStatusCode.Unauthorized);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().NotContain(HttpStatusCode.Forbidden);
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().NotContain(HttpStatusCode.NotFound);
    }

    [Fact]
    public void DefaultServerErrorCodes_ShouldBeReadOnly()
    {
        // Assert
        PollyQoSResiliencePipelineProvider.DefaultServerErrorCodes.Should().BeAssignableTo<IReadOnlySet<HttpStatusCode>>();
    }

    #endregion

    #region Static Helper Methods Tests

    [Theory]
    [InlineData(null, "?")]
    [InlineData(100, "100")]
    [InlineData(0, "0")]
    [InlineData(-1, "-1")]
    public void ToStr_ShouldFormatCorrectly(int? value, string expected)
    {
        // Act
        var result = PollyQoSResiliencePipelineProvider.ToStr(value);

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region Multiple Invalid Configuration Tests

    [Fact]
    public void GetResiliencePipeline_WithMultipleInvalidCircuitBreakerValues_ShouldLogSingleWarningWithAllIssues()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 1, // Below threshold
            BreakDuration = 100, // Invalid
            FailureRatio = 1.5, // Invalid
            SamplingDuration = 100, // Invalid
            Timeout = 5000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);

        // Act
        provider.GetResiliencePipeline(route);

        // Assert - Should log warning for multiple invalid values
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    #endregion

    #region Pipeline Execution Tests

    [Fact]
    public async Task GetResiliencePipeline_ShouldExecuteSuccessfulRequest()
    {
        // Arrange
        var provider = CreateProvider();
        var qosOptions = new QoSOptions
        {
            MinimumThroughput = 10,
            Timeout = 30000
        };
        var route = CreateDownstreamRoute(qosOptions: qosOptions);
        var pipeline = provider.GetResiliencePipeline(route);
        var response = new HttpResponseMessage(HttpStatusCode.OK);

        // Act
        var result = await pipeline.ExecuteAsync(
            async _ =>
            {
                await Task.Delay(10);
                return response;
            },
            CancellationToken.None);

        // Assert
        result.Should().BeSameAs(response);
    }

    #endregion

    #region Helper Methods

    private PollyQoSResiliencePipelineProvider CreateProvider()
    {
        return new PollyQoSResiliencePipelineProvider(_loggerFactory.Object, _registry);
    }

    private static DownstreamRoute CreateDownstreamRoute(
        bool useQos = true,
        QoSOptions qosOptions = null,
        string loadBalancerKey = "test-key")
    {
        if (qosOptions == null && useQos)
        {
            qosOptions = new QoSOptions
            {
                MinimumThroughput = 10,
                Timeout = 5000
            };
        }
        else if (!useQos)
        {
            qosOptions = new QoSOptions(); // Empty QoS options - UseQos will be false
        }

        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithQosOptions(qosOptions)
            .WithLoadBalancerKey(loadBalancerKey)
            .Build();
    }

    #endregion
}
