using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Moq;
using Newtonsoft.Json;
using Ocelot.Configuration.ChangeTracking;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;
using Ocelot.DependencyInjection;
using Ocelot.Responses;
using Xunit;
using FileSys = System.IO.File;

namespace Ocelot.UnitTests.Configuration.Repository;

public class DiskFileConfigurationRepositoryTests : IDisposable
{
    private readonly Mock<IWebHostEnvironment> _mockEnvironment;
    private readonly Mock<IOcelotConfigurationChangeTokenSource> _mockChangeTokenSource;
    private readonly string _testFolder;

    public DiskFileConfigurationRepositoryTests()
    {
        _mockEnvironment = new Mock<IWebHostEnvironment>();
        _mockChangeTokenSource = new Mock<IOcelotConfigurationChangeTokenSource>();
        _testFolder = Path.Combine(Path.GetTempPath(), $"OcelotTests_{Guid.NewGuid()}");
        Directory.CreateDirectory(_testFolder);

        // Set default environment name to empty
        _mockEnvironment.Setup(x => x.EnvironmentName).Returns(string.Empty);
    }

    public void Dispose()
    {
        // Clean up test folder
        if (Directory.Exists(_testFolder))
        {
            try
            {
                Directory.Delete(_testFolder, true);
            }
            catch
            {
                // Ignore cleanup failures
            }
        }
    }

    [Fact]
    public void Constructor_WithFolder_ShouldInitializeWithSpecifiedFolder()
    {
        // Act
        var exception = Record.Exception(() =>
            new DiskFileConfigurationRepository(_mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder));

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullFolder_ShouldUseAppContextBaseDirectory()
    {
        // Arrange
        // Creating files in AppContext.BaseDirectory for this test
        var primaryFile = Path.Combine(AppContext.BaseDirectory, ConfigurationBuilderExtensions.PrimaryConfigFile);
        var config = new FileConfiguration();
        FileSys.WriteAllText(primaryFile, JsonConvert.SerializeObject(config));

        try
        {
            // Act
            var exception = Record.Exception(() =>
                new DiskFileConfigurationRepository(_mockEnvironment.Object, _mockChangeTokenSource.Object, null));

            // Assert
            exception.Should().BeNull();
        }
        finally
        {
            // Cleanup
            if (FileSys.Exists(primaryFile))
            {
                FileSys.Delete(primaryFile);
            }
        }
    }

    [Fact]
    public async Task Get_WhenFileExists_ShouldReturnFileConfiguration()
    {
        // Arrange
        var expectedConfig = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = "/api/{everything}",
                    UpstreamPathTemplate = "/api/{everything}",
                    UpstreamHttpMethod = new HashSet<string> { "GET" }
                }
            }
        };
        var jsonContent = JsonConvert.SerializeObject(expectedConfig);
        var filePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(filePath, jsonContent);

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        // Act
        var result = await repository.Get();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OkResponse<FileConfiguration>>();
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data.Routes.Should().HaveCount(1);
        result.Data.Routes[0].DownstreamPathTemplate.Should().Be("/api/{everything}");
    }

    [Fact]
    public async Task Get_WithEnvironmentSpecificFile_ShouldReturnEnvironmentConfiguration()
    {
        // Arrange
        var envName = "Development";
        _mockEnvironment.Setup(x => x.EnvironmentName).Returns(envName);

        var expectedConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration
            {
                BaseUrl = "https://dev.example.com"
            }
        };
        var envFilePath = Path.Combine(_testFolder, $"ocelot.{envName}.json");
        await FileSys.WriteAllTextAsync(envFilePath, JsonConvert.SerializeObject(expectedConfig));

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        // Act
        var result = await repository.Get();

        // Assert
        result.Should().NotBeNull();
        result.Data.GlobalConfiguration.BaseUrl.Should().Be("https://dev.example.com");
    }

    [Fact]
    public async Task Get_WhenFileMissing_ShouldThrowException()
    {
        // Arrange
        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        // Act & Assert
        await Assert.ThrowsAsync<FileNotFoundException>(async () => await repository.Get());
    }

    [Fact]
    public async Task Set_ShouldWriteConfigurationToFile()
    {
        // Arrange
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = "/test",
                    UpstreamPathTemplate = "/test"
                }
            }
        };

        // Create initial files so the repository can read them
        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(primaryFilePath, "{}");

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        // Act
        var result = await repository.Set(config);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OkResponse>();
        result.IsError.Should().BeFalse();

        // Verify file content
        var savedContent = await FileSys.ReadAllTextAsync(primaryFilePath);
        var savedConfig = JsonConvert.DeserializeObject<FileConfiguration>(savedContent);
        savedConfig.Routes.Should().HaveCount(1);
        savedConfig.Routes[0].DownstreamPathTemplate.Should().Be("/test");
    }

    [Fact]
    public async Task Set_ShouldActivateChangeTokenSource()
    {
        // Arrange
        var config = new FileConfiguration();
        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(primaryFilePath, "{}");

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        // Act
        await repository.Set(config);

        // Assert
        _mockChangeTokenSource.Verify(x => x.Activate(), Times.Once);
    }

    [Fact]
    public async Task Set_ShouldOverwriteExistingFiles()
    {
        // Arrange
        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        var initialConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration { BaseUrl = "https://old.example.com" }
        };
        await FileSys.WriteAllTextAsync(primaryFilePath, JsonConvert.SerializeObject(initialConfig));

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        var newConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration { BaseUrl = "https://new.example.com" }
        };

        // Act
        await repository.Set(newConfig);

        // Assert
        var savedContent = await FileSys.ReadAllTextAsync(primaryFilePath);
        var savedConfig = JsonConvert.DeserializeObject<FileConfiguration>(savedContent);
        savedConfig.GlobalConfiguration.BaseUrl.Should().Be("https://new.example.com");
    }

    [Fact]
    public async Task Set_WithEnvironment_ShouldWriteToBothFiles()
    {
        // Arrange
        var envName = "Production";
        _mockEnvironment.Setup(x => x.EnvironmentName).Returns(envName);

        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        var envFilePath = Path.Combine(_testFolder, $"ocelot.{envName}.json");

        // Create initial file
        await FileSys.WriteAllTextAsync(envFilePath, "{}");

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        var config = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration { BaseUrl = "https://prod.example.com" }
        };

        // Act
        await repository.Set(config);

        // Assert - Both files should exist and have the same content
        FileSys.Exists(primaryFilePath).Should().BeTrue();
        FileSys.Exists(envFilePath).Should().BeTrue();

        var primaryContent = await FileSys.ReadAllTextAsync(primaryFilePath);
        var envContent = await FileSys.ReadAllTextAsync(envFilePath);
        primaryContent.Should().Be(envContent);
    }

    [Fact]
    public async Task Set_ShouldSerializeWithIndentation()
    {
        // Arrange
        var config = new FileConfiguration();
        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(primaryFilePath, "{}");

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        // Act
        await repository.Set(config);

        // Assert
        var savedContent = await FileSys.ReadAllTextAsync(primaryFilePath);
        savedContent.Should().Contain("\n"); // Indented formatting contains newlines
    }

    [Fact]
    public async Task Get_AfterSet_ShouldReturnSameConfiguration()
    {
        // Arrange
        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(primaryFilePath, "{}");

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = "/downstream",
                    UpstreamPathTemplate = "/upstream",
                    UpstreamHttpMethod = new HashSet<string> { "POST" }
                }
            },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                BaseUrl = "https://example.com",
                RequestIdKey = "RequestId"
            }
        };

        // Act
        await repository.Set(config);
        var result = await repository.Get();

        // Assert
        result.Data.Routes.Should().HaveCount(1);
        result.Data.Routes[0].DownstreamPathTemplate.Should().Be("/downstream");
        result.Data.Routes[0].UpstreamPathTemplate.Should().Be("/upstream");
        result.Data.GlobalConfiguration.BaseUrl.Should().Be("https://example.com");
        result.Data.GlobalConfiguration.RequestIdKey.Should().Be("RequestId");
    }

    [Fact]
    public async Task Set_ShouldDeleteAndRecreateFiles()
    {
        // Arrange
        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(primaryFilePath, "{\"old\":\"content\"}");

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        var config = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration { BaseUrl = "https://example.com" }
        };

        // Act
        await repository.Set(config);

        // Assert
        var content = await FileSys.ReadAllTextAsync(primaryFilePath);
        content.Should().NotContain("old");
    }

    [Fact]
    public async Task Get_WithComplexConfiguration_ShouldDeserializeCorrectly()
    {
        // Arrange
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = "/api/products/{id}",
                    UpstreamPathTemplate = "/products/{id}",
                    UpstreamHttpMethod = new HashSet<string> { "GET", "PUT", "DELETE" },
                    DownstreamScheme = "https",
                    DownstreamHostAndPorts = new List<FileHostAndPort>
                    {
                        new FileHostAndPort { Host = "localhost", Port = 5001 }
                    }
                }
            },
            DynamicRoutes = new List<FileDynamicRoute>
            {
                new FileDynamicRoute
                {
                    ServiceName = "product-service"
                }
            },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                BaseUrl = "https://gateway.example.com",
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    Host = "consul",
                    Port = 8500,
                    Type = "Consul"
                }
            }
        };

        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(primaryFilePath, JsonConvert.SerializeObject(config, Formatting.Indented));

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        // Act
        var result = await repository.Get();

        // Assert
        result.Data.Should().NotBeNull();
        result.Data.Routes.Should().HaveCount(1);
        result.Data.Routes[0].UpstreamHttpMethod.Should().BeEquivalentTo(new[] { "GET", "PUT", "DELETE" });
        result.Data.Routes[0].DownstreamHostAndPorts.Should().HaveCount(1);
        result.Data.DynamicRoutes.Should().HaveCount(1);
        result.Data.GlobalConfiguration.ServiceDiscoveryProvider.Type.Should().Be("Consul");
    }

    [Fact]
    public async Task Set_WithEmptyConfiguration_ShouldWriteEmptyJsonObject()
    {
        // Arrange
        var primaryFilePath = Path.Combine(_testFolder, ConfigurationBuilderExtensions.PrimaryConfigFile);
        await FileSys.WriteAllTextAsync(primaryFilePath, "{}");

        var repository = new DiskFileConfigurationRepository(
            _mockEnvironment.Object, _mockChangeTokenSource.Object, _testFolder);

        var config = new FileConfiguration();

        // Act
        await repository.Set(config);

        // Assert
        var content = await FileSys.ReadAllTextAsync(primaryFilePath);
        var savedConfig = JsonConvert.DeserializeObject<FileConfiguration>(content);
        savedConfig.Should().NotBeNull();
        savedConfig.Routes.Should().BeEmpty();
    }
}
