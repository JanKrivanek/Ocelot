using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.ServiceDiscovery.Providers;
using Steeltoe.Discovery;
using Xunit;

namespace Ocelot.Provider.Eureka.UnitTests;

public class EurekaProviderFactoryTests
{
    private readonly Mock<IServiceProvider> _serviceProvider;
    private readonly Mock<IDiscoveryClient> _discoveryClient;

    public EurekaProviderFactoryTests()
    {
        _serviceProvider = new Mock<IServiceProvider>();
        _discoveryClient = new Mock<IDiscoveryClient>();
    }

    #region Get Property Tests

    [Fact]
    public void Get_ShouldReturnDelegate()
    {
        // Act
        var result = EurekaProviderFactory.Get;

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region CreateProvider Tests

    [Fact]
    public void Get_WithEurekaType_ShouldReturnEurekaProvider()
    {
        // Arrange
        var config = CreateServiceProviderConfiguration("Eureka");
        var route = CreateDownstreamRoute("test-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(_discoveryClient.Object);

        // Act
        var result = EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<Eureka>();
    }

    [Fact]
    public void Get_WithEurekaTypeLowerCase_ShouldReturnEurekaProvider()
    {
        // Arrange
        var config = CreateServiceProviderConfiguration("eureka");
        var route = CreateDownstreamRoute("test-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(_discoveryClient.Object);

        // Act
        var result = EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<Eureka>();
    }

    [Fact]
    public void Get_WithEurekaTypeUpperCase_ShouldReturnEurekaProvider()
    {
        // Arrange
        var config = CreateServiceProviderConfiguration("EUREKA");
        var route = CreateDownstreamRoute("test-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(_discoveryClient.Object);

        // Act
        var result = EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<Eureka>();
    }

    [Fact]
    public void Get_WithNonEurekaType_ShouldReturnNull()
    {
        // Arrange
        var config = CreateServiceProviderConfiguration("Consul");
        var route = CreateDownstreamRoute("test-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(_discoveryClient.Object);

        // Act
        var result = EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Get_WithMissingDiscoveryClient_ShouldThrowNullReferenceException()
    {
        // Arrange
        var config = CreateServiceProviderConfiguration("Eureka");
        var route = CreateDownstreamRoute("test-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(null);

        // Act
        var act = () => EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        act.Should().Throw<NullReferenceException>()
            .WithMessage("*IDiscoveryClient*");
    }

    [Fact]
    public void Get_WithServiceProvider_ShouldResolveDiscoveryClient()
    {
        // Arrange
        var config = CreateServiceProviderConfiguration("Eureka");
        var route = CreateDownstreamRoute("test-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(_discoveryClient.Object);

        // Act
        EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        _serviceProvider.Verify(x => x.GetService(typeof(IDiscoveryClient)), Times.Once);
    }

    [Fact]
    public void Get_ShouldUseServiceNameFromRoute()
    {
        // Arrange
        var config = CreateServiceProviderConfiguration("Eureka");
        var route = CreateDownstreamRoute("my-api-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(_discoveryClient.Object);

        // Act
        var result = EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<Eureka>();
    }

    [Theory]
    [InlineData("Eureka")]
    [InlineData("eureka")]
    [InlineData("EUREKA")]
    [InlineData("EuReKa")]
    public void Get_WithVariousEurekaCasings_ShouldReturnEurekaProvider(string type)
    {
        // Arrange
        var config = CreateServiceProviderConfiguration(type);
        var route = CreateDownstreamRoute("test-service");

        _serviceProvider
            .Setup(x => x.GetService(typeof(IDiscoveryClient)))
            .Returns(_discoveryClient.Object);

        // Act
        var result = EurekaProviderFactory.Get(_serviceProvider.Object, config, route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<Eureka>();
    }

    #endregion

    #region Eureka Constant Tests

    [Fact]
    public void Eureka_Constant_ShouldBeCorrectValue()
    {
        // Assert
        EurekaProviderFactory.Eureka.Should().Be("Eureka");
    }

    #endregion

    #region Helper Methods

    private static ServiceProviderConfiguration CreateServiceProviderConfiguration(string type)
    {
        return new ServiceProviderConfiguration(type, "http", "localhost", 8500, string.Empty, string.Empty, 1000);
    }

    private static DownstreamRoute CreateDownstreamRoute(string serviceName)
    {
        return new DownstreamRouteBuilder()
            .WithServiceName(serviceName)
            .Build();
    }

    #endregion
}
