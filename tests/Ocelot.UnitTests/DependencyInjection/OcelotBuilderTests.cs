using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Configuration;
using Ocelot.DependencyInjection;
using Ocelot.Infrastructure;
using Ocelot.LoadBalancer.Interfaces;
using Ocelot.Multiplexer;
using Ocelot.Requester;
using Ocelot.ServiceDiscovery.Providers;
using Xunit;

namespace Ocelot.UnitTests.DependencyInjection;

/// <summary>
/// Tests for <see cref="OcelotBuilder"/>.
/// </summary>
public class OcelotBuilderTests
{
    [Fact]
    public void Constructor_SetsServicesProperty()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var builder = new OcelotBuilder(services, configuration);

        // Assert
        builder.Services.Should().BeSameAs(services);
    }

    [Fact]
    public void Constructor_SetsConfigurationProperty()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var builder = new OcelotBuilder(services, configuration);

        // Assert
        builder.Configuration.Should().BeSameAs(configuration);
    }

    [Fact]
    public void Constructor_RegistersDefaultServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var builder = new OcelotBuilder(services, configuration);

        // Assert
        services.Should().Contain(s => s.ServiceType == typeof(IPlaceholders));
    }

    [Fact]
    public void AddDelegatingHandler_WithNonDelegatingHandlerType_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act & Assert
        var action = () => builder.AddDelegatingHandler(typeof(string));
        action.Should().Throw<ArgumentOutOfRangeException>()
            .WithParameterName("delegateType");
    }

    [Fact]
    public void AddDelegatingHandler_WithValidType_NotGlobal_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddDelegatingHandler(typeof(TestDelegatingHandler), global: false);

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddDelegatingHandler_WithValidType_NotGlobal_RegistersAsDelegatingHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddDelegatingHandler(typeof(TestDelegatingHandler), global: false);

        // Assert
        services.Should().Contain(s =>
            s.ServiceType == typeof(DelegatingHandler) &&
            s.ImplementationType == typeof(TestDelegatingHandler));
    }

    [Fact]
    public void AddDelegatingHandler_WithValidType_Global_RegistersGlobalDelegatingHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddDelegatingHandler(typeof(TestDelegatingHandler), global: true);

        // Assert
        services.Should().Contain(s => s.ServiceType == typeof(TestDelegatingHandler));
        services.Should().Contain(s => s.ServiceType == typeof(GlobalDelegatingHandler));
    }

    [Fact]
    public void AddDelegatingHandler_Generic_NotGlobal_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddDelegatingHandler<TestDelegatingHandler>(global: false);

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddDelegatingHandler_Generic_NotGlobal_RegistersAsDelegatingHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddDelegatingHandler<TestDelegatingHandler>(global: false);

        // Assert
        services.Should().Contain(s =>
            s.ServiceType == typeof(DelegatingHandler) &&
            s.ImplementationType == typeof(TestDelegatingHandler));
    }

    [Fact]
    public void AddDelegatingHandler_Generic_Global_RegistersGlobalDelegatingHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddDelegatingHandler<TestDelegatingHandler>(global: true);

        // Assert
        services.Should().Contain(s => s.ServiceType == typeof(TestDelegatingHandler));
        services.Should().Contain(s => s.ServiceType == typeof(GlobalDelegatingHandler));
    }

    [Fact]
    public void AddSingletonDefinedAggregator_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddSingletonDefinedAggregator<TestDefinedAggregator>();

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddSingletonDefinedAggregator_RegistersAsSingleton()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddSingletonDefinedAggregator<TestDefinedAggregator>();

        // Assert
        services.Should().Contain(s =>
            s.ServiceType == typeof(IDefinedAggregator) &&
            s.ImplementationType == typeof(TestDefinedAggregator) &&
            s.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddTransientDefinedAggregator_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddTransientDefinedAggregator<TestDefinedAggregator>();

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddTransientDefinedAggregator_RegistersAsTransient()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddTransientDefinedAggregator<TestDefinedAggregator>();

        // Assert
        services.Should().Contain(s =>
            s.ServiceType == typeof(IDefinedAggregator) &&
            s.ImplementationType == typeof(TestDefinedAggregator) &&
            s.Lifetime == ServiceLifetime.Transient);
    }

    [Fact]
    public void AddCustomLoadBalancer_WithDefaultConstructor_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddCustomLoadBalancer<TestLoadBalancer>();

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddCustomLoadBalancer_WithFactory_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddCustomLoadBalancer(() => new TestLoadBalancer());

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddCustomLoadBalancer_WithServiceProviderFactory_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddCustomLoadBalancer<TestLoadBalancer>(sp => new TestLoadBalancer());

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddCustomLoadBalancer_WithRouteAndProviderFactory_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddCustomLoadBalancer<TestLoadBalancer>((route, provider) => new TestLoadBalancer());

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddCustomLoadBalancer_WithFullFactory_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddCustomLoadBalancer<TestLoadBalancer>((sp, route, provider) => new TestLoadBalancer());

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddConfigPlaceholders_ReturnsBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddConfigPlaceholders();

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void MvcCoreBuilder_IsNotNull()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();

        // Act
        var builder = new OcelotBuilder(services, configuration);

        // Assert
        builder.MvcCoreBuilder.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithCustomBuilder_UsesCustomBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = CreateConfiguration();
        var customBuilderCalled = false;
        Func<IMvcCoreBuilder, System.Reflection.Assembly, IMvcCoreBuilder> customBuilder = (mvcBuilder, assembly) =>
        {
            customBuilderCalled = true;
            return mvcBuilder;
        };

        // Act
        var builder = new OcelotBuilder(services, configuration, customBuilder);

        // Assert
        customBuilderCalled.Should().BeTrue();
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

    // Test classes for dependency injection
    private class TestDelegatingHandler : DelegatingHandler
    {
    }

    private class TestDefinedAggregator : IDefinedAggregator
    {
        public Task<Ocelot.Middleware.DownstreamResponse> Aggregate(List<Microsoft.AspNetCore.Http.HttpContext> responses)
        {
            throw new NotImplementedException();
        }
    }

    private class TestLoadBalancer : ILoadBalancer
    {
        public string Type => nameof(TestLoadBalancer);

        public Task<Ocelot.Responses.Response<Ocelot.Values.ServiceHostAndPort>> LeaseAsync(Microsoft.AspNetCore.Http.HttpContext httpContext)
        {
            throw new NotImplementedException();
        }

        public void Release(Ocelot.Values.ServiceHostAndPort hostAndPort)
        {
        }
    }
}
