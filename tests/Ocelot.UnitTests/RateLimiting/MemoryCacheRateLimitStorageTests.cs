using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Ocelot.RateLimiting;
using Xunit;

namespace Ocelot.UnitTests.RateLimiting;

/// <summary>
/// Tests for <see cref="MemoryCacheRateLimitStorage"/>.
/// </summary>
public class MemoryCacheRateLimitStorageTests : IDisposable
{
    private readonly IMemoryCache _memoryCache;
    private readonly MemoryCacheRateLimitStorage _storage;

    public MemoryCacheRateLimitStorageTests()
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _storage = new MemoryCacheRateLimitStorage(_memoryCache);
    }

    public void Dispose()
    {
        _memoryCache.Dispose();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithMemoryCache_ShouldNotThrow()
    {
        // Arrange
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());

        // Act
        Action act = () => new MemoryCacheRateLimitStorage(memoryCache);

        // Assert
        act.Should().NotThrow();
    }

    #endregion

    #region Set Tests

    [Fact]
    public void Set_ShouldStoreCounter()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        var expiration = TimeSpan.FromMinutes(1);

        // Act
        _storage.Set(id, counter, expiration);

        // Assert
        var result = _storage.Get(id);
        result.Should().NotBeNull();
        result.Value.Total.Should().Be(5);
    }

    [Fact]
    public void Set_ShouldOverwriteExistingCounter()
    {
        // Arrange
        var id = "test-id";
        var counter1 = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        var counter2 = new RateLimitCounter(DateTime.UtcNow) { Total = 10 };
        var expiration = TimeSpan.FromMinutes(1);

        // Act
        _storage.Set(id, counter1, expiration);
        _storage.Set(id, counter2, expiration);

        // Assert
        var result = _storage.Get(id);
        result.Should().NotBeNull();
        result.Value.Total.Should().Be(10);
    }

    [Fact]
    public void Set_ShouldRespectExpiration()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        var expiration = TimeSpan.FromMilliseconds(50);

        // Act
        _storage.Set(id, counter, expiration);
        Thread.Sleep(100); // Wait for expiration

        // Assert
        var result = _storage.Get(id);
        result.Should().BeNull();
    }

    #endregion

    #region Get Tests

    [Fact]
    public void Get_WhenKeyExists_ShouldReturnCounter()
    {
        // Arrange
        var id = "test-id";
        var now = DateTime.UtcNow;
        var counter = new RateLimitCounter(now) { Total = 7 };
        _storage.Set(id, counter, TimeSpan.FromMinutes(1));

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().NotBeNull();
        result.Value.Total.Should().Be(7);
        result.Value.StartedAt.Should().BeCloseTo(now, TimeSpan.FromMilliseconds(10));
    }

    [Fact]
    public void Get_WhenKeyDoesNotExist_ShouldReturnNull()
    {
        // Arrange
        var id = "non-existent-id";

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Get_AfterExpiration_ShouldReturnNull()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        _storage.Set(id, counter, TimeSpan.FromMilliseconds(50));

        // Act
        Thread.Sleep(100);
        var result = _storage.Get(id);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region Exists Tests

    [Fact]
    public void Exists_WhenKeyExists_ShouldReturnTrue()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };
        _storage.Set(id, counter, TimeSpan.FromMinutes(1));

        // Act
        var result = _storage.Exists(id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Exists_WhenKeyDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        var id = "non-existent-id";

        // Act
        var result = _storage.Exists(id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Exists_AfterExpiration_ShouldReturnFalse()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };
        _storage.Set(id, counter, TimeSpan.FromMilliseconds(50));

        // Act
        Thread.Sleep(100);
        var result = _storage.Exists(id);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Remove Tests

    [Fact]
    public void Remove_WhenKeyExists_ShouldRemoveCounter()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        _storage.Set(id, counter, TimeSpan.FromMinutes(1));

        // Act
        _storage.Remove(id);

        // Assert
        _storage.Exists(id).Should().BeFalse();
        _storage.Get(id).Should().BeNull();
    }

    [Fact]
    public void Remove_WhenKeyDoesNotExist_ShouldNotThrow()
    {
        // Arrange
        var id = "non-existent-id";

        // Act
        Action act = () => _storage.Remove(id);

        // Assert
        act.Should().NotThrow();
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void IntegrationTest_FullWorkflow()
    {
        // Arrange
        var id = "integration-test-id";
        var now = DateTime.UtcNow;
        var expiration = TimeSpan.FromMinutes(1);

        // Act & Assert - Initial state
        _storage.Exists(id).Should().BeFalse();
        _storage.Get(id).Should().BeNull();

        // Set counter
        var counter1 = new RateLimitCounter(now) { Total = 1 };
        _storage.Set(id, counter1, expiration);
        _storage.Exists(id).Should().BeTrue();
        _storage.Get(id).Value.Total.Should().Be(1);

        // Update counter
        var counter2 = new RateLimitCounter(now) { Total = 5 };
        _storage.Set(id, counter2, expiration);
        _storage.Get(id).Value.Total.Should().Be(5);

        // Remove counter
        _storage.Remove(id);
        _storage.Exists(id).Should().BeFalse();
        _storage.Get(id).Should().BeNull();
    }

    [Fact]
    public void IntegrationTest_MultipleCounters()
    {
        // Arrange
        var now = DateTime.UtcNow;
        var expiration = TimeSpan.FromMinutes(1);
        var ids = new[] { "id-1", "id-2", "id-3" };

        // Act
        for (int i = 0; i < ids.Length; i++)
        {
            var counter = new RateLimitCounter(now) { Total = i + 1 };
            _storage.Set(ids[i], counter, expiration);
        }

        // Assert
        for (int i = 0; i < ids.Length; i++)
        {
            _storage.Exists(ids[i]).Should().BeTrue();
            _storage.Get(ids[i]).Value.Total.Should().Be(i + 1);
        }

        // Remove one
        _storage.Remove(ids[1]);
        _storage.Exists(ids[0]).Should().BeTrue();
        _storage.Exists(ids[1]).Should().BeFalse();
        _storage.Exists(ids[2]).Should().BeTrue();
    }

    #endregion

    #region Mocking Tests

    [Fact]
    public void Set_ShouldCallMemoryCacheSet()
    {
        // Arrange
        var mockCache = new Mock<IMemoryCache>();
        var mockCacheEntry = new Mock<ICacheEntry>();
        mockCache.Setup(x => x.CreateEntry(It.IsAny<object>())).Returns(mockCacheEntry.Object);
        var storage = new MemoryCacheRateLimitStorage(mockCache.Object);
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };

        // Act
        storage.Set(id, counter, TimeSpan.FromMinutes(1));

        // Assert
        mockCache.Verify(x => x.CreateEntry(id), Times.Once);
    }

    [Fact]
    public void Get_ShouldCallMemoryCacheTryGetValue()
    {
        // Arrange
        var mockCache = new Mock<IMemoryCache>();
        object outValue;
        mockCache.Setup(x => x.TryGetValue(It.IsAny<object>(), out outValue)).Returns(false);
        var storage = new MemoryCacheRateLimitStorage(mockCache.Object);
        var id = "test-id";

        // Act
        storage.Get(id);

        // Assert
        mockCache.Verify(x => x.TryGetValue(id, out outValue), Times.Once);
    }

    [Fact]
    public void Exists_ShouldCallMemoryCacheTryGetValue()
    {
        // Arrange
        var mockCache = new Mock<IMemoryCache>();
        object outValue;
        mockCache.Setup(x => x.TryGetValue(It.IsAny<object>(), out outValue)).Returns(false);
        var storage = new MemoryCacheRateLimitStorage(mockCache.Object);
        var id = "test-id";

        // Act
        storage.Exists(id);

        // Assert
        mockCache.Verify(x => x.TryGetValue(id, out outValue), Times.Once);
    }

    [Fact]
    public void Remove_ShouldCallMemoryCacheRemove()
    {
        // Arrange
        var mockCache = new Mock<IMemoryCache>();
        var storage = new MemoryCacheRateLimitStorage(mockCache.Object);
        var id = "test-id";

        // Act
        storage.Remove(id);

        // Assert
        mockCache.Verify(x => x.Remove(id), Times.Once);
    }

    #endregion
}
