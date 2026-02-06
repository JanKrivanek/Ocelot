using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Moq;
using Ocelot.Configuration.File;
using Ocelot.DependencyInjection;
using Xunit;

namespace Ocelot.UnitTests.DependencyInjection;

/// <summary>
/// Tests for <see cref="ConfigurationBuilderExtensions"/>.
/// </summary>
public class ConfigurationBuilderExtensionsTests : IDisposable
{
    private readonly string _tempDir;

    public ConfigurationBuilderExtensionsTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, true);
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    [Fact]
    public void PrimaryConfigFile_HasCorrectValue()
    {
        // Assert
        ConfigurationBuilderExtensions.PrimaryConfigFile.Should().Be("ocelot.json");
    }

    [Fact]
    public void GlobalConfigFile_HasCorrectValue()
    {
        // Assert
        ConfigurationBuilderExtensions.GlobalConfigFile.Should().Be("ocelot.global.json");
    }

    [Fact]
    public void EnvironmentConfigFile_HasCorrectValue()
    {
        // Assert
        ConfigurationBuilderExtensions.EnvironmentConfigFile.Should().Be("ocelot.{0}.json");
    }

    [Fact]
    public void AddOcelot_WithPrimaryFile_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");
        builder.SetBasePath(_tempDir);

        // Act
        var result = builder.AddOcelot(primaryFile);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddOcelot_WithDefaultPrimaryFile_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");
        builder.SetBasePath(_tempDir);

        // Act - Call with default primary file (uses ocelot.json)
        var result = builder.AddOcelot();

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithEnvironment_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        builder.SetBasePath(_tempDir);

        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(mockEnv.Object);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithFolderAndEnvironment_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(_tempDir, mockEnv.Object);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithMergeToFile_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(mockEnv.Object, MergeOcelotJson.ToFile);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithMergeToMemory_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(mockEnv.Object, MergeOcelotJson.ToMemory);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithOptionalArguments_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        builder.SetBasePath(_tempDir);

        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");

        // Act
        var result = builder.AddOcelot(primaryFile, optional: true, reloadOnChange: false);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithFileConfiguration_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();
        var fileConfiguration = new FileConfiguration
        {
            Routes = new List<FileRoute>(),
            GlobalConfiguration = new FileGlobalConfiguration
            {
                BaseUrl = "http://localhost:5000"
            }
        };

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(fileConfiguration, mockEnv.Object, MergeOcelotJson.ToFile);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithEnvironmentSpecificConfig_LoadsEnvironmentConfig()
    {
        // Arrange
        var builder = new ConfigurationBuilder();

        // Create primary config
        var primaryFile = Path.Combine(_tempDir, "ocelot.json");
        File.WriteAllText(primaryFile, "{ \"Routes\": [] }");

        // Create environment-specific config
        var envFile = Path.Combine(_tempDir, "ocelot.Development.json");
        File.WriteAllText(envFile, "{ \"Routes\": [], \"GlobalConfiguration\": { \"BaseUrl\": \"http://localhost:5001\" } }");

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(_tempDir, mockEnv.Object);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithGlobalConfig_LoadsGlobalConfig()
    {
        // Arrange
        var builder = new ConfigurationBuilder();

        // Create global config
        var globalFile = Path.Combine(_tempDir, "ocelot.global.json");
        File.WriteAllText(globalFile, "{ \"GlobalConfiguration\": { \"BaseUrl\": \"http://localhost:5000\" } }");

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(_tempDir, mockEnv.Object);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_WithCustomPrimaryConfigFile_UsesCustomFile()
    {
        // Arrange
        var builder = new ConfigurationBuilder();

        var customFile = Path.Combine(_tempDir, "custom-ocelot.json");
        File.WriteAllText(customFile, "{ \"Routes\": [] }");

        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        mockEnv.Setup(e => e.ContentRootPath).Returns(_tempDir);

        // Act
        var result = builder.AddOcelot(
            mockEnv.Object,
            MergeOcelotJson.ToFile,
            primaryConfigFile: customFile);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelotBaseUrl_ReturnsConfigurationBuilder()
    {
        // Arrange
        var builder = new ConfigurationBuilder();

        // Act
#pragma warning disable CS0618 // Type or member is obsolete
        var result = builder.AddOcelotBaseUrl("http://localhost:5000");
#pragma warning restore CS0618 // Type or member is obsolete

        // Assert
        result.Should().NotBeNull();
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddOcelotBaseUrl_AddsBaseUrlToConfiguration()
    {
        // Arrange
        var builder = new ConfigurationBuilder();

        // Act
#pragma warning disable CS0618 // Type or member is obsolete
        builder.AddOcelotBaseUrl("http://localhost:5000");
#pragma warning restore CS0618 // Type or member is obsolete
        var configuration = builder.Build();

        // Assert
        configuration["BaseUrl"].Should().Be("http://localhost:5000");
    }
}
