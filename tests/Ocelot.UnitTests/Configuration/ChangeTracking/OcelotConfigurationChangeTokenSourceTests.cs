using FluentAssertions;
using Microsoft.Extensions.Primitives;
using Ocelot.Configuration.ChangeTracking;
using Xunit;

namespace Ocelot.UnitTests.Configuration.ChangeTracking;

public class OcelotConfigurationChangeTokenSourceTests
{
    private readonly OcelotConfigurationChangeTokenSource _changeTokenSource;

    public OcelotConfigurationChangeTokenSourceTests()
    {
        _changeTokenSource = new OcelotConfigurationChangeTokenSource();
    }

    [Fact]
    public void Constructor_ShouldCreateInstance()
    {
        // Act
        var exception = Record.Exception(() => new OcelotConfigurationChangeTokenSource());

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void ChangeToken_ShouldNotBeNull()
    {
        // Act
        var token = _changeTokenSource.ChangeToken;

        // Assert
        token.Should().NotBeNull();
    }

    [Fact]
    public void ChangeToken_ShouldReturnIChangeToken()
    {
        // Act
        var token = _changeTokenSource.ChangeToken;

        // Assert
        token.Should().BeAssignableTo<IChangeToken>();
    }

    [Fact]
    public void ChangeToken_ShouldReturnOcelotConfigurationChangeToken()
    {
        // Act
        var token = _changeTokenSource.ChangeToken;

        // Assert
        token.Should().BeOfType<OcelotConfigurationChangeToken>();
    }

    [Fact]
    public void ChangeToken_ShouldReturnSameInstanceOnMultipleCalls()
    {
        // Act
        var token1 = _changeTokenSource.ChangeToken;
        var token2 = _changeTokenSource.ChangeToken;

        // Assert
        token1.Should().BeSameAs(token2);
    }

    [Fact]
    public void Activate_ShouldNotThrow()
    {
        // Act
        var exception = Record.Exception(() => _changeTokenSource.Activate());

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void Activate_ShouldSetHasChangedToTrue()
    {
        // Arrange
        var token = _changeTokenSource.ChangeToken;
        var initialHasChanged = token.HasChanged;

        // Act
        _changeTokenSource.Activate();

        // Assert
        initialHasChanged.Should().BeFalse();
        token.HasChanged.Should().BeTrue();
    }

    [Fact]
    public void Activate_ShouldTriggerRegisteredCallback()
    {
        // Arrange
        var callbackInvoked = false;
        object callbackState = null;
        var stateObject = new object();

        _changeTokenSource.ChangeToken.RegisterChangeCallback(state =>
        {
            callbackInvoked = true;
            callbackState = state;
        }, stateObject);

        // Act
        _changeTokenSource.Activate();

        // Assert
        callbackInvoked.Should().BeTrue();
        callbackState.Should().BeSameAs(stateObject);
    }

    [Fact]
    public void Activate_ShouldTriggerMultipleCallbacks()
    {
        // Arrange
        var callback1Invoked = false;
        var callback2Invoked = false;

        _changeTokenSource.ChangeToken.RegisterChangeCallback(_ => callback1Invoked = true, null);
        _changeTokenSource.ChangeToken.RegisterChangeCallback(_ => callback2Invoked = true, null);

        // Act
        _changeTokenSource.Activate();

        // Assert
        callback1Invoked.Should().BeTrue();
        callback2Invoked.Should().BeTrue();
    }

    [Fact]
    public void ChangeToken_ActiveChangeCallbacks_ShouldBeTrue()
    {
        // Act
        var token = _changeTokenSource.ChangeToken;

        // Assert
        token.ActiveChangeCallbacks.Should().BeTrue();
    }

    [Fact]
    public void ImplementsInterface_IOcelotConfigurationChangeTokenSource()
    {
        // Assert
        _changeTokenSource.Should().BeAssignableTo<IOcelotConfigurationChangeTokenSource>();
    }

    [Fact]
    public void Activate_MultipleTimes_ShouldNotThrow()
    {
        // Act
        var exception = Record.Exception(() =>
        {
            _changeTokenSource.Activate();
            _changeTokenSource.Activate();
            _changeTokenSource.Activate();
        });

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void Activate_MultipleTimes_ShouldTriggerCallbacksEachTime()
    {
        // Arrange
        var invokeCount = 0;
        _changeTokenSource.ChangeToken.RegisterChangeCallback(_ => invokeCount++, null);

        // Act
        _changeTokenSource.Activate();
        _changeTokenSource.Activate();
        _changeTokenSource.Activate();

        // Assert
        invokeCount.Should().Be(3);
    }
}
