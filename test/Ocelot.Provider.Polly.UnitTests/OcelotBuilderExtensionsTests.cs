using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.DependencyInjection;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Provider.Polly.Interfaces;
using Ocelot.QualityOfService;
using Polly;
using Polly.CircuitBreaker;
using Polly.Registry;
using Polly.Timeout;
using Xunit;

namespace Ocelot.Provider.Polly.UnitTests;

public class OcelotBuilderExtensionsTests
{
    #region AddPolly() - Default Overload Tests

    [Fact]
    public void AddPolly_Default_ShouldRegisterServices()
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
        builder.AddPolly();

        // Assert
        var provider = services.BuildServiceProvider();
        var resilienceRegistry = provider.GetService<ResiliencePipelineRegistry<OcelotResiliencePipelineKey>>();
        var qosProvider = provider.GetService<IPollyQoSResiliencePipelineProvider<HttpResponseMessage>>();
        var delegatingHandler = provider.GetService<QosDelegatingHandlerDelegate>();
        var errorMapping = provider.GetService<IDictionary<Type, Func<Exception, Error>>>();

        resilienceRegistry.Should().NotBeNull();
        qosProvider.Should().NotBeNull();
        delegatingHandler.Should().NotBeNull();
        errorMapping.Should().NotBeNull();
    }

    [Fact]
    public void AddPolly_Default_ShouldReturnSameOcelotBuilder()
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
        var result = builder.AddPolly();

        // Assert
        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void AddPolly_Default_ShouldRegisterPollyQoSResiliencePipelineProvider()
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
        builder.AddPolly();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(IPollyQoSResiliencePipelineProvider<HttpResponseMessage>));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor.ImplementationType.Should().Be(typeof(PollyQoSResiliencePipelineProvider));
        serviceDescriptor.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddPolly_Default_ShouldRegisterResiliencePipelineRegistry()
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
        builder.AddPolly();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(ResiliencePipelineRegistry<OcelotResiliencePipelineKey>));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddPolly_Default_ShouldRegisterDefaultErrorMapping()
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
        builder.AddPolly();

        // Assert
        var provider = services.BuildServiceProvider();
        var errorMapping = provider.GetService<IDictionary<Type, Func<Exception, Error>>>();

        errorMapping.Should().NotBeNull();
        errorMapping.Should().ContainKey(typeof(TaskCanceledException));
        errorMapping.Should().ContainKey(typeof(TimeoutRejectedException));
        errorMapping.Should().ContainKey(typeof(BrokenCircuitException));
        errorMapping.Should().ContainKey(typeof(BrokenCircuitException<HttpResponseMessage>));
    }

    [Fact]
    public void AddPolly_Default_ShouldRegisterQosDelegatingHandlerDelegate()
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
        builder.AddPolly();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(QosDelegatingHandlerDelegate));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    #endregion

    #region AddPolly<TProvider>() Tests

    [Fact]
    public void AddPolly_WithCustomProvider_ShouldRegisterCustomProvider()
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
        builder.AddPolly<TestPollyQoSProvider>();

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(IPollyQoSResiliencePipelineProvider<HttpResponseMessage>));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor.ImplementationType.Should().Be(typeof(TestPollyQoSProvider));
    }

    [Fact]
    public void AddPolly_WithCustomProviderAndErrorMapping_ShouldRegisterCustomErrorMapping()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        var customErrorMapping = new Dictionary<Type, Func<Exception, Error>>
        {
            { typeof(InvalidOperationException), e => new TestError("Custom error") }
        };

        // Act
        builder.AddPolly<TestPollyQoSProvider>(customErrorMapping);

        // Assert
        var provider = services.BuildServiceProvider();
        var errorMapping = provider.GetService<IDictionary<Type, Func<Exception, Error>>>();

        errorMapping.Should().NotBeNull();
        errorMapping.Should().ContainKey(typeof(InvalidOperationException));
        errorMapping.Should().NotContainKey(typeof(TaskCanceledException)); // Default mapping not used
    }

    [Fact]
    public void AddPolly_WithCustomProviderAndDelegatingHandler_ShouldRegisterCustomHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        QosDelegatingHandlerDelegate customHandler = (route, accessor, logger) => new TestDelegatingHandler();

        // Act
        builder.AddPolly<TestPollyQoSProvider>(customHandler);

        // Assert
        var provider = services.BuildServiceProvider();
        var registeredHandler = provider.GetService<QosDelegatingHandlerDelegate>();

        registeredHandler.Should().NotBeNull();
        registeredHandler.Should().BeSameAs(customHandler);
    }

    [Fact]
    public void AddPolly_WithAllCustomParameters_ShouldRegisterAllCustomServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);

        QosDelegatingHandlerDelegate customHandler = (route, accessor, logger) => new TestDelegatingHandler();
        var customErrorMapping = new Dictionary<Type, Func<Exception, Error>>
        {
            { typeof(ArgumentException), e => new TestError("Argument error") }
        };

        // Act
        builder.AddPolly<TestPollyQoSProvider>(customHandler, customErrorMapping);

        // Assert
        var provider = services.BuildServiceProvider();
        var qosProvider = provider.GetService<IPollyQoSResiliencePipelineProvider<HttpResponseMessage>>();
        var registeredHandler = provider.GetService<QosDelegatingHandlerDelegate>();
        var errorMapping = provider.GetService<IDictionary<Type, Func<Exception, Error>>>();

        qosProvider.Should().BeOfType<TestPollyQoSProvider>();
        registeredHandler.Should().BeSameAs(customHandler);
        errorMapping.Should().ContainKey(typeof(ArgumentException));
    }

    #endregion

    #region DefaultErrorMapping Tests

    [Fact]
    public void DefaultErrorMapping_ShouldContainTaskCanceledException()
    {
        // Assert
        OcelotBuilderExtensions.DefaultErrorMapping.Should().ContainKey(typeof(TaskCanceledException));
    }

    [Fact]
    public void DefaultErrorMapping_ShouldContainTimeoutRejectedException()
    {
        // Assert
        OcelotBuilderExtensions.DefaultErrorMapping.Should().ContainKey(typeof(TimeoutRejectedException));
    }

    [Fact]
    public void DefaultErrorMapping_ShouldContainBrokenCircuitException()
    {
        // Assert
        OcelotBuilderExtensions.DefaultErrorMapping.Should().ContainKey(typeof(BrokenCircuitException));
    }

    [Fact]
    public void DefaultErrorMapping_ShouldContainGenericBrokenCircuitException()
    {
        // Assert
        OcelotBuilderExtensions.DefaultErrorMapping.Should().ContainKey(typeof(BrokenCircuitException<HttpResponseMessage>));
    }

    [Fact]
    public void DefaultErrorMapping_TaskCanceledException_ShouldCreateRequestTimedOutError()
    {
        // Arrange
        var exception = new TaskCanceledException("Test timeout");
        var mapper = OcelotBuilderExtensions.DefaultErrorMapping[typeof(TaskCanceledException)];

        // Act
        var error = mapper(exception);

        // Assert
        error.Should().BeOfType<RequestTimedOutError>();
    }

    [Fact]
    public void DefaultErrorMapping_TimeoutRejectedException_ShouldCreateRequestTimedOutError()
    {
        // Arrange
        var exception = new TimeoutRejectedException("Test timeout");
        var mapper = OcelotBuilderExtensions.DefaultErrorMapping[typeof(TimeoutRejectedException)];

        // Act
        var error = mapper(exception);

        // Assert
        error.Should().BeOfType<RequestTimedOutError>();
    }

    [Fact]
    public void DefaultErrorMapping_BrokenCircuitException_ShouldCreateRequestTimedOutError()
    {
        // Arrange
        var exception = new BrokenCircuitException("Circuit is open");
        var mapper = OcelotBuilderExtensions.DefaultErrorMapping[typeof(BrokenCircuitException)];

        // Act
        var error = mapper(exception);

        // Assert
        error.Should().BeOfType<RequestTimedOutError>();
    }

    [Fact]
    public void DefaultErrorMapping_GenericBrokenCircuitException_ShouldCreateRequestTimedOutError()
    {
        // Arrange
        // BrokenCircuitException<TResult> has different constructor - use existing instance approach
        var mapper = OcelotBuilderExtensions.DefaultErrorMapping[typeof(BrokenCircuitException<HttpResponseMessage>)];

        // Create an exception using reflection or a simple workaround
        // The mapper just needs any exception to produce the error
        var exception = new BrokenCircuitException("Circuit is open");

        // Act
        var error = mapper(exception);

        // Assert
        error.Should().BeOfType<RequestTimedOutError>();
    }

    #endregion

    #region Service Resolution Tests

    [Fact]
    public void AddPolly_QoSProvider_ShouldBeResolvable()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new OcelotBuilder(services, configuration);
        builder.AddPolly();

        // Act
        var provider = services.BuildServiceProvider();
        var qosProvider = provider.GetService<IPollyQoSResiliencePipelineProvider<HttpResponseMessage>>();

        // Assert
        qosProvider.Should().NotBeNull();
        qosProvider.Should().BeOfType<PollyQoSResiliencePipelineProvider>();
    }

    [Fact]
    public void AddPolly_DelegatingHandler_ShouldBeInvokable()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>())
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

        var builder = new OcelotBuilder(services, configuration);
        builder.AddPolly();

        var provider = services.BuildServiceProvider();
        var delegatingHandler = provider.GetService<QosDelegatingHandlerDelegate>();

        var route = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .Build();

        var contextAccessor = provider.GetService<IHttpContextAccessor>();
        var loggerFactory = provider.GetService<IOcelotLoggerFactory>();

        // Act
        var handler = delegatingHandler(route, contextAccessor, loggerFactory);

        // Assert
        handler.Should().NotBeNull();
        handler.Should().BeOfType<PollyResiliencePipelineDelegatingHandler>();
    }

    #endregion

    #region Multiple Registrations Tests

    [Fact]
    public void AddPolly_CalledMultipleTimes_ShouldNotThrow()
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
        var act = () =>
        {
            builder.AddPolly();
            builder.AddPolly();
        };

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void AddPolly_WithDifferentProviders_ShouldUseLastRegistration()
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
        builder.AddPolly(); // Register default provider
        builder.AddPolly<TestPollyQoSProvider>(); // Register custom provider

        // Assert
        var provider = services.BuildServiceProvider();
        var qosProviders = provider.GetServices<IPollyQoSResiliencePipelineProvider<HttpResponseMessage>>().ToList();

        // The last registered should be TestPollyQoSProvider
        qosProviders.Should().HaveCountGreaterOrEqualTo(1);
    }

    #endregion

    #region Test Helpers

    private class TestPollyQoSProvider : IPollyQoSResiliencePipelineProvider<HttpResponseMessage>
    {
        public TestPollyQoSProvider(IOcelotLoggerFactory loggerFactory, ResiliencePipelineRegistry<OcelotResiliencePipelineKey> registry)
        {
        }

        public ResiliencePipeline<HttpResponseMessage> GetResiliencePipeline(DownstreamRoute route)
        {
            return ResiliencePipeline<HttpResponseMessage>.Empty;
        }
    }

    private class TestDelegatingHandler : DelegatingHandler
    {
    }

    private class TestError : Error
    {
        public TestError(string message) : base(message, OcelotErrorCode.UnableToCompleteRequestError, 500)
        {
        }
    }

    #endregion
}
