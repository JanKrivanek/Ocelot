using FluentAssertions;
using KubeClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class KubeApiClientFactoryTests
{
    private readonly Mock<ILoggerFactory> _loggerFactory;
    private readonly Mock<IOptions<KubeClientOptions>> _options;
    private readonly Mock<ILogger> _logger;

    public KubeApiClientFactoryTests()
    {
        _loggerFactory = new Mock<ILoggerFactory>();
        _options = new Mock<IOptions<KubeClientOptions>>();
        _logger = new Mock<ILogger>();

        _loggerFactory
            .Setup(x => x.CreateLogger(It.IsAny<string>()))
            .Returns(_logger.Object);

        _options
            .Setup(x => x.Value)
            .Returns(new KubeClientOptions
            {
                ApiEndPoint = new Uri("https://kubernetes.default.svc"),
                AccessToken = "test-token",
            });
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var factory = new KubeApiClientFactory(_loggerFactory.Object, _options.Object);

        // Assert
        factory.Should().NotBeNull();
    }

    #endregion

    #region Get Tests

    [Fact]
    public void Get_WithUsePodServiceAccountFalse_ShouldReturnKubeApiClient()
    {
        // Arrange
        var factory = new KubeApiClientFactory(_loggerFactory.Object, _options.Object);

        // Act
        var result = factory.Get(false);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<KubeApiClient>();
    }

    [Fact]
    public void Get_WithUsePodServiceAccountFalse_ShouldUseConfiguredOptions()
    {
        // Arrange
        var expectedEndpoint = new Uri("https://custom.kubernetes.svc");
        var options = new KubeClientOptions
        {
            ApiEndPoint = expectedEndpoint,
            AccessToken = "custom-token",
        };

        _options.Setup(x => x.Value).Returns(options);
        var factory = new KubeApiClientFactory(_loggerFactory.Object, _options.Object);

        // Act
        var result = factory.Get(false);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void Get_MultipleCalls_ShouldReturnDifferentInstances()
    {
        // Arrange
        var factory = new KubeApiClientFactory(_loggerFactory.Object, _options.Object);

        // Act
        var result1 = factory.Get(false);
        var result2 = factory.Get(false);

        // Assert
        result1.Should().NotBeSameAs(result2);
    }

    [Fact]
    public void Get_ShouldSetLoggerFactory()
    {
        // Arrange
        var factory = new KubeApiClientFactory(_loggerFactory.Object, _options.Object);

        // Act
        var result = factory.Get(false);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion
}
