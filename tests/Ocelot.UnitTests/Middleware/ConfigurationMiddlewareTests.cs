using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Repository;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.UnitTests.TestHelpers;
using Xunit;

namespace Ocelot.UnitTests.Middleware;

/// <summary>
/// Tests for <see cref="ConfigurationMiddleware"/>.
/// </summary>
public class ConfigurationMiddlewareTests
{
    private readonly Mock<IInternalConfigurationRepository> _mockConfigRepo;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private bool _nextCalled;
    private HttpContext _httpContext;

    public ConfigurationMiddlewareTests()
    {
        _mockConfigRepo = new Mock<IInternalConfigurationRepository>();
        _mockLogger = MockLoggerFactory.CreateMockLogger();
        _mockLoggerFactory = MockLoggerFactory.Create(_mockLogger);
        _nextCalled = false;
        _httpContext = new DefaultHttpContext();
    }

    private RequestDelegate CreateNextDelegate()
    {
        return context =>
        {
            _nextCalled = true;
            return Task.CompletedTask;
        };
    }

    [Fact]
    public async Task Invoke_WhenConfigurationIsValid_ShouldSetConfigurationInHttpContext()
    {
        // Arrange
        var config = new Mock<IInternalConfiguration>();
        var response = new OkResponse<IInternalConfiguration>(config.Object);
        _mockConfigRepo.Setup(x => x.Get()).Returns(response);

        var middleware = new ConfigurationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockConfigRepo.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        var storedConfig = _httpContext.Items.IInternalConfiguration();
        storedConfig.Should().BeSameAs(config.Object);
    }

    [Fact]
    public async Task Invoke_WhenConfigurationIsValid_ShouldCallNextDelegate()
    {
        // Arrange
        var config = new Mock<IInternalConfiguration>();
        var response = new OkResponse<IInternalConfiguration>(config.Object);
        _mockConfigRepo.Setup(x => x.Get()).Returns(response);

        var middleware = new ConfigurationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockConfigRepo.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Invoke_WhenConfigurationHasError_ShouldThrowException()
    {
        // Arrange
        var error = new TestError("Configuration error", OcelotErrorCode.UnknownError, 500);
        var response = new ErrorResponse<IInternalConfiguration>(error);
        _mockConfigRepo.Setup(x => x.Get()).Returns(response);

        var middleware = new ConfigurationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockConfigRepo.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(_httpContext);

        // Assert
        await act.Should().ThrowAsync<Exception>()
            .WithMessage("OOOOPS this should not happen raise an issue in GitHub");
    }

    [Fact]
    public async Task Invoke_WhenConfigurationHasError_ShouldNotCallNextDelegate()
    {
        // Arrange
        var error = new TestError("Configuration error", OcelotErrorCode.UnknownError, 500);
        var response = new ErrorResponse<IInternalConfiguration>(error);
        _mockConfigRepo.Setup(x => x.Get()).Returns(response);

        var middleware = new ConfigurationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockConfigRepo.Object);

        // Act
        try
        {
            await middleware.Invoke(_httpContext);
        }
        catch
        {
            // Expected exception
        }

        // Assert
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public void Constructor_ShouldCreateMiddlewareWithLogger()
    {
        // Arrange & Act
        var middleware = new ConfigurationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockConfigRepo.Object);

        // Assert
        middleware.Should().NotBeNull();
        middleware.Logger.Should().NotBeNull();
        middleware.MiddlewareName.Should().Be("ConfigurationMiddleware");
    }

    [Fact]
    public async Task Invoke_ShouldCallConfigRepoGet()
    {
        // Arrange
        var config = new Mock<IInternalConfiguration>();
        var response = new OkResponse<IInternalConfiguration>(config.Object);
        _mockConfigRepo.Setup(x => x.Get()).Returns(response);

        var middleware = new ConfigurationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockConfigRepo.Object);

        // Act
        await middleware.Invoke(_httpContext);

        // Assert
        _mockConfigRepo.Verify(x => x.Get(), Times.Once);
    }

    [Fact]
    public async Task Invoke_WithMultipleErrors_ShouldThrowException()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError, 500),
            new TestError("Error 2", OcelotErrorCode.CannotFindDataError, 404)
        };
        var response = new ErrorResponse<IInternalConfiguration>(errors);
        _mockConfigRepo.Setup(x => x.Get()).Returns(response);

        var middleware = new ConfigurationMiddleware(
            CreateNextDelegate(),
            _mockLoggerFactory.Object,
            _mockConfigRepo.Object);

        // Act
        Func<Task> act = () => middleware.Invoke(_httpContext);

        // Assert
        await act.Should().ThrowAsync<Exception>();
    }

    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode)
            : base(message, code, httpStatusCode)
        {
        }
    }
}
