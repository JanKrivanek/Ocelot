using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class ConsulMiddlewareConfigurationProviderTests
{
    private readonly Mock<IApplicationBuilder> _applicationBuilder;
    private readonly Mock<IServiceProvider> _serviceProvider;
    private readonly Mock<IFileConfigurationRepository> _fileConfigRepository;
    private readonly Mock<IOptionsMonitor<FileConfiguration>> _fileConfig;
    private readonly Mock<IInternalConfigurationCreator> _internalConfigCreator;
    private readonly Mock<IInternalConfigurationRepository> _internalConfigRepo;

    public ConsulMiddlewareConfigurationProviderTests()
    {
        _applicationBuilder = new Mock<IApplicationBuilder>();
        _serviceProvider = new Mock<IServiceProvider>();
        _fileConfigRepository = new Mock<IFileConfigurationRepository>();
        _fileConfig = new Mock<IOptionsMonitor<FileConfiguration>>();
        _internalConfigCreator = new Mock<IInternalConfigurationCreator>();
        _internalConfigRepo = new Mock<IInternalConfigurationRepository>();

        _applicationBuilder
            .Setup(x => x.ApplicationServices)
            .Returns(_serviceProvider.Object);

        _serviceProvider
            .Setup(x => x.GetService(typeof(IFileConfigurationRepository)))
            .Returns(_fileConfigRepository.Object);
        _serviceProvider
            .Setup(x => x.GetService(typeof(IOptionsMonitor<FileConfiguration>)))
            .Returns(_fileConfig.Object);
        _serviceProvider
            .Setup(x => x.GetService(typeof(IInternalConfigurationCreator)))
            .Returns(_internalConfigCreator.Object);
        _serviceProvider
            .Setup(x => x.GetService(typeof(IInternalConfigurationRepository)))
            .Returns(_internalConfigRepo.Object);
    }

    #region Get Delegate Tests

    [Fact]
    public void Get_ShouldReturnDelegate()
    {
        // Arrange & Act
        var getDelegate = ConsulMiddlewareConfigurationProvider.Get;

        // Assert
        getDelegate.Should().NotBeNull();
    }

    [Fact]
    public async Task Get_WithNonConsulRepository_ShouldNotProcessConsulConfig()
    {
        // Arrange
        var nonConsulRepo = new Mock<IFileConfigurationRepository>();
        _serviceProvider
            .Setup(x => x.GetService(typeof(IFileConfigurationRepository)))
            .Returns(nonConsulRepo.Object);

        // Act
        await ConsulMiddlewareConfigurationProvider.Get(_applicationBuilder.Object);

        // Assert
        nonConsulRepo.Verify(x => x.Get(), Times.Never);
    }

    [Fact]
    public void Get_DelegateType_ShouldBeOcelotMiddlewareConfigurationDelegate()
    {
        // Arrange & Act
        var getDelegate = ConsulMiddlewareConfigurationProvider.Get;

        // Assert
        getDelegate.Should().BeOfType<Ocelot.Middleware.OcelotMiddlewareConfigurationDelegate>();
    }

    [Fact]
    public async Task Get_WhenNotUsingConsul_ShouldCompleteWithoutError()
    {
        // Arrange - using default mock (not ConsulFileConfigurationRepository)
        
        // Act
        var act = async () => await ConsulMiddlewareConfigurationProvider.Get(_applicationBuilder.Object);

        // Assert
        await act.Should().NotThrowAsync();
    }

    #endregion
}
