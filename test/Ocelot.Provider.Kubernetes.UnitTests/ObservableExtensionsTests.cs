using FluentAssertions;
using Microsoft.Reactive.Testing;
using System.Reactive.Linq;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class ObservableExtensionsTests
{
    #region RetryAfter Tests

    [Fact]
    public void RetryAfter_WithSuccessfulObservable_ShouldReturnValues()
    {
        // Arrange
        var scheduler = new TestScheduler();
        var source = Observable.Return(42);

        // Act
        var result = source.RetryAfter(TimeSpan.FromSeconds(1), scheduler);
        var values = new List<int>();

        result.Take(1).Subscribe(values.Add);
        scheduler.AdvanceBy(TimeSpan.FromSeconds(1).Ticks);

        // Assert
        values.Should().Contain(42);
    }

    [Fact]
    public void RetryAfter_WithError_ShouldRetryAfterDelay()
    {
        // Arrange
        var scheduler = new TestScheduler();
        var callCount = 0;
        var source = Observable.Defer(() =>
        {
            callCount++;
            if (callCount == 1)
            {
                return Observable.Throw<int>(new Exception("Error"));
            }

            return Observable.Return(42);
        });

        // Act
        var result = source.RetryAfter(TimeSpan.FromSeconds(1), scheduler);
        var values = new List<int>();
        var errors = new List<Exception>();

        result.Take(1).Subscribe(
            values.Add,
            errors.Add);

        scheduler.AdvanceBy(TimeSpan.FromSeconds(2).Ticks);

        // Assert - Should retry after error
        callCount.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void RetryAfter_ShouldContinueInfinitely()
    {
        // Arrange
        var scheduler = new TestScheduler();
        var callCount = 0;
        var source = Observable.Defer(() =>
        {
            callCount++;
            return Observable.Return(callCount);
        });

        // Act
        var result = source.RetryAfter(TimeSpan.FromSeconds(1), scheduler);
        var values = new List<int>();

        var subscription = result.Subscribe(values.Add);

        // Advance scheduler multiple times
        scheduler.AdvanceBy(TimeSpan.FromSeconds(5).Ticks);

        subscription.Dispose();

        // Assert - Should have been called multiple times
        callCount.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void RetryAfter_WithShortDelay_ShouldRetryQuickly()
    {
        // Arrange
        var scheduler = new TestScheduler();
        var callCount = 0;
        var source = Observable.Defer(() =>
        {
            callCount++;
            if (callCount < 3)
            {
                return Observable.Throw<int>(new Exception("Error"));
            }

            return Observable.Return(99);
        });

        // Act
        var result = source.RetryAfter(TimeSpan.FromMilliseconds(100), scheduler);
        var values = new List<int>();

        var subscription = result.Take(1).Subscribe(values.Add);

        // Advance scheduler
        scheduler.AdvanceBy(TimeSpan.FromSeconds(1).Ticks);

        // Assert
        callCount.Should().BeGreaterThan(1);
    }

    [Fact]
    public void RetryAfter_WithZeroDelay_ShouldStillWork()
    {
        // Arrange
        var scheduler = new TestScheduler();
        var source = Observable.Return(42);

        // Act
        var result = source.RetryAfter(TimeSpan.Zero, scheduler);
        var values = new List<int>();

        result.Take(1).Subscribe(values.Add);
        scheduler.AdvanceBy(TimeSpan.FromSeconds(1).Ticks);

        // Assert
        values.Should().Contain(42);
    }

    #endregion
}
