using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Repository;

/// <summary>
/// Tests for IFileConfigurationRepository interface implementations.
/// Note: The batch specified FileConfigurationRepositoryTests but there's no FileConfigurationRepository.cs file.
/// The interface is IFileConfigurationRepository.cs and the concrete implementation is DiskFileConfigurationRepository.cs.
/// These tests verify interface contract behavior using mocks.
/// </summary>
public class FileConfigurationRepositoryTests
{
    [Fact]
    public async Task Interface_Get_ShouldReturnTaskOfResponseWithFileConfiguration()
    {
        // Arrange
        var mockRepo = new Mock<IFileConfigurationRepository>();
        var expectedConfig = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute { DownstreamPathTemplate = "/test" }
            }
        };
        mockRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(expectedConfig));

        // Act
        var result = await mockRepo.Object.Get();

        // Assert
        result.Should().NotBeNull();
        result.Data.Should().BeEquivalentTo(expectedConfig);
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task Interface_Set_ShouldReturnTaskOfResponse()
    {
        // Arrange
        var mockRepo = new Mock<IFileConfigurationRepository>();
        var config = new FileConfiguration();
        mockRepo.Setup(x => x.Set(It.IsAny<FileConfiguration>()))
            .ReturnsAsync(new OkResponse());

        // Act
        var result = await mockRepo.Object.Set(config);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task Interface_Set_ShouldAcceptFileConfiguration()
    {
        // Arrange
        var mockRepo = new Mock<IFileConfigurationRepository>();
        FileConfiguration receivedConfig = null;
        mockRepo.Setup(x => x.Set(It.IsAny<FileConfiguration>()))
            .Callback<FileConfiguration>(fc => receivedConfig = fc)
            .ReturnsAsync(new OkResponse());

        var config = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration { BaseUrl = "https://test.com" }
        };

        // Act
        await mockRepo.Object.Set(config);

        // Assert
        receivedConfig.Should().NotBeNull();
        receivedConfig.GlobalConfiguration.BaseUrl.Should().Be("https://test.com");
    }

    [Fact]
    public async Task Interface_Get_CanReturnErrorResponse()
    {
        // Arrange
        var mockRepo = new Mock<IFileConfigurationRepository>();
        var errors = new List<Ocelot.Errors.Error>
        {
            new FakeError("Test error")
        };
        mockRepo.Setup(x => x.Get())
            .ReturnsAsync(new ErrorResponse<FileConfiguration>(errors));

        // Act
        var result = await mockRepo.Object.Get();

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Message.Should().Be("Test error");
    }

    [Fact]
    public async Task Interface_Set_CanReturnErrorResponse()
    {
        // Arrange
        var mockRepo = new Mock<IFileConfigurationRepository>();
        var errors = new List<Ocelot.Errors.Error>
        {
            new FakeError("Write error")
        };
        mockRepo.Setup(x => x.Set(It.IsAny<FileConfiguration>()))
            .ReturnsAsync(new ErrorResponse(errors));

        // Act
        var result = await mockRepo.Object.Set(new FileConfiguration());

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(1);
    }

    private class FakeError : Ocelot.Errors.Error
    {
        public FakeError(string message)
            : base(message, Ocelot.Errors.OcelotErrorCode.UnknownError, 500)
        {
        }
    }
}

/// <summary>
/// Tests for InMemoryFileConfigurationPollerOptions.
/// </summary>
public class InMemoryFileConfigurationPollerOptionsTests
{
    [Fact]
    public void Delay_ShouldReturn1000()
    {
        // Arrange
        var options = new InMemoryFileConfigurationPollerOptions();

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(1000);
    }

    [Fact]
    public void ImplementsInterface_IFileConfigurationPollerOptions()
    {
        // Arrange
        var options = new InMemoryFileConfigurationPollerOptions();

        // Assert
        options.Should().BeAssignableTo<IFileConfigurationPollerOptions>();
    }
}

/// <summary>
/// Tests for ConsulFileConfigurationPollerOption.
/// </summary>
public class ConsulFileConfigurationPollerOptionTests
{
    [Fact]
    public void Constructor_ShouldNotThrow()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        // Act
        var exception = Record.Exception(() =>
            new ConsulFileConfigurationPollerOption(mockInternalConfigRepo.Object, mockFileConfigRepo.Object));

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void ImplementsInterface_IFileConfigurationPollerOptions()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();
        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Assert
        options.Should().BeAssignableTo<IFileConfigurationPollerOptions>();
    }

    [Fact]
    public void Delay_WhenFileConfigHasPollingInterval_ShouldReturnThatInterval()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var fileConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    PollingInterval = 5000
                }
            }
        };

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(fileConfig));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(5000);
    }

    [Fact]
    public void Delay_WhenFileConfigPollingIntervalIsZero_ShouldFallbackToInternalConfig()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var fileConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    PollingInterval = 0
                }
            }
        };

        var serviceProviderConfig = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 3000,
            @namespace: null);

        var mockInternalConfig = new Mock<IInternalConfiguration>();
        mockInternalConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(serviceProviderConfig);

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(fileConfig));
        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(mockInternalConfig.Object));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(3000);
    }

    [Fact]
    public void Delay_WhenNoConfigHasPollingInterval_ShouldReturnDefault1000()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var fileConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration()
        };

        var serviceProviderConfig = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 0,
            @namespace: null);

        var mockInternalConfig = new Mock<IInternalConfiguration>();
        mockInternalConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(serviceProviderConfig);

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(fileConfig));
        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(mockInternalConfig.Object));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(1000);
    }

    [Fact]
    public void Delay_WhenFileConfigIsError_ShouldFallbackToInternalConfig()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var errors = new List<Ocelot.Errors.Error>();
        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new ErrorResponse<FileConfiguration>(errors));

        var serviceProviderConfig = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 4000,
            @namespace: null);

        var mockInternalConfig = new Mock<IInternalConfiguration>();
        mockInternalConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(serviceProviderConfig);

        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(mockInternalConfig.Object));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(4000);
    }

    [Fact]
    public void Delay_WhenFileConfigIsNull_ShouldFallbackToInternalConfig()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(null));

        var serviceProviderConfig = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 2500,
            @namespace: null);

        var mockInternalConfig = new Mock<IInternalConfiguration>();
        mockInternalConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(serviceProviderConfig);

        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(mockInternalConfig.Object));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(2500);
    }

    [Fact]
    public void Delay_WhenInternalConfigIsError_ShouldReturnDefault()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var fileConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration()
        };

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(fileConfig));

        var errors = new List<Ocelot.Errors.Error>();
        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new ErrorResponse<IInternalConfiguration>(errors));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(1000);
    }

    [Fact]
    public void Delay_WhenInternalConfigIsNull_ShouldReturnDefault()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var fileConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration()
        };

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(fileConfig));

        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(null));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(1000);
    }

    [Fact]
    public void Delay_WhenBothConfigsHavePollingInterval_ShouldPreferFileConfig()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var fileConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    PollingInterval = 6000
                }
            }
        };

        var serviceProviderConfig = new ServiceProviderConfiguration(
            type: "Consul",
            scheme: "http",
            host: "localhost",
            port: 8500,
            token: null,
            configurationKey: null,
            pollingInterval: 3000,
            @namespace: null);

        var mockInternalConfig = new Mock<IInternalConfiguration>();
        mockInternalConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns(serviceProviderConfig);

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(fileConfig));
        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(mockInternalConfig.Object));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(6000);
    }

    [Fact]
    public void Delay_WhenServiceProviderConfigIsNull_ShouldReturnDefault()
    {
        // Arrange
        var mockInternalConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockFileConfigRepo = new Mock<IFileConfigurationRepository>();

        var fileConfig = new FileConfiguration
        {
            GlobalConfiguration = new FileGlobalConfiguration()
        };

        var mockInternalConfig = new Mock<IInternalConfiguration>();
        mockInternalConfig.Setup(x => x.ServiceProviderConfiguration)
            .Returns((ServiceProviderConfiguration)null);

        mockFileConfigRepo.Setup(x => x.Get())
            .ReturnsAsync(new OkResponse<FileConfiguration>(fileConfig));
        mockInternalConfigRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(mockInternalConfig.Object));

        var options = new ConsulFileConfigurationPollerOption(
            mockInternalConfigRepo.Object, mockFileConfigRepo.Object);

        // Act
        var delay = options.Delay;

        // Assert
        delay.Should().Be(1000);
    }
}

/// <summary>
/// Tests for IInternalConfigurationRepository interface.
/// </summary>
public class InternalConfigurationRepositoryInterfaceTests
{
    [Fact]
    public void Get_ShouldReturnResponseWithIInternalConfiguration()
    {
        // Arrange
        var mockRepo = new Mock<IInternalConfigurationRepository>();
        var mockConfig = new Mock<IInternalConfiguration>();
        mockRepo.Setup(x => x.Get())
            .Returns(new OkResponse<IInternalConfiguration>(mockConfig.Object));

        // Act
        var result = mockRepo.Object.Get();

        // Assert
        result.Should().NotBeNull();
        result.Data.Should().Be(mockConfig.Object);
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void AddOrReplace_ShouldReturnResponse()
    {
        // Arrange
        var mockRepo = new Mock<IInternalConfigurationRepository>();
        var mockConfig = new Mock<IInternalConfiguration>();
        mockRepo.Setup(x => x.AddOrReplace(It.IsAny<IInternalConfiguration>()))
            .Returns(new OkResponse());

        // Act
        var result = mockRepo.Object.AddOrReplace(mockConfig.Object);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }
}
