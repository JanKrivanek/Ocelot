using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Ocelot.Infrastructure.RequestData;
using Ocelot.Logging;
using Ocelot.RequestId.Middleware;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Logging;

/// <summary>
/// Tests for <see cref="OcelotLogger"/>.
/// </summary>
public class OcelotLoggerTests
{
    private readonly Mock<ILogger> _mockLogger;
    private readonly Mock<IRequestScopedDataRepository> _mockRepository;

    public OcelotLoggerTests()
    {
        _mockLogger = new Mock<ILogger>();
        _mockRepository = new Mock<IRequestScopedDataRepository>();

        // Setup default repository behavior
        _mockRepository.Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new OkResponse<string>("test-request-id"));
        _mockRepository.Setup(x => x.Get<string>(RequestIdMiddleware.PreviousRequestIdName))
            .Returns(new OkResponse<string>("prev-request-id"));
    }

    private OcelotLogger CreateLogger()
    {
        return new OcelotLogger(_mockLogger.Object, _mockRepository.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateInstance()
    {
        // Act
        var logger = CreateLogger();

        // Assert
        logger.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new OcelotLogger(null, _mockRepository.Object);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("logger");
    }

    [Fact]
    public void Constructor_WithNullRepository_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new OcelotLogger(_mockLogger.Object, null);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .And.ParamName.Should().Be("scopedDataRepository");
    }

    #endregion

    #region LogTrace Tests

    [Fact]
    public void LogTrace_WithMessage_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Trace)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogTrace("Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Trace,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogTrace_WithMessage_WhenDisabled_ShouldNotLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Trace)).Returns(false);
        var logger = CreateLogger();

        // Act
        logger.LogTrace("Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Trace,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Never);
    }

    [Fact]
    public void LogTrace_WithMessageFactory_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Trace)).Returns(true);
        var logger = CreateLogger();
        var factoryCalled = false;

        // Act
        logger.LogTrace(() => { factoryCalled = true; return "Test message"; });

        // Assert
        factoryCalled.Should().BeTrue();
        _mockLogger.Verify(x => x.Log(
            LogLevel.Trace,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogTrace_WithMessageFactory_WhenDisabled_ShouldNotCallFactory()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Trace)).Returns(false);
        var logger = CreateLogger();
        var factoryCalled = false;

        // Act
        logger.LogTrace(() => { factoryCalled = true; return "Test message"; });

        // Assert
        factoryCalled.Should().BeFalse();
    }

    #endregion

    #region LogDebug Tests

    [Fact]
    public void LogDebug_WithMessage_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogDebug("Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Debug,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogDebug_WithMessageFactory_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogDebug(() => "Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Debug,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    #endregion

    #region LogInformation Tests

    [Fact]
    public void LogInformation_WithMessage_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Information)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogInformation("Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogInformation_WithMessageFactory_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Information)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogInformation(() => "Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    #endregion

    #region LogWarning Tests

    [Fact]
    public void LogWarning_WithMessage_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Warning)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogWarning("Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogWarning_WithMessageFactory_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Warning)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogWarning(() => "Test message");

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    #endregion

    #region LogError Tests

    [Fact]
    public void LogError_WithMessage_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Error)).Returns(true);
        var logger = CreateLogger();
        var exception = new Exception("Test exception");

        // Act
        logger.LogError("Test message", exception);

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            exception,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogError_WithMessageFactory_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Error)).Returns(true);
        var logger = CreateLogger();
        var exception = new Exception("Test exception");

        // Act
        logger.LogError(() => "Test message", exception);

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            exception,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogError_WithNullException_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Error)).Returns(true);
        var logger = CreateLogger();

        // Act
        logger.LogError("Test message", null);

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            null,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    #endregion

    #region LogCritical Tests

    [Fact]
    public void LogCritical_WithMessage_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Critical)).Returns(true);
        var logger = CreateLogger();
        var exception = new Exception("Test exception");

        // Act
        logger.LogCritical("Test message", exception);

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Critical,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            exception,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    [Fact]
    public void LogCritical_WithMessageFactory_WhenEnabled_ShouldLog()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Critical)).Returns(true);
        var logger = CreateLogger();
        var exception = new Exception("Test exception");

        // Act
        logger.LogCritical(() => "Test message", exception);

        // Assert
        _mockLogger.Verify(x => x.Log(
            LogLevel.Critical,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            exception,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Once);
    }

    #endregion

    #region RequestId Tests

    [Fact]
    public void Log_ShouldIncludeRequestId()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Information)).Returns(true);
        _mockRepository.Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new OkResponse<string>("my-request-id"));
        var logger = CreateLogger();
        string loggedMessage = null;
        _mockLogger.Setup(x => x.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()))
            .Callback<LogLevel, EventId, object, Exception, Delegate>((level, eventId, state, ex, formatter) =>
            {
                loggedMessage = state.ToString();
            });

        // Act
        logger.LogInformation("Test message");

        // Assert
        loggedMessage.Should().Contain("my-request-id");
    }

    [Fact]
    public void Log_WhenRequestIdNotFound_ShouldUseDash()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Information)).Returns(true);
        _mockRepository.Setup(x => x.Get<string>(RequestIdMiddleware.RequestIdName))
            .Returns(new ErrorResponse<string>(new FakeError("Not found")));
        var logger = CreateLogger();
        string loggedMessage = null;
        _mockLogger.Setup(x => x.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()))
            .Callback<LogLevel, EventId, object, Exception, Delegate>((level, eventId, state, ex, formatter) =>
            {
                loggedMessage = state.ToString();
            });

        // Act
        logger.LogInformation("Test message");

        // Assert
        loggedMessage.Should().Contain("RequestId: -");
    }

    [Fact]
    public void Log_ShouldIncludePreviousRequestId()
    {
        // Arrange
        _mockLogger.Setup(x => x.IsEnabled(LogLevel.Information)).Returns(true);
        _mockRepository.Setup(x => x.Get<string>(RequestIdMiddleware.PreviousRequestIdName))
            .Returns(new OkResponse<string>("previous-request-id"));
        var logger = CreateLogger();
        string loggedMessage = null;
        _mockLogger.Setup(x => x.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception, string>>()))
            .Callback<LogLevel, EventId, object, Exception, Delegate>((level, eventId, state, ex, formatter) =>
            {
                loggedMessage = state.ToString();
            });

        // Act
        logger.LogInformation("Test message");

        // Assert
        loggedMessage.Should().Contain("previous-request-id");
    }

    #endregion

    #region Static Formatter Tests

    [Fact]
    public void NoFormatter_ShouldReturnState()
    {
        // Arrange
        const string state = "test state";

        // Act
        var result = OcelotLogger.NoFormatter(state, null);

        // Assert
        result.Should().Be(state);
    }

    [Fact]
    public void NoFormatter_WithException_ShouldReturnState()
    {
        // Arrange
        const string state = "test state";
        var exception = new Exception("test");

        // Act
        var result = OcelotLogger.NoFormatter(state, exception);

        // Assert
        result.Should().Be(state);
    }

    [Fact]
    public void ExceptionFormatter_WithNoException_ShouldReturnState()
    {
        // Arrange
        const string state = "test state";

        // Act
        var result = OcelotLogger.ExceptionFormatter(state, null);

        // Assert
        result.Should().Be(state);
    }

    [Fact]
    public void ExceptionFormatter_WithException_ShouldIncludeExceptionDetails()
    {
        // Arrange
        const string state = "test state";
        var exception = new Exception("test exception message");

        // Act
        var result = OcelotLogger.ExceptionFormatter(state, exception);

        // Assert
        result.Should().Contain(state);
        result.Should().Contain("Exception");
        result.Should().Contain("test exception message");
    }

    #endregion

    #region Helper Classes

    private class FakeError : Ocelot.Errors.Error
    {
        public FakeError(string message) : base(message, Ocelot.Errors.OcelotErrorCode.UnknownError, 500) { }
    }

    #endregion
}
