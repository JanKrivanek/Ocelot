using FluentAssertions;
using KubeClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.DependencyInjection;
using Ocelot.Provider.Kubernetes.Interfaces;
using Ocelot.ServiceDiscovery;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class OcelotBuilderExtensionsTests
{
    #region AddKubernetes with bool Tests

    [Fact]
    public void AddKubernetes_WithUsePodServiceAccountTrue_ShouldRegisterServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes(true);

        // Assert
        var provider = services.BuildServiceProvider();
        var serviceBuilder = provider.GetService<IKubeServiceBuilder>();
        var serviceCreator = provider.GetService<IKubeServiceCreator>();
        var clientFactory = provider.GetService<IKubeApiClientFactory>();
        var finderDelegate = provider.GetService<ServiceDiscoveryFinderDelegate>();

        serviceBuilder.Should().NotBeNull();
        serviceCreator.Should().NotBeNull();
        clientFactory.Should().NotBeNull();
        finderDelegate.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_WithUsePodServiceAccountFalse_ShouldRegisterServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes(false);

        // Assert
        var provider = services.BuildServiceProvider();
        var serviceBuilder = provider.GetService<IKubeServiceBuilder>();
        var serviceCreator = provider.GetService<IKubeServiceCreator>();

        serviceBuilder.Should().NotBeNull();
        serviceCreator.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_Default_ShouldUsePodServiceAccount()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes(); // Default: usePodServiceAccount = true

        // Assert
        var provider = services.BuildServiceProvider();
        var serviceBuilder = provider.GetService<IKubeServiceBuilder>();

        serviceBuilder.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_ShouldRegisterKubeServiceBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s => s.ServiceType == typeof(IKubeServiceBuilder));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor.ImplementationType.Should().Be(typeof(KubeServiceBuilder));
        serviceDescriptor.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddKubernetes_ShouldRegisterKubeServiceCreator()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s => s.ServiceType == typeof(IKubeServiceCreator));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor.ImplementationType.Should().Be(typeof(KubeServiceCreator));
        serviceDescriptor.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddKubernetes_ShouldRegisterKubeApiClientFactory()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s => s.ServiceType == typeof(IKubeApiClientFactory));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor.ImplementationType.Should().Be(typeof(KubeApiClientFactory));
        serviceDescriptor.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddKubernetes_ShouldRegisterServiceDiscoveryFinderDelegate()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s => s.ServiceType == typeof(ServiceDiscoveryFinderDelegate));
        serviceDescriptor.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_ShouldReturnSameOcelotBuilder()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        var result = builder.AddKubernetes();

        // Assert
        result.Should().BeSameAs(builder);
    }

    #endregion

    #region AddKubernetes with Action<KubeClientOptions> Tests

    [Fact]
    public void AddKubernetes_WithConfigureOptions_ShouldRegisterServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes(options =>
        {
            options.ApiEndPoint = new Uri("https://kubernetes.default.svc");
            options.AccessToken = "test-token";
        });

        // Assert
        var provider = services.BuildServiceProvider();
        var serviceBuilder = provider.GetService<IKubeServiceBuilder>();

        serviceBuilder.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_WithNullConfigureOptions_ShouldUseDefaultConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        var configValues = new Dictionary<string, string>
        {
            { "GlobalConfiguration:ServiceDiscoveryProvider:Scheme", "https" },
            { "GlobalConfiguration:ServiceDiscoveryProvider:Host", "kubernetes.default.svc" },
            { "GlobalConfiguration:ServiceDiscoveryProvider:Port", "443" },
            { "GlobalConfiguration:ServiceDiscoveryProvider:Namespace", "default" },
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes(null);

        // Assert
        var provider = services.BuildServiceProvider();
        var serviceBuilder = provider.GetService<IKubeServiceBuilder>();

        serviceBuilder.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_WithConfigureOptions_ShouldConfigureKubeClientOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        var expectedEndpoint = new Uri("https://custom.kubernetes.svc:6443");

        // Act
        builder.AddKubernetes(options =>
        {
            options.ApiEndPoint = expectedEndpoint;
            options.AccessToken = "custom-token";
        });

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(Microsoft.Extensions.Options.IConfigureOptions<KubeClientOptions>));
        serviceDescriptor.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_WithDefaultParameters_ShouldUseDefaults()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act - Using null configure options should use defaults
        builder.AddKubernetes(null, defaultScheme: "https", defaultHost: "localhost", defaultPort: 6443);

        // Assert
        var provider = services.BuildServiceProvider();
        var serviceBuilder = provider.GetService<IKubeServiceBuilder>();

        serviceBuilder.Should().NotBeNull();
    }

    [Fact]
    public void AddKubernetes_WithOptionalParameters_ShouldRegisterServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        // Act
        builder.AddKubernetes(
            null,
            defaultScheme: "https",
            defaultHost: "k8s.local",
            defaultPort: 6443,
            defaultNamespace: "production",
            username: "admin",
            password: "password123",
            allowInsecure: true,
            authStrategy: KubeAuthStrategy.BearerToken);

        // Assert
        var provider = services.BuildServiceProvider();
        var serviceBuilder = provider.GetService<IKubeServiceBuilder>();

        serviceBuilder.Should().NotBeNull();
    }

    #endregion
}
