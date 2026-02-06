using Consul;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Newtonsoft.Json;
using Ocelot.Cache;
using Ocelot.Configuration.File;
using Ocelot.Logging;
using Ocelot.Provider.Consul.Interfaces;
using Ocelot.Responses;
using System.Text;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class ConsulFileConfigurationRepositoryTests
{
    private readonly Mock<IOptions<FileConfiguration>> _fileConfiguration;
    private readonly Mock<IOcelotCache<FileConfiguration>> _cache;
    private readonly Mock<IConsulClientFactory> _clientFactory;
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IConsulClient> _consulClient;
    private readonly Mock<IKVEndpoint> _kvEndpoint;

    public ConsulFileConfigurationRepositoryTests()
    {
        _fileConfiguration = new Mock<IOptions<FileConfiguration>>();
        _cache = new Mock<IOcelotCache<FileConfiguration>>();
        _clientFactory = new Mock<IConsulClientFactory>();
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _consulClient = new Mock<IConsulClient>();
        _kvEndpoint = new Mock<IKVEndpoint>();

        _loggerFactory
            .Setup(x => x.CreateLogger<ConsulFileConfigurationRepository>())
            .Returns(_logger.Object);

        _consulClient.Setup(x => x.KV).Returns(_kvEndpoint.Object);

        _clientFactory
            .Setup(x => x.Get(It.IsAny<ConsulRegistryConfiguration>()))
            .Returns(_consulClient.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration();
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        // Act
        var repository = new ConsulFileConfigurationRepository(
            _fileConfiguration.Object,
            _cache.Object,
            _clientFactory.Object,
            _loggerFactory.Object);

        // Assert
        repository.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithEmptyConfigurationKey_ShouldUseDefaultKey()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration(configurationKey: string.Empty);
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        // Act
        var repository = new ConsulFileConfigurationRepository(
            _fileConfiguration.Object,
            _cache.Object,
            _clientFactory.Object,
            _loggerFactory.Object);

        // Assert
        repository.Should().NotBeNull();
        _clientFactory.Verify(x => x.Get(It.Is<ConsulRegistryConfiguration>(
            c => c.KeyOfServiceInConsul == "InternalConfiguration")), Times.Once);
    }

    [Fact]
    public void Constructor_WithCustomConfigurationKey_ShouldUseCustomKey()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration(configurationKey: "my-custom-key");
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        // Act
        var repository = new ConsulFileConfigurationRepository(
            _fileConfiguration.Object,
            _cache.Object,
            _clientFactory.Object,
            _loggerFactory.Object);

        // Assert
        repository.Should().NotBeNull();
        _clientFactory.Verify(x => x.Get(It.Is<ConsulRegistryConfiguration>(
            c => c.KeyOfServiceInConsul == "my-custom-key")), Times.Once);
    }

    #endregion

    #region Get Tests

    [Fact]
    public async Task Get_WithCachedConfiguration_ShouldReturnCached()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration();
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        var cachedConfig = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute { DownstreamPathTemplate = "/cached" }
            }
        };

        _cache
            .Setup(x => x.Get(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(cachedConfig);

        var repository = CreateRepository();

        // Act
        var result = await repository.Get();

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(cachedConfig);
        _kvEndpoint.Verify(x => x.Get(It.IsAny<string>(), default), Times.Never);
    }

    [Fact]
    public async Task Get_WithNoCacheAndNullConsulResponse_ShouldReturnNullData()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration();
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        _cache.Setup(x => x.Get(It.IsAny<string>(), It.IsAny<string>())).Returns((FileConfiguration)null);

        var queryResult = new QueryResult<KVPair>
        {
            Response = null
        };
        _kvEndpoint
            .Setup(x => x.Get(It.IsAny<string>(), default))
            .ReturnsAsync(queryResult);

        var repository = CreateRepository();

        // Act
        var result = await repository.Get();

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().BeNull();
    }

    [Fact]
    public async Task Get_WithNoCacheAndValidConsulResponse_ShouldReturnConfig()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration();
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        _cache.Setup(x => x.Get(It.IsAny<string>(), It.IsAny<string>())).Returns((FileConfiguration)null);

        var storedConfig = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute { DownstreamPathTemplate = "/from-consul" }
            }
        };

        var json = JsonConvert.SerializeObject(storedConfig);
        var bytes = Encoding.UTF8.GetBytes(json);

        var queryResult = new QueryResult<KVPair>
        {
            Response = new KVPair("InternalConfiguration") { Value = bytes }
        };
        _kvEndpoint
            .Setup(x => x.Get(It.IsAny<string>(), default))
            .ReturnsAsync(queryResult);

        var repository = CreateRepository();

        // Act
        var result = await repository.Get();

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data.Routes.Should().HaveCount(1);
        result.Data.Routes[0].DownstreamPathTemplate.Should().Be("/from-consul");
    }

    [Fact]
    public async Task Get_ShouldQueryConsulWithCorrectKey()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration(configurationKey: "my-key");
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        _cache.Setup(x => x.Get(It.IsAny<string>(), It.IsAny<string>())).Returns((FileConfiguration)null);

        var queryResult = new QueryResult<KVPair>
        {
            Response = null
        };
        _kvEndpoint
            .Setup(x => x.Get(It.IsAny<string>(), default))
            .ReturnsAsync(queryResult);

        var repository = CreateRepository();

        // Act
        await repository.Get();

        // Assert
        _kvEndpoint.Verify(x => x.Get("my-key", default), Times.Once);
    }

    #endregion

    #region Set Tests

    [Fact]
    public async Task Set_WithSuccessfulResponse_ShouldReturnOkAndUpdateCache()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration();
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        var writeResult = new WriteResult<bool>
        {
            Response = true,
            StatusCode = System.Net.HttpStatusCode.OK
        };
        _kvEndpoint
            .Setup(x => x.Put(It.IsAny<KVPair>(), default))
            .ReturnsAsync(writeResult);

        var repository = CreateRepository();
        var configToSet = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute { DownstreamPathTemplate = "/new-route" }
            }
        };

        // Act
        var result = await repository.Set(configToSet);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        _cache.Verify(x => x.AddOrUpdate(
            It.IsAny<string>(),
            configToSet,
            It.IsAny<string>(),
            It.IsAny<TimeSpan>()), Times.Once);
    }

    [Fact]
    public async Task Set_WithFailedResponse_ShouldReturnError()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration();
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        var writeResult = new WriteResult<bool>
        {
            Response = false,
            StatusCode = System.Net.HttpStatusCode.InternalServerError
        };
        _kvEndpoint
            .Setup(x => x.Put(It.IsAny<KVPair>(), default))
            .ReturnsAsync(writeResult);

        var repository = CreateRepository();
        var configToSet = new FileConfiguration();

        // Act
        var result = await repository.Set(configToSet);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Should().BeOfType<UnableToSetConfigInConsulError>();
    }

    [Fact]
    public async Task Set_ShouldSerializeConfigurationAsJson()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration();
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        KVPair capturedKvPair = null;
        var writeResult = new WriteResult<bool>
        {
            Response = true,
            StatusCode = System.Net.HttpStatusCode.OK
        };
        _kvEndpoint
            .Setup(x => x.Put(It.IsAny<KVPair>(), default))
            .Callback<KVPair, CancellationToken>((kvPair, ct) => capturedKvPair = kvPair)
            .ReturnsAsync(writeResult);

        var repository = CreateRepository();
        var configToSet = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration
            {
                BaseUrl = "http://localhost:5000"
            }
        };

        // Act
        await repository.Set(configToSet);

        // Assert
        capturedKvPair.Should().NotBeNull();
        capturedKvPair.Value.Should().NotBeNull();
        var json = Encoding.UTF8.GetString(capturedKvPair.Value);
        json.Should().Contain("http://localhost:5000");
    }

    [Fact]
    public async Task Set_ShouldUseCorrectKeyInKvPair()
    {
        // Arrange
        var fileConfig = CreateFileConfiguration(configurationKey: "custom-config-key");
        _fileConfiguration.Setup(x => x.Value).Returns(fileConfig);

        KVPair capturedKvPair = null;
        var writeResult = new WriteResult<bool>
        {
            Response = true,
            StatusCode = System.Net.HttpStatusCode.OK
        };
        _kvEndpoint
            .Setup(x => x.Put(It.IsAny<KVPair>(), default))
            .Callback<KVPair, CancellationToken>((kvPair, ct) => capturedKvPair = kvPair)
            .ReturnsAsync(writeResult);

        var repository = CreateRepository();

        // Act
        await repository.Set(new FileConfiguration());

        // Assert
        capturedKvPair.Should().NotBeNull();
        capturedKvPair.Key.Should().Be("custom-config-key");
    }

    #endregion

    #region Helper Methods

    private ConsulFileConfigurationRepository CreateRepository()
    {
        return new ConsulFileConfigurationRepository(
            _fileConfiguration.Object,
            _cache.Object,
            _clientFactory.Object,
            _loggerFactory.Object);
    }

    private FileConfiguration CreateFileConfiguration(string configurationKey = null)
    {
        return new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    Scheme = "http",
                    Host = "localhost",
                    Port = 8500,
                    ConfigurationKey = configurationKey,
                    Token = null
                }
            }
        };
    }

    #endregion
}
