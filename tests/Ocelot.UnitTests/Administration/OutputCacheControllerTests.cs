using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Ocelot.Administration;
using Ocelot.Cache;
using Xunit;

namespace Ocelot.UnitTests.Administration;

/// <summary>
/// Tests for <see cref="OutputCacheController"/>.
/// </summary>
public class OutputCacheControllerTests
{
    private readonly Mock<IOcelotCache<CachedResponse>> _mockCache;
    private readonly OutputCacheController _controller;

    public OutputCacheControllerTests()
    {
        _mockCache = new Mock<IOcelotCache<CachedResponse>>();
        _controller = new OutputCacheController(_mockCache.Object);
    }

    [Fact]
    public void Delete_WithRegion_CallsClearRegionAndReturnsNoContent()
    {
        // Arrange
        var region = "test-region";

        // Act
        var result = _controller.Delete(region);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        _mockCache.Verify(x => x.ClearRegion(region), Times.Once);
    }

    [Fact]
    public void Delete_WithEmptyRegion_ClearsEmptyRegion()
    {
        // Arrange
        var region = string.Empty;

        // Act
        var result = _controller.Delete(region);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        _mockCache.Verify(x => x.ClearRegion(region), Times.Once);
    }

    [Fact]
    public void Delete_WithNullRegion_ClearsNullRegion()
    {
        // Arrange
        string region = null;

        // Act
        var result = _controller.Delete(region);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        _mockCache.Verify(x => x.ClearRegion(null), Times.Once);
    }

    [Fact]
    public void Delete_WithSpecialCharactersInRegion_ClearsRegion()
    {
        // Arrange
        var region = "test-region/sub-region/with-special!@#$%chars";

        // Act
        var result = _controller.Delete(region);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        _mockCache.Verify(x => x.ClearRegion(region), Times.Once);
    }

    [Fact]
    public void Delete_CalledMultipleTimes_CallsClearRegionEachTime()
    {
        // Arrange
        var region1 = "region1";
        var region2 = "region2";

        // Act
        _controller.Delete(region1);
        _controller.Delete(region2);

        // Assert
        _mockCache.Verify(x => x.ClearRegion(region1), Times.Once);
        _mockCache.Verify(x => x.ClearRegion(region2), Times.Once);
    }
}
