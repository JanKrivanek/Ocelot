using CacheManager.Core;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Cache;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Xunit;

namespace Ocelot.Cache.CacheManager.UnitTests;

public class OcelotBuilderExtensionsTests
{
    #region AddCacheManager Tests

    [Fact]
    public void AddCacheManager_ShouldRegisterOcelotCacheForCachedResponse()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        services.Should().Contain(x =>
            x.ServiceType == typeof(IOcelotCache<CachedResponse>) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddCacheManager_ShouldRegisterOcelotCacheForInternalConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        services.Should().Contain(x =>
            x.ServiceType == typeof(IOcelotCache<IInternalConfiguration>) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddCacheManager_ShouldRegisterOcelotCacheForFileConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        services.Should().Contain(x =>
            x.ServiceType == typeof(IOcelotCache<FileConfiguration>) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddCacheManager_ShouldRegisterCacheManagerForCachedResponse()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        services.Should().Contain(x =>
            x.ServiceType == typeof(ICacheManager<CachedResponse>) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddCacheManager_ShouldRegisterCacheManagerForInternalConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        services.Should().Contain(x =>
            x.ServiceType == typeof(ICacheManager<IInternalConfiguration>) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddCacheManager_ShouldRegisterCacheManagerForFileConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        services.Should().Contain(x =>
            x.ServiceType == typeof(ICacheManager<FileConfiguration>) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddCacheManager_ShouldRegisterDefaultCacheKeyGenerator()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        services.Should().Contain(x =>
            x.ServiceType == typeof(ICacheKeyGenerator) &&
            x.ImplementationType == typeof(DefaultCacheKeyGenerator) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddCacheManager_ShouldReturnSameOcelotBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddCacheManager_ShouldRemoveExistingOcelotCacheRegistrations()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);

        // Pre-register some cache services
        services.AddSingleton<IOcelotCache<CachedResponse>>(Mock.Of<IOcelotCache<CachedResponse>>());

        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert - Should only have one registration
        var registrations = services.Where(x => x.ServiceType == typeof(IOcelotCache<CachedResponse>)).ToList();
        registrations.Should().HaveCount(1);
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void AddCacheManager_IOcelotCacheForCachedResponse_ShouldBeResolvable()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Act
        var provider = services.BuildServiceProvider();
        var cache = provider.GetService<IOcelotCache<CachedResponse>>();

        // Assert
        cache.Should().NotBeNull();
        cache.Should().BeOfType<OcelotCacheManagerCache<CachedResponse>>();
    }

    [Fact]
    public void AddCacheManager_IOcelotCacheForInternalConfiguration_ShouldBeResolvable()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Act
        var provider = services.BuildServiceProvider();
        var cache = provider.GetService<IOcelotCache<IInternalConfiguration>>();

        // Assert
        cache.Should().NotBeNull();
        cache.Should().BeOfType<OcelotCacheManagerCache<IInternalConfiguration>>();
    }

    [Fact]
    public void AddCacheManager_IOcelotCacheForFileConfiguration_ShouldBeResolvable()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Act
        var provider = services.BuildServiceProvider();
        var cache = provider.GetService<IOcelotCache<FileConfiguration>>();

        // Assert
        cache.Should().NotBeNull();
        cache.Should().BeOfType<OcelotCacheManagerCache<FileConfiguration>>();
    }

    [Fact]
    public void AddCacheManager_ICacheKeyGenerator_ShouldBeResolvable()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Act
        var provider = services.BuildServiceProvider();
        var keyGenerator = provider.GetService<ICacheKeyGenerator>();

        // Assert
        keyGenerator.Should().NotBeNull();
        keyGenerator.Should().BeOfType<DefaultCacheKeyGenerator>();
    }

    [Fact]
    public void AddCacheManager_WithDifferentCacheSettings_ShouldApplyConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        // Assert
        var provider = services.BuildServiceProvider();
        var cacheManager = provider.GetService<ICacheManager<CachedResponse>>();
        cacheManager.Should().NotBeNull();
    }

    [Fact]
    public void AddCacheManager_CacheShouldBeUsableForOperations()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);
        builder.AddCacheManager(settings =>
        {
            settings.WithDictionaryHandle();
        });

        var provider = services.BuildServiceProvider();
        var cache = provider.GetService<IOcelotCache<FileConfiguration>>();

        var fileConfig = new FileConfiguration();

        // Act
        var addResult = cache.Add("test-key", fileConfig, "test-region", TimeSpan.FromMinutes(5));
        var getResult = cache.Get("test-key", "test-region");

        // Assert
        addResult.Should().BeTrue();
        getResult.Should().NotBeNull();
    }

    #endregion
}
