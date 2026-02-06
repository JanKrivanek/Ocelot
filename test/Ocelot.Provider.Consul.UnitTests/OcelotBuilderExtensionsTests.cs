using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration.Repository;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Provider.Consul.Interfaces;
using Ocelot.ServiceDiscovery;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class OcelotBuilderExtensionsTests
{
    private readonly Mock<IOcelotBuilder> _ocelotBuilder;
    private readonly IServiceCollection _services;

    public OcelotBuilderExtensionsTests()
    {
        _ocelotBuilder = new Mock<IOcelotBuilder>();
        _services = new ServiceCollection();
        _ocelotBuilder.Setup(x => x.Services).Returns(_services);
    }

    #region AddConsul Tests

    [Fact]
    public void AddConsul_ShouldRegisterServiceDiscoveryFinderDelegate()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConsul();

        // Assert
        _services.Should().Contain(x => 
            x.ServiceType == typeof(ServiceDiscoveryFinderDelegate) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddConsul_ShouldRegisterConsulClientFactory()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConsul();

        // Assert
        _services.Should().Contain(x => 
            x.ServiceType == typeof(IConsulClientFactory) &&
            x.ImplementationType == typeof(ConsulClientFactory) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddConsul_ShouldRegisterDefaultConsulServiceBuilder()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConsul();

        // Assert
        _services.Should().Contain(x => 
            x.ServiceType == typeof(IConsulServiceBuilder) &&
            x.ImplementationType == typeof(DefaultConsulServiceBuilder) &&
            x.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddConsul_ShouldRegisterFileConfigurationPollerOptions()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConsul();

        // Assert
        _services.Should().Contain(x => 
            x.ServiceType == typeof(IFileConfigurationPollerOptions) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddConsul_ShouldReturnSameOcelotBuilder()
    {
        // Arrange & Act
        var result = _ocelotBuilder.Object.AddConsul();

        // Assert
        result.Should().BeSameAs(_ocelotBuilder.Object);
    }

    #endregion

    #region AddConsul<TServiceBuilder> Tests

    [Fact]
    public void AddConsul_WithCustomServiceBuilder_ShouldRegisterCustomBuilder()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConsul<TestConsulServiceBuilder>();

        // Assert
        _services.Should().Contain(x => 
            x.ServiceType == typeof(IConsulServiceBuilder) &&
            x.ImplementationType == typeof(TestConsulServiceBuilder) &&
            x.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddConsul_WithCustomServiceBuilder_ShouldRemoveDefaultBuilder()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConsul<TestConsulServiceBuilder>();

        // Assert
        var serviceBuilders = _services.Where(x => x.ServiceType == typeof(IConsulServiceBuilder)).ToList();
        serviceBuilders.Should().HaveCount(1);
        serviceBuilders[0].ImplementationType.Should().Be(typeof(TestConsulServiceBuilder));
    }

    [Fact]
    public void AddConsul_WithCustomServiceBuilder_ShouldReturnSameOcelotBuilder()
    {
        // Arrange & Act
        var result = _ocelotBuilder.Object.AddConsul<TestConsulServiceBuilder>();

        // Assert
        result.Should().BeSameAs(_ocelotBuilder.Object);
    }

    [Fact]
    public void AddConsul_WithCustomServiceBuilder_ShouldStillRegisterOtherServices()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConsul<TestConsulServiceBuilder>();

        // Assert
        _services.Should().Contain(x => x.ServiceType == typeof(IConsulClientFactory));
        _services.Should().Contain(x => x.ServiceType == typeof(ServiceDiscoveryFinderDelegate));
    }

    #endregion

    #region AddConfigStoredInConsul Tests

    [Fact]
    public void AddConfigStoredInConsul_ShouldRegisterMiddlewareConfigurationDelegate()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConfigStoredInConsul();

        // Assert
        _services.Should().Contain(x => 
            x.ServiceType == typeof(OcelotMiddlewareConfigurationDelegate) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddConfigStoredInConsul_ShouldRegisterFileConfigurationPoller()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConfigStoredInConsul();

        // Assert
        _services.Should().Contain(x => 
            x.ImplementationType == typeof(FileConfigurationPoller));
    }

    [Fact]
    public void AddConfigStoredInConsul_ShouldRegisterConsulFileConfigurationRepository()
    {
        // Arrange & Act
        _ocelotBuilder.Object.AddConfigStoredInConsul();

        // Assert
        _services.Should().Contain(x => 
            x.ServiceType == typeof(IFileConfigurationRepository) &&
            x.ImplementationType == typeof(ConsulFileConfigurationRepository) &&
            x.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddConfigStoredInConsul_ShouldReturnSameOcelotBuilder()
    {
        // Arrange & Act
        var result = _ocelotBuilder.Object.AddConfigStoredInConsul();

        // Assert
        result.Should().BeSameAs(_ocelotBuilder.Object);
    }

    #endregion

    #region Combined Tests

    [Fact]
    public void AddConsul_AndAddConfigStoredInConsul_ShouldRegisterAllServices()
    {
        // Arrange & Act
        _ocelotBuilder.Object
            .AddConsul()
            .AddConfigStoredInConsul();

        // Assert
        _services.Should().Contain(x => x.ServiceType == typeof(IConsulClientFactory));
        _services.Should().Contain(x => x.ServiceType == typeof(IConsulServiceBuilder));
        _services.Should().Contain(x => x.ServiceType == typeof(IFileConfigurationRepository));
        _services.Should().Contain(x => x.ServiceType == typeof(OcelotMiddlewareConfigurationDelegate));
    }

    #endregion

    #region Test Helper Classes

    private class TestConsulServiceBuilder : IConsulServiceBuilder
    {
        public bool IsValid(global::Consul.ServiceEntry entry) => true;

        public IEnumerable<Ocelot.Values.Service> BuildServices(global::Consul.ServiceEntry[] entries, global::Consul.Node[] nodes)
            => Enumerable.Empty<Ocelot.Values.Service>();

        public Ocelot.Values.Service CreateService(global::Consul.ServiceEntry serviceEntry, global::Consul.Node serviceNode)
            => null;
    }

    #endregion
}
