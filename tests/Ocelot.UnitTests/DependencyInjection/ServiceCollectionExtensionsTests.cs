using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.DependencyInjection;
using System.Reflection;
using Xunit;

namespace Ocelot.UnitTests.DependencyInjection;

/// <summary>
/// Tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddOcelot_WithoutConfiguration_ReturnsOcelotBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        // Add a configuration to the services collection
        var configuration = CreateConfiguration();
        services.AddSingleton<IConfiguration>(configuration);

        // Act
        var result = services.AddOcelot();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OcelotBuilder>();
    }

    [Fact]
    public void AddOcelot_WithConfiguration_ReturnsOcelotBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var result = services.AddOcelot(configuration);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OcelotBuilder>();
    }

    [Fact]
    public void AddOcelot_WithConfiguration_SetsConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var result = services.AddOcelot(configuration);

        // Assert
        result.Configuration.Should().BeSameAs(configuration);
    }

    [Fact]
    public void AddOcelot_SetsServicesReference()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var result = services.AddOcelot(configuration);

        // Assert
        result.Services.Should().BeSameAs(services);
    }

    [Fact]
    public void AddOcelotUsingBuilder_WithConfiguration_ReturnsOcelotBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        Func<IMvcCoreBuilder, Assembly, IMvcCoreBuilder> customBuilder = (mvcBuilder, assembly) => mvcBuilder;

        // Act
        var result = services.AddOcelotUsingBuilder(configuration, customBuilder);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OcelotBuilder>();
    }

    [Fact]
    public void AddOcelotUsingBuilder_UsesCustomBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var customBuilderCalled = false;
        Func<IMvcCoreBuilder, Assembly, IMvcCoreBuilder> customBuilder = (mvcBuilder, assembly) =>
        {
            customBuilderCalled = true;
            return mvcBuilder;
        };

        // Act
        services.AddOcelotUsingBuilder(configuration, customBuilder);

        // Assert
        customBuilderCalled.Should().BeTrue();
    }

    [Fact]
    public void AddOcelotUsingBuilder_WithNullConfiguration_FindsConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        services.AddSingleton<IConfiguration>(configuration);
        Func<IMvcCoreBuilder, Assembly, IMvcCoreBuilder> customBuilder = (mvcBuilder, assembly) => mvcBuilder;

        // Act
        var result = services.AddOcelotUsingBuilder(null, customBuilder);

        // Assert
        result.Should().NotBeNull();
        result.Configuration.Should().NotBeNull();
    }

    [Fact]
    public void AddOcelot_RegistersOcelotServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        services.AddOcelot(configuration);

        // Assert
        // Check that some key Ocelot services are registered
        services.Should().Contain(s => s.ServiceType.FullName.Contains("Ocelot"));
    }

    [Fact]
    public void AddOcelot_CanBuildServiceProvider()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        services.AddOcelot(configuration);
        var action = () => services.BuildServiceProvider();

        // Assert
        action.Should().NotThrow();
    }

    [Fact]
    public void AddOcelot_MultipleCalls_DoesNotThrow()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var action = () =>
        {
            services.AddOcelot(configuration);
            services.AddOcelot(configuration);
        };

        // Assert
        action.Should().NotThrow();
    }

    [Fact]
    public void AddOcelot_WithEmptyConfiguration_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        // Act
        var result = services.AddOcelot(configuration);

        // Assert
        result.Should().NotBeNull();
    }

    private static IConfiguration CreateConfiguration()
    {
        var configBuilder = new ConfigurationBuilder();
        configBuilder.AddInMemoryCollection(new Dictionary<string, string>
        {
            { "Routes", "[]" },
            { "GlobalConfiguration:BaseUrl", "http://localhost:5000" }
        });
        return configBuilder.Build();
    }
}
