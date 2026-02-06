using FluentAssertions;
using Moq;
using Ocelot.Infrastructure.DesignPatterns;
using Ocelot.Logging;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.DesignPatterns;

/// <summary>
/// Tests for the Retry design pattern implementation.
/// </summary>
public class RetryTests
{
    private readonly Mock<IOcelotLogger> _logger;

    public RetryTests()
    {
        _logger = new Mock<IOcelotLogger>();
    }

    #region Constants Tests

    [Fact]
    public void DefaultRetryTimes_ShouldBe3()
    {
        // Assert
        Retry.DefaultRetryTimes.Should().Be(3);
    }

    [Fact]
    public void DefaultWaitTimeMilliseconds_ShouldBe25()
    {
        // Assert
        Retry.DefaultWaitTimeMilliseconds.Should().Be(25);
    }

    #endregion

    #region Synchronous Operation Tests

    [Fact]
    public void Operation_WhenSucceedsFirstTime_ShouldReturnResult()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            return "success";
        };

        // Act
        var result = Retry.Operation(operation);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(1);
    }

    [Fact]
    public void Operation_WhenThrowsException_ShouldRetry()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            if (callCount < 3)
            {
                throw new InvalidOperationException("Test exception");
            }
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(3);
    }

    [Fact]
    public void Operation_WhenAllRetriesFail_ShouldThrowLastException()
    {
        // Arrange
        Func<string> operation = () => throw new InvalidOperationException("Always fails");

        // Act & Assert
        var act = () => Retry.Operation(operation, retryTimes: 3, waitTime: 1);
        act.Should().Throw<InvalidOperationException>().WithMessage("Always fails");
    }

    [Fact]
    public void Operation_WithPredicate_WhenPredicateReturnsFalse_ShouldReturnImmediately()
    {
        // Arrange
        int callCount = 0;
        Func<int> operation = () =>
        {
            callCount++;
            return 42;
        };
        Predicate<int> predicate = result => result != 42; // Returns false when result is 42

        // Act
        var result = Retry.Operation(operation, predicate, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be(42);
        callCount.Should().Be(1);
    }

    [Fact]
    public void Operation_WithPredicate_WhenPredicateReturnsTrue_ShouldRetry()
    {
        // Arrange
        int callCount = 0;
        Func<int> operation = () =>
        {
            callCount++;
            return callCount < 3 ? -1 : 42;
        };
        Predicate<int> predicate = result => result < 0; // Retry when result is negative

        // Act
        var result = Retry.Operation(operation, predicate, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be(42);
        callCount.Should().Be(3);
    }

    [Fact]
    public void Operation_WithNegativeWaitTime_ShouldTreatAsZero()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            if (callCount < 2)
            {
                throw new Exception("Test");
            }
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 3, waitTime: -100);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(2);
    }

    [Fact]
    public void Operation_WithZeroWaitTime_ShouldNotDelay()
    {
        // Arrange
        int callCount = 0;
        var startTime = DateTime.UtcNow;
        Func<string> operation = () =>
        {
            callCount++;
            if (callCount < 3)
            {
                throw new Exception("Test");
            }
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 3, waitTime: 0);
        var elapsed = DateTime.UtcNow - startTime;

        // Assert
        result.Should().Be("success");
        elapsed.TotalMilliseconds.Should().BeLessThan(100); // Should be nearly instant
    }

    [Fact]
    public void Operation_WithLogger_ShouldLogErrors()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            if (callCount < 2)
            {
                throw new InvalidOperationException("Test exception");
            }
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 3, waitTime: 1, logger: _logger.Object);

        // Assert
        result.Should().Be("success");
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public void Operation_WithLogger_WhenPredicateFails_ShouldLogWarning()
    {
        // Arrange
        int callCount = 0;
        Func<int> operation = () =>
        {
            callCount++;
            return callCount < 2 ? -1 : 42;
        };
        Predicate<int> predicate = result => result < 0;

        // Act
        var result = Retry.Operation(operation, predicate, retryTimes: 3, waitTime: 1, logger: _logger.Object);

        // Assert
        result.Should().Be(42);
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void Operation_WithLogger_OnFinalRetry_ShouldLogDebug()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            if (callCount < 3)
            {
                throw new Exception("Test");
            }
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 3, waitTime: 1, logger: _logger.Object);

        // Assert
        result.Should().Be("success");
        _logger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void Operation_WithNullPredicate_ShouldNotApplyPredicate()
    {
        // Arrange
        int callCount = 0;
        Func<int> operation = () =>
        {
            callCount++;
            return -1; // Would trigger retry if predicate was checking for negative
        };

        // Act
        var result = Retry.Operation(operation, null, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be(-1);
        callCount.Should().Be(1);
    }

    [Fact]
    public void Operation_WithSingleRetry_ShouldOnlyExecuteOnce()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 1, waitTime: 1);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(1);
    }

    #endregion

    #region Asynchronous Operation Tests

    [Fact]
    public async Task OperationAsync_WhenSucceedsFirstTime_ShouldReturnResult()
    {
        // Arrange
        int callCount = 0;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(1);
    }

    [Fact]
    public async Task OperationAsync_WhenThrowsException_ShouldRetry()
    {
        // Arrange
        int callCount = 0;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            if (callCount < 3)
            {
                throw new InvalidOperationException("Test exception");
            }
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(3);
    }

    [Fact]
    public async Task OperationAsync_WhenAllRetriesFail_ShouldThrowLastException()
    {
        // Arrange
        Func<Task<string>> operation = () => throw new InvalidOperationException("Always fails");

        // Act & Assert
        var act = async () => await Retry.OperationAsync(operation, retryTimes: 3, waitTime: 1);
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Always fails");
    }

    [Fact]
    public async Task OperationAsync_WithPredicate_WhenPredicateReturnsFalse_ShouldReturnImmediately()
    {
        // Arrange
        int callCount = 0;
        Func<Task<int>> operation = () =>
        {
            callCount++;
            return Task.FromResult(42);
        };
        Predicate<int> predicate = result => result != 42;

        // Act
        var result = await Retry.OperationAsync(operation, predicate, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be(42);
        callCount.Should().Be(1);
    }

    [Fact]
    public async Task OperationAsync_WithPredicate_WhenPredicateReturnsTrue_ShouldRetry()
    {
        // Arrange
        int callCount = 0;
        Func<Task<int>> operation = () =>
        {
            callCount++;
            return Task.FromResult(callCount < 3 ? -1 : 42);
        };
        Predicate<int> predicate = result => result < 0;

        // Act
        var result = await Retry.OperationAsync(operation, predicate, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be(42);
        callCount.Should().Be(3);
    }

    [Fact]
    public async Task OperationAsync_WithNegativeWaitTime_ShouldNotDelay()
    {
        // Arrange
        int callCount = 0;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            if (callCount < 2)
            {
                throw new Exception("Test");
            }
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation, retryTimes: 3, waitTime: -100);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(2);
    }

    [Fact]
    public async Task OperationAsync_WithZeroWaitTime_ShouldUseTaskCompletedTask()
    {
        // Arrange
        int callCount = 0;
        var startTime = DateTime.UtcNow;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            if (callCount < 3)
            {
                throw new Exception("Test");
            }
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation, retryTimes: 3, waitTime: 0);
        var elapsed = DateTime.UtcNow - startTime;

        // Assert
        result.Should().Be("success");
        elapsed.TotalMilliseconds.Should().BeLessThan(100);
    }

    [Fact]
    public async Task OperationAsync_WithLogger_ShouldLogErrors()
    {
        // Arrange
        int callCount = 0;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            if (callCount < 2)
            {
                throw new InvalidOperationException("Test exception");
            }
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation, retryTimes: 3, waitTime: 1, logger: _logger.Object);

        // Assert
        result.Should().Be("success");
        _logger.Verify(x => x.LogError(It.IsAny<Func<string>>(), It.IsAny<Exception>()), Times.Once);
    }

    [Fact]
    public async Task OperationAsync_WithLogger_WhenPredicateFails_ShouldLogWarning()
    {
        // Arrange
        int callCount = 0;
        Func<Task<int>> operation = () =>
        {
            callCount++;
            return Task.FromResult(callCount < 2 ? -1 : 42);
        };
        Predicate<int> predicate = result => result < 0;

        // Act
        var result = await Retry.OperationAsync(operation, predicate, retryTimes: 3, waitTime: 1, logger: _logger.Object);

        // Assert
        result.Should().Be(42);
        _logger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task OperationAsync_WithLogger_OnFinalRetry_ShouldLogDebug()
    {
        // Arrange
        int callCount = 0;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            if (callCount < 3)
            {
                throw new Exception("Test");
            }
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation, retryTimes: 3, waitTime: 1, logger: _logger.Object);

        // Assert
        result.Should().Be("success");
        _logger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public async Task OperationAsync_WithNullPredicate_ShouldNotApplyPredicate()
    {
        // Arrange
        int callCount = 0;
        Func<Task<int>> operation = () =>
        {
            callCount++;
            return Task.FromResult(-1);
        };

        // Act
        var result = await Retry.OperationAsync(operation, null, retryTimes: 3, waitTime: 1);

        // Assert
        result.Should().Be(-1);
        callCount.Should().Be(1);
    }

    [Fact]
    public async Task OperationAsync_WhenOperationReturnsCompletedTask_ShouldWork()
    {
        // Arrange
        Func<Task<string>> operation = () => Task.FromResult("immediate");

        // Act
        var result = await Retry.OperationAsync(operation);

        // Assert
        result.Should().Be("immediate");
    }

    [Fact]
    public async Task OperationAsync_WhenOperationReturnsDelayedTask_ShouldAwaitCorrectly()
    {
        // Arrange
        Func<Task<string>> operation = async () =>
        {
            await Task.Delay(10);
            return "delayed";
        };

        // Act
        var result = await Retry.OperationAsync(operation);

        // Assert
        result.Should().Be("delayed");
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Operation_WithRetryTimesOfTwo_ShouldRetryOnce()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            if (callCount == 1)
            {
                throw new Exception("First call fails");
            }
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 2, waitTime: 1);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(2);
    }

    [Fact]
    public async Task OperationAsync_WithRetryTimesOfTwo_ShouldRetryOnce()
    {
        // Arrange
        int callCount = 0;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            if (callCount == 1)
            {
                throw new Exception("First call fails");
            }
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation, retryTimes: 2, waitTime: 1);

        // Assert
        result.Should().Be("success");
        callCount.Should().Be(2);
    }

    [Fact]
    public void Operation_WithNullLogger_ShouldNotThrow()
    {
        // Arrange
        int callCount = 0;
        Func<string> operation = () =>
        {
            callCount++;
            if (callCount < 2)
            {
                throw new Exception("Test");
            }
            return "success";
        };

        // Act
        var result = Retry.Operation(operation, retryTimes: 3, waitTime: 1, logger: null);

        // Assert
        result.Should().Be("success");
    }

    [Fact]
    public async Task OperationAsync_WithNullLogger_ShouldNotThrow()
    {
        // Arrange
        int callCount = 0;
        Func<Task<string>> operation = () =>
        {
            callCount++;
            if (callCount < 2)
            {
                throw new Exception("Test");
            }
            return Task.FromResult("success");
        };

        // Act
        var result = await Retry.OperationAsync(operation, retryTimes: 3, waitTime: 1, logger: null);

        // Assert
        result.Should().Be("success");
    }

    #endregion
}
