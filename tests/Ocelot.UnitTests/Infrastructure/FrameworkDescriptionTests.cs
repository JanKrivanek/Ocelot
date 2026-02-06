using FluentAssertions;
using Ocelot.Infrastructure;
using System.Runtime.InteropServices;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure;

/// <summary>
/// Tests for the FrameworkDescription class.
/// </summary>
public class FrameworkDescriptionTests
{
    private readonly FrameworkDescription _frameworkDescription;

    public FrameworkDescriptionTests()
    {
        _frameworkDescription = new FrameworkDescription();
    }

    [Fact]
    public void Get_ShouldReturnRuntimeFrameworkDescription()
    {
        // Act
        var result = _frameworkDescription.Get();

        // Assert
        result.Should().Be(RuntimeInformation.FrameworkDescription);
    }

    [Fact]
    public void Get_ShouldNotBeNullOrEmpty()
    {
        // Act
        var result = _frameworkDescription.Get();

        // Assert
        result.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Get_ShouldContainDotNetInfo()
    {
        // Act
        var result = _frameworkDescription.Get();

        // Assert
        result.Should().Contain(".NET");
    }

    [Fact]
    public void Get_MultipleCalls_ShouldReturnConsistentValue()
    {
        // Act
        var result1 = _frameworkDescription.Get();
        var result2 = _frameworkDescription.Get();

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public void Get_ImplementsInterface_ShouldWork()
    {
        // Arrange
        IFrameworkDescription description = _frameworkDescription;

        // Act
        var result = description.Get();

        // Assert
        result.Should().NotBeNullOrEmpty();
    }
}
