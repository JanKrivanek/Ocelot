using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Moq;
using Newtonsoft.Json;
using Ocelot.RateLimiting;
using System.Text;
using Xunit;

namespace Ocelot.UnitTests.RateLimiting;

/// <summary>
/// Tests for <see cref="DistributedCacheRateLimitStorage"/>.
/// </summary>
public class DistributedCacheRateLimitStorageTests
{
    private readonly Mock<IDistributedCache> _mockCache;
    private readonly DistributedCacheRateLimitStorage _storage;

    public DistributedCacheRateLimitStorageTests()
    {
        _mockCache = new Mock<IDistributedCache>();
        _storage = new DistributedCacheRateLimitStorage(_mockCache.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithDistributedCache_ShouldNotThrow()
    {
        // Arrange
        var mockCache = new Mock<IDistributedCache>();

        // Act
        Action act = () => new DistributedCacheRateLimitStorage(mockCache.Object);

        // Assert
        act.Should().NotThrow();
    }

    #endregion

    #region Set Tests

    [Fact]
    public void Set_ShouldCallSetWithSerializedCounter()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 5 };
        var expiration = TimeSpan.FromMinutes(1);
        byte[] capturedValue = null;
        DistributedCacheEntryOptions capturedOptions = null;

        _mockCache.Setup(x => x.Set(
            It.IsAny<string>(),
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>()))
            .Callback<string, byte[], DistributedCacheEntryOptions>((key, value, options) =>
            {
                capturedValue = value;
                capturedOptions = options;
            });

        // Act
        _storage.Set(id, counter, expiration);

        // Assert
        _mockCache.Verify(x => x.Set(id, It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>()), Times.Once);
        capturedValue.Should().NotBeNull();

        // Verify the serialized value can be deserialized back
        var jsonString = Encoding.UTF8.GetString(capturedValue);
        var deserializedCounter = JsonConvert.DeserializeObject<RateLimitCounter>(jsonString);
        deserializedCounter.Total.Should().Be(5);
    }

    [Fact]
    public void Set_ShouldSetAbsoluteExpiration()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };
        var expiration = TimeSpan.FromMinutes(5);
        DistributedCacheEntryOptions capturedOptions = null;

        _mockCache.Setup(x => x.Set(
            It.IsAny<string>(),
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>()))
            .Callback<string, byte[], DistributedCacheEntryOptions>((_, _, options) =>
            {
                capturedOptions = options;
            });

        // Act
        _storage.Set(id, counter, expiration);

        // Assert
        capturedOptions.Should().NotBeNull();
        capturedOptions.AbsoluteExpirationRelativeToNow.Should().Be(expiration);
    }

    [Fact]
    public void Set_ShouldSerializeAllCounterProperties()
    {
        // Arrange
        var id = "test-id";
        var startedAt = DateTime.UtcNow;
        var exceededAt = DateTime.UtcNow.AddSeconds(5);
        var counter = new RateLimitCounter(startedAt, exceededAt, 10);
        var expiration = TimeSpan.FromMinutes(1);
        byte[] capturedValue = null;

        _mockCache.Setup(x => x.Set(
            It.IsAny<string>(),
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>()))
            .Callback<string, byte[], DistributedCacheEntryOptions>((_, value, _) =>
            {
                capturedValue = value;
            });

        // Act
        _storage.Set(id, counter, expiration);

        // Assert
        var jsonString = Encoding.UTF8.GetString(capturedValue);
        var deserializedCounter = JsonConvert.DeserializeObject<RateLimitCounter>(jsonString);
        deserializedCounter.StartedAt.Should().BeCloseTo(startedAt, TimeSpan.FromMilliseconds(10));
        deserializedCounter.ExceededAt.Should().BeCloseTo(exceededAt, TimeSpan.FromMilliseconds(10));
        deserializedCounter.Total.Should().Be(10);
    }

    #endregion

    #region Get Tests

    [Fact]
    public void Get_WhenKeyExists_ShouldReturnDeserializedCounter()
    {
        // Arrange
        var id = "test-id";
        var now = DateTime.UtcNow;
        var counter = new RateLimitCounter(now) { Total = 7 };
        var serialized = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(counter));

        _mockCache.Setup(x => x.Get(id)).Returns(serialized);

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().NotBeNull();
        result.Value.Total.Should().Be(7);
    }

    [Fact]
    public void Get_WhenKeyDoesNotExist_ShouldReturnNull()
    {
        // Arrange
        var id = "non-existent-id";
        _mockCache.Setup(x => x.Get(id)).Returns((byte[])null);

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Get_WhenValueIsEmpty_ShouldReturnNull()
    {
        // Arrange
        var id = "test-id";
        _mockCache.Setup(x => x.Get(id)).Returns(Array.Empty<byte>());

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Get_ShouldCallGetOnce()
    {
        // Arrange
        var id = "test-id";
        _mockCache.Setup(x => x.Get(id)).Returns((byte[])null);

        // Act
        _storage.Get(id);

        // Assert
        _mockCache.Verify(x => x.Get(id), Times.Once);
    }

    [Fact]
    public void Get_WhenExceededAtIsNull_ShouldDeserializeCorrectly()
    {
        // Arrange
        var id = "test-id";
        var now = DateTime.UtcNow;
        var counter = new RateLimitCounter(now) { Total = 3 }; // ExceededAt is null
        var serialized = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(counter));

        _mockCache.Setup(x => x.Get(id)).Returns(serialized);

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().NotBeNull();
        result.Value.ExceededAt.Should().BeNull();
        result.Value.Total.Should().Be(3);
    }

    [Fact]
    public void Get_WhenExceededAtHasValue_ShouldDeserializeCorrectly()
    {
        // Arrange
        var id = "test-id";
        var startedAt = DateTime.UtcNow;
        var exceededAt = DateTime.UtcNow.AddSeconds(10);
        var counter = new RateLimitCounter(startedAt, exceededAt, 15);
        var serialized = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(counter));

        _mockCache.Setup(x => x.Get(id)).Returns(serialized);

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().NotBeNull();
        result.Value.ExceededAt.Should().NotBeNull();
        result.Value.ExceededAt.Value.Should().BeCloseTo(exceededAt, TimeSpan.FromMilliseconds(10));
    }

    #endregion

    #region Exists Tests

    [Fact]
    public void Exists_WhenKeyExists_ShouldReturnTrue()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };
        var serialized = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(counter));

        _mockCache.Setup(x => x.Get(id)).Returns(serialized);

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
        _mockCache.Setup(x => x.Get(id)).Returns((byte[])null);

        // Act
        var result = _storage.Exists(id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Exists_WhenValueIsEmpty_ShouldReturnFalse()
    {
        // Arrange
        var id = "test-id";
        _mockCache.Setup(x => x.Get(id)).Returns(Array.Empty<byte>());

        // Act
        var result = _storage.Exists(id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Exists_ShouldCallGetOnce()
    {
        // Arrange
        var id = "test-id";
        _mockCache.Setup(x => x.Get(id)).Returns((byte[])null);

        // Act
        _storage.Exists(id);

        // Assert
        _mockCache.Verify(x => x.Get(id), Times.Once);
    }

    #endregion

    #region Remove Tests

    [Fact]
    public void Remove_ShouldCallRemoveOnCache()
    {
        // Arrange
        var id = "test-id";

        // Act
        _storage.Remove(id);

        // Assert
        _mockCache.Verify(x => x.Remove(id), Times.Once);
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

    #region JSON Serialization Tests

    [Fact]
    public void RoundTrip_ShouldPreserveAllFields()
    {
        // Arrange
        var id = "roundtrip-test";
        var startedAt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);
        var exceededAt = new DateTime(2024, 1, 15, 10, 30, 5, DateTimeKind.Utc);
        var originalCounter = new RateLimitCounter(startedAt, exceededAt, 42);

        byte[] storedValue = null;
        _mockCache.Setup(x => x.Set(
            It.IsAny<string>(),
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>()))
            .Callback<string, byte[], DistributedCacheEntryOptions>((_, value, _) =>
            {
                storedValue = value;
            });
        _mockCache.Setup(x => x.Get(id)).Returns(() => storedValue);

        // Act
        _storage.Set(id, originalCounter, TimeSpan.FromMinutes(1));
        var retrievedCounter = _storage.Get(id);

        // Assert
        retrievedCounter.Should().NotBeNull();
        retrievedCounter.Value.StartedAt.Should().Be(startedAt);
        retrievedCounter.Value.ExceededAt.Should().Be(exceededAt);
        retrievedCounter.Value.Total.Should().Be(42);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Set_WithZeroExpiration_ShouldThrowArgumentOutOfRange()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };

        // Act
        Action act = () => _storage.Set(id, counter, TimeSpan.Zero);

        // Assert - DistributedCacheEntryOptions doesn't allow zero or negative expiration
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Set_WithLargeTotal_ShouldSerializeCorrectly()
    {
        // Arrange
        var id = "test-id";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = long.MaxValue };
        byte[] capturedValue = null;

        _mockCache.Setup(x => x.Set(
            It.IsAny<string>(),
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>()))
            .Callback<string, byte[], DistributedCacheEntryOptions>((_, value, _) =>
            {
                capturedValue = value;
            });

        // Act
        _storage.Set(id, counter, TimeSpan.FromMinutes(1));

        // Assert
        var jsonString = Encoding.UTF8.GetString(capturedValue);
        var deserializedCounter = JsonConvert.DeserializeObject<RateLimitCounter>(jsonString);
        deserializedCounter.Total.Should().Be(long.MaxValue);
    }

    [Fact]
    public void Get_WithSpecialCharactersInId_ShouldWork()
    {
        // Arrange
        var id = "test-id!@#$%^&*()";
        var counter = new RateLimitCounter(DateTime.UtcNow) { Total = 1 };
        var serialized = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(counter));

        _mockCache.Setup(x => x.Get(id)).Returns(serialized);

        // Act
        var result = _storage.Get(id);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region Integration-Like Tests (Using Real Serialization)

    [Fact]
    public void Integration_SetAndGet_ShouldMaintainDataIntegrity()
    {
        // Arrange
        var id = "integration-test";
        var now = DateTime.UtcNow;
        var counter = new RateLimitCounter(now) { Total = 100 };
        byte[] storedJson = null;

        _mockCache.Setup(x => x.Set(
            It.IsAny<string>(),
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>()))
            .Callback<string, byte[], DistributedCacheEntryOptions>((_, json, _) =>
            {
                storedJson = json;
            });

        _mockCache.Setup(x => x.Get(id)).Returns(() => storedJson);

        // Act
        _storage.Set(id, counter, TimeSpan.FromMinutes(1));
        var retrieved = _storage.Get(id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved.Value.Total.Should().Be(100);
        retrieved.Value.StartedAt.Should().BeCloseTo(now, TimeSpan.FromMilliseconds(10));
    }

    #endregion
}
