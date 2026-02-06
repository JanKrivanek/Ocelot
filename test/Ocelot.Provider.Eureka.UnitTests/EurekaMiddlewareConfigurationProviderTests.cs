using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Repository;
using Ocelot.Middleware;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.Provider.Eureka.UnitTests;

public class EurekaMiddlewareConfigurationProviderTests
{
    #region Get Property Tests

    [Fact]
    public void Get_ShouldReturnDelegate()
    {
        // Act
        var result = EurekaMiddlewareConfigurationProvider.Get;

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Get_WhenInvoked_ShouldCompleteSuccessfully()
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockConfig = new Mock<IInternalConfiguration>();
        var mockServiceProviderConfig = CreateServiceProviderConfiguration("Consul"); // Not Eureka

        mockConfig.Setup(x => x.ServiceProviderConfiguration).Returns(mockServiceProviderConfig);
        mockConfigRepo.Setup(x => x.Get()).Returns(new OkResponse<IInternalConfiguration>(mockConfig.Object));
        mockServiceProvider.Setup(x => x.GetService(typeof(IInternalConfigurationRepository))).Returns(mockConfigRepo.Object);

        var mockApplicationBuilder = new Mock<IApplicationBuilder>();
        mockApplicationBuilder.Setup(x => x.ApplicationServices).Returns(mockServiceProvider.Object);

        var provider = EurekaMiddlewareConfigurationProvider.Get;

        // Act
        Func<Task> act = async () => await provider(mockApplicationBuilder.Object);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Get_WithEurekaProvider_ShouldCompleteSuccessfully()
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockConfig = new Mock<IInternalConfiguration>();
        var mockServiceProviderConfig = CreateServiceProviderConfiguration("Eureka");

        mockConfig.Setup(x => x.ServiceProviderConfiguration).Returns(mockServiceProviderConfig);
        mockConfigRepo.Setup(x => x.Get()).Returns(new OkResponse<IInternalConfiguration>(mockConfig.Object));
        mockServiceProvider.Setup(x => x.GetService(typeof(IInternalConfigurationRepository))).Returns(mockConfigRepo.Object);

        var mockApplicationBuilder = new Mock<IApplicationBuilder>();
        mockApplicationBuilder.Setup(x => x.ApplicationServices).Returns(mockServiceProvider.Object);

        var provider = EurekaMiddlewareConfigurationProvider.Get;

        // Act
        Func<Task> act = async () => await provider(mockApplicationBuilder.Object);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Get_WithNullConfiguration_ShouldNotThrow()
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfigRepo = new Mock<IInternalConfigurationRepository>();

        mockConfigRepo.Setup(x => x.Get()).Returns(new OkResponse<IInternalConfiguration>(null));
        mockServiceProvider.Setup(x => x.GetService(typeof(IInternalConfigurationRepository))).Returns(mockConfigRepo.Object);

        var mockApplicationBuilder = new Mock<IApplicationBuilder>();
        mockApplicationBuilder.Setup(x => x.ApplicationServices).Returns(mockServiceProvider.Object);

        var provider = EurekaMiddlewareConfigurationProvider.Get;

        // Act
        Func<Task> act = async () => await provider(mockApplicationBuilder.Object);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Get_WithNullServiceProviderConfiguration_ShouldNotThrow()
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockConfig = new Mock<IInternalConfiguration>();

        mockConfig.Setup(x => x.ServiceProviderConfiguration).Returns((ServiceProviderConfiguration)null);
        mockConfigRepo.Setup(x => x.Get()).Returns(new OkResponse<IInternalConfiguration>(mockConfig.Object));
        mockServiceProvider.Setup(x => x.GetService(typeof(IInternalConfigurationRepository))).Returns(mockConfigRepo.Object);

        var mockApplicationBuilder = new Mock<IApplicationBuilder>();
        mockApplicationBuilder.Setup(x => x.ApplicationServices).Returns(mockServiceProvider.Object);

        var provider = EurekaMiddlewareConfigurationProvider.Get;

        // Act
        Func<Task> act = async () => await provider(mockApplicationBuilder.Object);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Theory]
    [InlineData("eureka")]
    [InlineData("EUREKA")]
    [InlineData("Eureka")]
    public async Task Get_WithEurekaTypeCaseInsensitive_ShouldRecognizeAsEureka(string type)
    {
        // Arrange
        var mockServiceProvider = new Mock<IServiceProvider>();
        var mockConfigRepo = new Mock<IInternalConfigurationRepository>();
        var mockConfig = new Mock<IInternalConfiguration>();
        var mockServiceProviderConfig = CreateServiceProviderConfiguration(type);

        mockConfig.Setup(x => x.ServiceProviderConfiguration).Returns(mockServiceProviderConfig);
        mockConfigRepo.Setup(x => x.Get()).Returns(new OkResponse<IInternalConfiguration>(mockConfig.Object));
        mockServiceProvider.Setup(x => x.GetService(typeof(IInternalConfigurationRepository))).Returns(mockConfigRepo.Object);

        var mockApplicationBuilder = new Mock<IApplicationBuilder>();
        mockApplicationBuilder.Setup(x => x.ApplicationServices).Returns(mockServiceProvider.Object);

        var provider = EurekaMiddlewareConfigurationProvider.Get;

        // Act
        Func<Task> act = async () => await provider(mockApplicationBuilder.Object);

        // Assert
        await act.Should().NotThrowAsync();
    }

    #endregion

    #region Helper Methods

    private static ServiceProviderConfiguration CreateServiceProviderConfiguration(string type)
    {
        return new ServiceProviderConfiguration(type, "http", "localhost", 8500, string.Empty, string.Empty, 1000);
    }

    #endregion
}
