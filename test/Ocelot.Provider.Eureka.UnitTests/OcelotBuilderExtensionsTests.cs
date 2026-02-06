using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.ServiceDiscovery;
using Xunit;

namespace Ocelot.Provider.Eureka.UnitTests;

public class OcelotBuilderExtensionsTests
{
    #region EurekaProviderFactory.Get Tests

    [Fact]
    public void EurekaProviderFactory_Get_ShouldReturnDelegate()
    {
        // Act
        var result = EurekaProviderFactory.Get;

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<ServiceDiscoveryFinderDelegate>();
    }

    #endregion

    #region EurekaMiddlewareConfigurationProvider.Get Tests

    [Fact]
    public void EurekaMiddlewareConfigurationProvider_Get_ShouldReturnDelegate()
    {
        // Act
        var result = EurekaMiddlewareConfigurationProvider.Get;

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OcelotMiddlewareConfigurationDelegate>();
    }

    #endregion

    #region AddEureka Extension Pattern Tests

    [Fact]
    public void AddEureka_ExtensionMethod_ShouldExist()
    {
        // Arrange
        var mockBuilder = new Mock<IOcelotBuilder>();
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        mockBuilder.Setup(x => x.Services).Returns(services);
        mockBuilder.Setup(x => x.Configuration).Returns(configuration);

        // Act - Try to access the extension method (if it doesn't exist, this would fail to compile)
        // Note: We can't actually call it since Steeltoe requires complex setup
        // But we can verify the method signature exists by reflection
        var method = typeof(OcelotBuilderExtensions).GetMethod("AddEureka", new[] { typeof(IOcelotBuilder) });

        // Assert
        method.Should().NotBeNull();
        method.ReturnType.Should().Be(typeof(IOcelotBuilder));
    }

    #endregion
}
