using FluentAssertions;
using Microsoft.Extensions.Primitives;
using Ocelot.Configuration.ChangeTracking;
using Xunit;

namespace Ocelot.UnitTests.Configuration.ChangeTracking;

public class OcelotConfigurationChangeTokenTests
{
    private readonly OcelotConfigurationChangeToken _changeToken;

    public OcelotConfigurationChangeTokenTests()
    {
        _changeToken = new OcelotConfigurationChangeToken();
    }

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Act
        var exception = Record.Exception(() => new OcelotConfigurationChangeToken());

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void ImplementsInterface_IChangeToken()
    {
        // Assert
        _changeToken.Should().BeAssignableTo<IChangeToken>();
    }

    [Fact]
    public void PollingIntervalSeconds_ShouldBeOne()
    {
        // Assert
        OcelotConfigurationChangeToken.PollingIntervalSeconds.Should().Be(1);
    }

    [Fact]
    public void HasChanged_BeforeActivation_ShouldBeFalse()
    {
        // Assert
        _changeToken.HasChanged.Should().BeFalse();
    }

    [Fact]
    public void HasChanged_AfterActivation_ShouldBeTrue()
    {
        // Act
        _changeToken.Activate();

        // Assert
        _changeToken.HasChanged.Should().BeTrue();
    }

    [Fact]
    public async Task HasChanged_AfterPollingInterval_ShouldBeFalse()
    {
        // Arrange
        _changeToken.Activate();
        _changeToken.HasChanged.Should().BeTrue();

        // Act - Wait slightly longer than PollingIntervalSeconds
        await Task.Delay(TimeSpan.FromSeconds(OcelotConfigurationChangeToken.PollingIntervalSeconds + 0.1));

        // Assert
        _changeToken.HasChanged.Should().BeFalse();
    }

    [Fact]
    public void ActiveChangeCallbacks_ShouldBeTrue()
    {
        // Assert
        _changeToken.ActiveChangeCallbacks.Should().BeTrue();
    }

    [Fact]
    public void RegisterChangeCallback_ShouldNotThrow()
    {
        // Act
        var exception = Record.Exception(() =>
            _changeToken.RegisterChangeCallback(_ => { }, null));

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void RegisterChangeCallback_ShouldReturnDisposable()
    {
        // Act
        var disposable = _changeToken.RegisterChangeCallback(_ => { }, null);

        // Assert
        disposable.Should().NotBeNull();
        disposable.Should().BeAssignableTo<IDisposable>();
    }

    [Fact]
    public void Activate_ShouldInvokeCallback()
    {
        // Arrange
        var callbackInvoked = false;
        _changeToken.RegisterChangeCallback(_ => callbackInvoked = true, null);

        // Act
        _changeToken.Activate();

        // Assert
        callbackInvoked.Should().BeTrue();
    }

    [Fact]
    public void Activate_ShouldInvokeCallbackWithState()
    {
        // Arrange
        object receivedState = null;
        var expectedState = new object();
        _changeToken.RegisterChangeCallback(state => receivedState = state, expectedState);

        // Act
        _changeToken.Activate();

        // Assert
        receivedState.Should().BeSameAs(expectedState);
    }

    [Fact]
    public void Activate_ShouldInvokeAllRegisteredCallbacks()
    {
        // Arrange
        var invokeCount = 0;
        _changeToken.RegisterChangeCallback(_ => invokeCount++, null);
        _changeToken.RegisterChangeCallback(_ => invokeCount++, null);
        _changeToken.RegisterChangeCallback(_ => invokeCount++, null);

        // Act
        _changeToken.Activate();

        // Assert
        invokeCount.Should().Be(3);
    }

    [Fact]
    public void Activate_MultipleTimes_ShouldInvokeCallbacksEachTime()
    {
        // Arrange
        var invokeCount = 0;
        _changeToken.RegisterChangeCallback(_ => invokeCount++, null);

        // Act
        _changeToken.Activate();
        _changeToken.Activate();
        _changeToken.Activate();

        // Assert
        invokeCount.Should().Be(3);
    }

    [Fact]
    public void Dispose_ShouldRemoveCallback()
    {
        // Arrange
        var invokeCount = 0;
        var disposable = _changeToken.RegisterChangeCallback(_ => invokeCount++, null);

        // Verify callback is registered
        _changeToken.Activate();
        invokeCount.Should().Be(1);

        // Act - Dispose the callback registration
        disposable.Dispose();

        // Activate again
        _changeToken.Activate();

        // Assert - Count should still be 1 since callback was removed
        invokeCount.Should().Be(1);
    }

    [Fact]
    public void Dispose_MultipleTimes_ShouldNotThrow()
    {
        // Arrange
        var disposable = _changeToken.RegisterChangeCallback(_ => { }, null);

        // Act
        var exception = Record.Exception(() =>
        {
            disposable.Dispose();
            disposable.Dispose();
            disposable.Dispose();
        });

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void RegisterChangeCallback_WithNullState_ShouldPassNullToCallback()
    {
        // Arrange
        object receivedState = "not null";
        _changeToken.RegisterChangeCallback(state => receivedState = state, null);

        // Act
        _changeToken.Activate();

        // Assert
        receivedState.Should().BeNull();
    }

    [Fact]
    public void RegisterChangeCallback_MultipleDifferentStates_ShouldPassCorrectStateToEachCallback()
    {
        // Arrange
        object state1Received = null;
        object state2Received = null;
        object state3Received = null;
        var expectedState1 = "state1";
        var expectedState2 = 42;
        var expectedState3 = new { Name = "test" };

        _changeToken.RegisterChangeCallback(state => state1Received = state, expectedState1);
        _changeToken.RegisterChangeCallback(state => state2Received = state, expectedState2);
        _changeToken.RegisterChangeCallback(state => state3Received = state, expectedState3);

        // Act
        _changeToken.Activate();

        // Assert
        state1Received.Should().BeSameAs(expectedState1);
        state2Received.Should().Be(expectedState2);
        state3Received.Should().BeSameAs(expectedState3);
    }

    [Fact]
    public void Activate_ShouldBeThreadSafe()
    {
        // Arrange
        var invokeCount = 0;
        _changeToken.RegisterChangeCallback(_ => Interlocked.Increment(ref invokeCount), null);

        // Act - Multiple concurrent Activate calls
        var exception = Record.Exception(() =>
        {
            Parallel.For(0, 100, _ =>
            {
                _changeToken.Activate();
            });
        });

        // Assert
        exception.Should().BeNull();
        invokeCount.Should().Be(100);
    }

    [Fact]
    public void RegisterChangeCallback_ShouldBeThreadSafe()
    {
        // Arrange
        var disposables = new List<IDisposable>();

        // Act - Multiple concurrent registrations
        var exception = Record.Exception(() =>
        {
            Parallel.For(0, 100, _ =>
            {
                var disposable = _changeToken.RegisterChangeCallback(_ => { }, null);
                lock (disposables)
                {
                    disposables.Add(disposable);
                }
            });
        });

        // Assert
        exception.Should().BeNull();
        disposables.Should().HaveCount(100);
    }

    [Fact]
    public void Dispose_ShouldBeThreadSafe()
    {
        // Arrange
        var disposables = new List<IDisposable>();
        for (int i = 0; i < 100; i++)
        {
            disposables.Add(_changeToken.RegisterChangeCallback(_ => { }, null));
        }

        // Act - Multiple concurrent disposals
        var exception = Record.Exception(() =>
        {
            Parallel.ForEach(disposables, disposable =>
            {
                disposable.Dispose();
            });
        });

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void ConcurrentActivateAndRegister_ShouldNotThrow()
    {
        // Act
        var exception = Record.Exception(() =>
        {
            Parallel.Invoke(
                () =>
                {
                    for (int i = 0; i < 50; i++)
                    {
                        _changeToken.Activate();
                    }
                },
                () =>
                {
                    for (int i = 0; i < 50; i++)
                    {
                        var disposable = _changeToken.RegisterChangeCallback(_ => { }, null);
                        disposable.Dispose();
                    }
                });
        });

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void HasChanged_DuringPollingInterval_ShouldRemainTrue()
    {
        // Arrange
        _changeToken.Activate();

        // Act & Assert - Check multiple times within the interval
        _changeToken.HasChanged.Should().BeTrue();
        Thread.Sleep(100);
        _changeToken.HasChanged.Should().BeTrue();
        Thread.Sleep(100);
        _changeToken.HasChanged.Should().BeTrue();
    }

    [Fact]
    public void Activate_ShouldResetPollingInterval()
    {
        // Arrange
        _changeToken.Activate();

        // Wait almost to the end of the polling interval
        Thread.Sleep(800);
        _changeToken.HasChanged.Should().BeTrue();

        // Activate again to reset the timer
        _changeToken.Activate();

        // Wait a bit more - would have been past the original interval
        Thread.Sleep(500);

        // Assert - Should still be true because we reset the timer
        _changeToken.HasChanged.Should().BeTrue();
    }
}
