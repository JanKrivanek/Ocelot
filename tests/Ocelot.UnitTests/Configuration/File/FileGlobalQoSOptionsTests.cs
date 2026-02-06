using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalQoSOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalQoSOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileQoSOptions()
    {
        // Arrange & Act
        var sut = new FileGlobalQoSOptions();

        // Assert
        sut.Should().BeAssignableTo<FileQoSOptions>();
    }

    [Fact]
    public void DefaultConstructor_ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalQoSOptions();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void CopyConstructor_FileQoSOptions_ShouldCopyBaseClassProperties()
    {
        // Arrange
        var original = new FileQoSOptions
        {
            BreakDuration = 5000,
            MinimumThroughput = 10,
            FailureRatio = 0.5,
            SamplingDuration = 60000,
            Timeout = 30000
        };

        // Act
        var sut = new FileGlobalQoSOptions(original);

        // Assert
        sut.BreakDuration.Should().Be(original.BreakDuration);
        sut.MinimumThroughput.Should().Be(original.MinimumThroughput);
        sut.FailureRatio.Should().Be(original.FailureRatio);
        sut.SamplingDuration.Should().Be(original.SamplingDuration);
        sut.Timeout.Should().Be(original.Timeout);
    }

    [Fact]
    public void CopyConstructor_QoSOptions_ShouldCopyFromQoSOptions()
    {
        // Arrange
        var original = new QoSOptions
        {
            BreakDuration = 10000,
            MinimumThroughput = 20,
            FailureRatio = 0.75,
            SamplingDuration = 120000,
            Timeout = 60000
        };

        // Act
        var sut = new FileGlobalQoSOptions(original);

        // Assert
        sut.BreakDuration.Should().Be(original.BreakDuration);
        sut.MinimumThroughput.Should().Be(original.MinimumThroughput);
        sut.FailureRatio.Should().Be(original.FailureRatio);
        sut.SamplingDuration.Should().Be(original.SamplingDuration);
        sut.Timeout.Should().Be(original.Timeout);
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalQoSOptions();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions();

        // Act
        sut.RouteKeys = new HashSet<string> { "qos-1", "qos-2" };

        // Assert
        sut.RouteKeys.Should().HaveCount(2);
        sut.RouteKeys.Should().Contain("qos-1");
        sut.RouteKeys.Should().Contain("qos-2");
    }

    [Fact]
    public void RouteKeys_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions();
        var keys = new HashSet<string> { "key1" };

        // Act
        sut.RouteKeys = keys;

        // Assert
        sut.RouteKeys.Should().BeSameAs(keys);
    }

    [Fact]
    public void IRouteGroup_RouteKeys_ShouldReturnCorrectValue()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions
        {
            RouteKeys = new HashSet<string> { "qos-key" }
        };

        // Act
        IRouteGroup routeGroup = sut;

        // Assert
        routeGroup.RouteKeys.Should().Contain("qos-key");
    }

    [Fact]
    public void ShouldInheritBreakDurationProperty()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions();

        // Act
        sut.BreakDuration = 15000;

        // Assert
        sut.BreakDuration.Should().Be(15000);
    }

    [Fact]
    public void ShouldInheritMinimumThroughputProperty()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions();

        // Act
        sut.MinimumThroughput = 25;

        // Assert
        sut.MinimumThroughput.Should().Be(25);
    }

    [Fact]
    public void ShouldInheritFailureRatioProperty()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions();

        // Act
        sut.FailureRatio = 0.8;

        // Assert
        sut.FailureRatio.Should().Be(0.8);
    }

    [Fact]
    public void ShouldInheritSamplingDurationProperty()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions();

        // Act
        sut.SamplingDuration = 90000;

        // Assert
        sut.SamplingDuration.Should().Be(90000);
    }

    [Fact]
    public void ShouldInheritTimeoutProperty()
    {
        // Arrange
        var sut = new FileGlobalQoSOptions();

        // Act
        sut.Timeout = 45000;

        // Assert
        sut.Timeout.Should().Be(45000);
    }
}
