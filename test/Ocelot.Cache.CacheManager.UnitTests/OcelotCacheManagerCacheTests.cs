using CacheManager.Core;
using FluentAssertions;
using Moq;
using Xunit;

namespace Ocelot.Cache.CacheManager.UnitTests;

public class OcelotCacheManagerCacheTests
{
    private readonly Mock<ICacheManager<string>> _cacheManager;

    public OcelotCacheManagerCacheTests()
    {
        _cacheManager = new Mock<ICacheManager<string>>();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidCacheManager_ShouldInitialize()
    {
        // Arrange & Act
        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Assert
        cache.Should().NotBeNull();
    }

    #endregion

    #region Add Tests

    [Fact]
    public void Add_WithValidItem_ShouldStoreInCache()
    {
        // Arrange
        var key = "test-key";
        var value = "test-value";
        var region = "test-region";
        var ttl = TimeSpan.FromMinutes(5);

        _cacheManager
            .Setup(x => x.Add(It.IsAny<CacheItem<string>>()))
            .Returns(true);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.Add(key, value, region, ttl);

        // Assert
        result.Should().BeTrue();
        _cacheManager.Verify(x => x.Add(It.Is<CacheItem<string>>(ci =>
            ci.Key == key &&
            ci.Value == value &&
            ci.Region == region)), Times.Once);
    }

    [Fact]
    public void Add_WithTtl_ShouldRespectExpiration()
    {
        // Arrange
        var key = "test-key";
        var value = "test-value";
        var region = "test-region";
        var ttl = TimeSpan.FromMinutes(10);

        _cacheManager
            .Setup(x => x.Add(It.IsAny<CacheItem<string>>()))
            .Returns(true);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.Add(key, value, region, ttl);

        // Assert
        _cacheManager.Verify(x => x.Add(It.Is<CacheItem<string>>(ci =>
            ci.ExpirationMode == ExpirationMode.Absolute &&
            ci.ExpirationTimeout == ttl)), Times.Once);
    }

    [Fact]
    public void Add_WithRegion_ShouldStoreInCorrectRegion()
    {
        // Arrange
        var key = "test-key";
        var value = "test-value";
        var region = "specific-region";
        var ttl = TimeSpan.FromMinutes(5);

        _cacheManager
            .Setup(x => x.Add(It.IsAny<CacheItem<string>>()))
            .Returns(true);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.Add(key, value, region, ttl);

        // Assert
        _cacheManager.Verify(x => x.Add(It.Is<CacheItem<string>>(ci =>
            ci.Region == region)), Times.Once);
    }

    [Fact]
    public void Add_WithExistingKey_ShouldReturnFalse()
    {
        // Arrange
        var key = "existing-key";
        var value = "test-value";
        var region = "test-region";
        var ttl = TimeSpan.FromMinutes(5);

        _cacheManager
            .Setup(x => x.Add(It.IsAny<CacheItem<string>>()))
            .Returns(false);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.Add(key, value, region, ttl);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Add_WithShortTtl_ShouldStoreWithCorrectExpiration()
    {
        // Arrange
        var key = "test-key";
        var value = "test-value";
        var region = "test-region";
        var ttl = TimeSpan.FromMilliseconds(1);

        _cacheManager
            .Setup(x => x.Add(It.IsAny<CacheItem<string>>()))
            .Returns(true);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.Add(key, value, region, ttl);

        // Assert
        _cacheManager.Verify(x => x.Add(It.Is<CacheItem<string>>(ci =>
            ci.ExpirationTimeout == ttl)), Times.Once);
    }

    #endregion

    #region AddOrUpdate Tests

    [Fact]
    public void AddOrUpdate_WithNewKey_ShouldAddValue()
    {
        // Arrange
        var key = "new-key";
        var value = "test-value";
        var region = "test-region";
        var ttl = TimeSpan.FromMinutes(5);

        _cacheManager
            .Setup(x => x.AddOrUpdate(key, region, value, It.IsAny<Func<string, string>>()))
            .Returns(value);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.AddOrUpdate(key, value, region, ttl);

        // Assert
        result.Should().Be(value);
    }

    [Fact]
    public void AddOrUpdate_WithExistingKey_ShouldUpdateValue()
    {
        // Arrange
        var key = "existing-key";
        var newValue = "new-value";
        var region = "test-region";
        var ttl = TimeSpan.FromMinutes(5);

        _cacheManager
            .Setup(x => x.AddOrUpdate(key, region, newValue, It.IsAny<Func<string, string>>()))
            .Returns(newValue);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.AddOrUpdate(key, newValue, region, ttl);

        // Assert
        result.Should().Be(newValue);
        _cacheManager.Verify(x => x.AddOrUpdate(key, region, newValue, It.IsAny<Func<string, string>>()), Times.Once);
    }

    [Fact]
    public void AddOrUpdate_ShouldCallCacheManagerWithCorrectParameters()
    {
        // Arrange
        var key = "test-key";
        var value = "test-value";
        var region = "test-region";
        var ttl = TimeSpan.FromMinutes(5);

        _cacheManager
            .Setup(x => x.AddOrUpdate(key, region, value, It.IsAny<Func<string, string>>()))
            .Returns(value);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.AddOrUpdate(key, value, region, ttl);

        // Assert
        _cacheManager.Verify(x => x.AddOrUpdate(key, region, value, It.IsAny<Func<string, string>>()), Times.Once);
    }

    #endregion

    #region Get Tests

    [Fact]
    public void Get_WithExistingKey_ShouldReturnValue()
    {
        // Arrange
        var key = "test-key";
        var region = "test-region";
        var expectedValue = "cached-value";

        _cacheManager
            .Setup(x => x.Get<string>(key, region))
            .Returns(expectedValue);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.Get(key, region);

        // Assert
        result.Should().Be(expectedValue);
    }

    [Fact]
    public void Get_WithNonExistingKey_ShouldReturnDefault()
    {
        // Arrange
        var key = "non-existing-key";
        var region = "test-region";

        _cacheManager
            .Setup(x => x.Get<string>(key, region))
            .Returns((string)null);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.Get(key, region);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Get_WithRegion_ShouldGetFromCorrectRegion()
    {
        // Arrange
        var key = "test-key";
        var region = "specific-region";
        var expectedValue = "cached-value";

        _cacheManager
            .Setup(x => x.Get<string>(key, region))
            .Returns(expectedValue);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.Get(key, region);

        // Assert
        result.Should().Be(expectedValue);
        _cacheManager.Verify(x => x.Get<string>(key, region), Times.Once);
    }

    [Fact]
    public void Get_ShouldCallCacheManagerWithCorrectKeyAndRegion()
    {
        // Arrange
        var key = "test-key";
        var region = "test-region";

        _cacheManager
            .Setup(x => x.Get<string>(key, region))
            .Returns("value");

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.Get(key, region);

        // Assert
        _cacheManager.Verify(x => x.Get<string>(key, region), Times.Once);
    }

    #endregion

    #region TryGetValue Tests

    [Fact]
    public void TryGetValue_WithExistingKey_ShouldReturnTrueAndValue()
    {
        // Arrange
        var key = "test-key";
        var region = "test-region";
        var expectedValue = "cached-value";
        var cacheItem = new CacheItem<string>(key, region, expectedValue);

        _cacheManager
            .Setup(x => x.GetCacheItem(key, region))
            .Returns(cacheItem);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.TryGetValue(key, region, out var value);

        // Assert
        result.Should().BeTrue();
        value.Should().Be(expectedValue);
    }

    [Fact]
    public void TryGetValue_WithNonExistingKey_ShouldReturnFalseAndDefault()
    {
        // Arrange
        var key = "non-existing-key";
        var region = "test-region";

        _cacheManager
            .Setup(x => x.GetCacheItem(key, region))
            .Returns((CacheItem<string>)null);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        var result = cache.TryGetValue(key, region, out var value);

        // Assert
        result.Should().BeFalse();
        value.Should().BeNull();
    }

    [Fact]
    public void TryGetValue_WithRegion_ShouldSearchInCorrectRegion()
    {
        // Arrange
        var key = "test-key";
        var region = "specific-region";
        var cacheItem = new CacheItem<string>(key, region, "value");

        _cacheManager
            .Setup(x => x.GetCacheItem(key, region))
            .Returns(cacheItem);

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.TryGetValue(key, region, out _);

        // Assert
        _cacheManager.Verify(x => x.GetCacheItem(key, region), Times.Once);
    }

    #endregion

    #region ClearRegion Tests

    [Fact]
    public void ClearRegion_ShouldRemoveAllItemsInRegion()
    {
        // Arrange
        var region = "test-region";

        _cacheManager
            .Setup(x => x.ClearRegion(region));

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.ClearRegion(region);

        // Assert
        _cacheManager.Verify(x => x.ClearRegion(region), Times.Once);
    }

    [Fact]
    public void ClearRegion_WithEmptyRegion_ShouldStillCallCacheManager()
    {
        // Arrange
        var region = string.Empty;

        _cacheManager
            .Setup(x => x.ClearRegion(region));

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.ClearRegion(region);

        // Assert
        _cacheManager.Verify(x => x.ClearRegion(region), Times.Once);
    }

    [Fact]
    public void ClearRegion_WithSpecificRegion_ShouldOnlyClearThatRegion()
    {
        // Arrange
        var region = "region-to-clear";

        _cacheManager
            .Setup(x => x.ClearRegion(region));

        var cache = new OcelotCacheManagerCache<string>(_cacheManager.Object);

        // Act
        cache.ClearRegion(region);

        // Assert
        _cacheManager.Verify(x => x.ClearRegion(region), Times.Once);
        _cacheManager.Verify(x => x.ClearRegion(It.Is<string>(r => r != region)), Times.Never);
    }

    #endregion

    #region Complex Type Tests

    [Fact]
    public void Add_WithComplexType_ShouldStoreCorrectly()
    {
        // Arrange
        var complexCacheManager = new Mock<ICacheManager<TestComplexType>>();
        var key = "complex-key";
        var value = new TestComplexType { Id = 1, Name = "Test" };
        var region = "test-region";
        var ttl = TimeSpan.FromMinutes(5);

        complexCacheManager
            .Setup(x => x.Add(It.IsAny<CacheItem<TestComplexType>>()))
            .Returns(true);

        var cache = new OcelotCacheManagerCache<TestComplexType>(complexCacheManager.Object);

        // Act
        var result = cache.Add(key, value, region, ttl);

        // Assert
        result.Should().BeTrue();
        complexCacheManager.Verify(x => x.Add(It.Is<CacheItem<TestComplexType>>(ci =>
            ci.Key == key &&
            ci.Value.Id == 1 &&
            ci.Value.Name == "Test")), Times.Once);
    }

    [Fact]
    public void Get_WithComplexType_ShouldReturnCorrectValue()
    {
        // Arrange
        var complexCacheManager = new Mock<ICacheManager<TestComplexType>>();
        var key = "complex-key";
        var region = "test-region";
        var expectedValue = new TestComplexType { Id = 42, Name = "Cached" };

        complexCacheManager
            .Setup(x => x.Get<TestComplexType>(key, region))
            .Returns(expectedValue);

        var cache = new OcelotCacheManagerCache<TestComplexType>(complexCacheManager.Object);

        // Act
        var result = cache.Get(key, region);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(42);
        result.Name.Should().Be("Cached");
    }

    #endregion

    #region Helper Classes

    public class TestComplexType
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    #endregion
}
