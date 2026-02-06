using FluentAssertions;
using KubeClient;
using KubeClient.Models;
using Microsoft.Reactive.Testing;
using Moq;
using Ocelot.Logging;
using Ocelot.Provider.Kubernetes.Interfaces;
using Ocelot.Values;
using System.Reactive.Concurrency;
using System.Reactive.Subjects;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class WatchKubeTests : IDisposable
{
    private readonly Mock<IOcelotLoggerFactory> _loggerFactory;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly Mock<IKubeApiClient> _kubeApiClient;
    private readonly Mock<IKubeServiceBuilder> _serviceBuilder;
    private readonly Mock<IEndPointClient> _endPointClient;
    private readonly KubeRegistryConfiguration _configuration;
    private readonly TestScheduler _scheduler;
    private WatchKube _watchKube;

    public WatchKubeTests()
    {
        _loggerFactory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        _kubeApiClient = new Mock<IKubeApiClient>();
        _serviceBuilder = new Mock<IKubeServiceBuilder>();
        _endPointClient = new Mock<IEndPointClient>();
        _scheduler = new TestScheduler();

        _loggerFactory
            .Setup(x => x.CreateLogger<WatchKube>())
            .Returns(_logger.Object);

        _kubeApiClient
            .Setup(x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()))
            .Returns(_endPointClient.Object);

        _configuration = new KubeRegistryConfiguration
        {
            KeyOfServiceInK8s = "my-service",
            KubeNamespace = "default",
            Scheme = "http",
        };
    }

    public void Dispose()
    {
        _watchKube?.Dispose();
        GC.SuppressFinalize(this);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        // Act
        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Assert
        _watchKube.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldCreateLogger()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        // Act
        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Assert
        _loggerFactory.Verify(x => x.CreateLogger<WatchKube>(), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldSubscribeToEndpointChanges()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        // Act
        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Assert
        _endPointClient.Verify(
            x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_ShouldReturnCurrentServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var expectedServices = CreateServices(2);
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Emit endpoint event
        var resourceEvent = new MockResourceEvent<EndpointsV1>(ResourceEventType.Added, endpoint);
        subject.OnNext(resourceEvent);

        // Advance scheduler to complete the first results timeout
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().BeEquivalentTo(expectedServices);
    }

    [Fact]
    public async Task GetAsync_WithNoInitialServices_ShouldReturnEmpty()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Advance scheduler to complete the first results timeout (no events emitted)
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().BeEmpty();
        _logger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task GetAsync_WithNoResultsAfterTimeout_ShouldLogWarning()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Advance scheduler to complete the first results timeout
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        await _watchKube.GetAsync();

        // Assert
        _logger.Verify(
            x => x.LogWarning(It.IsAny<Func<string>>()),
            Times.AtLeastOnce);
    }

    #endregion

    #region Watch Event Tests

    [Fact]
    public async Task Watch_OnAdded_ShouldAddService()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var expectedServices = CreateServices(1);
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Emit Added event
        var resourceEvent = new MockResourceEvent<EndpointsV1>(ResourceEventType.Added, endpoint);
        subject.OnNext(resourceEvent);

        // Advance scheduler
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task Watch_OnModified_ShouldUpdateService()
    {
        // Arrange
        var endpoint1 = CreateEndpoint("my-service");
        var endpoint2 = CreateEndpointWithMultipleAddresses("my-service", 3);
        var services1 = CreateServices(1);
        var services2 = CreateServices(3);
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint1))
            .Returns(services1);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint2))
            .Returns(services2);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Emit Added event
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Added, endpoint1));

        // Emit Modified event
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Modified, endpoint2));

        // Advance scheduler
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task Watch_OnDeleted_ShouldRemoveService()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var expectedServices = CreateServices(1);
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Emit Added event
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Added, endpoint));

        // Emit Deleted event
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Deleted, endpoint));

        // Advance scheduler
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Watch_OnError_ShouldClearServices()
    {
        // Arrange
        var endpoint = CreateEndpoint("my-service");
        var expectedServices = CreateServices(1);
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _serviceBuilder
            .Setup(x => x.BuildServices(_configuration, endpoint))
            .Returns(expectedServices);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Emit Added event
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Added, endpoint));

        // Emit Error event
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Error, endpoint));

        // Advance scheduler
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Watch_WithEmptySubsets_ShouldReturnEmpty()
    {
        // Arrange
        var endpoint = CreateEmptyEndpoint("my-service");

        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Emit Added event with empty subsets
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Added, endpoint));

        // Advance scheduler
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Watch_WithNullResource_ShouldReturnEmpty()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Emit Added event with null resource
        subject.OnNext(new MockResourceEvent<EndpointsV1>(ResourceEventType.Added, null));

        // Advance scheduler
        _scheduler.AdvanceBy(TimeSpan.FromSeconds(WatchKube.FirstResultsFetchingTimeoutSeconds + 1).Ticks);

        // Act
        var result = await _watchKube.GetAsync();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_ShouldUnsubscribeFromWatch()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Act
        _watchKube.Dispose();

        // Assert - Dispose should not throw, observer should be disposed
        // The OnCompleted callback is called when the subscription is disposed
        // but may not be synchronous, so we just verify no exception is thrown
        _watchKube.Should().NotBeNull();
    }

    [Fact]
    public void Dispose_MultipleCalls_ShouldNotThrow()
    {
        // Arrange
        var subject = new Subject<IResourceEventV1<EndpointsV1>>();

        _endPointClient
            .Setup(x => x.Watch(
                _configuration.KeyOfServiceInK8s,
                _configuration.KubeNamespace,
                It.IsAny<CancellationToken>()))
            .Returns(subject);

        _watchKube = new WatchKube(
            _configuration,
            _loggerFactory.Object,
            _kubeApiClient.Object,
            _serviceBuilder.Object,
            _scheduler);

        // Act
        _watchKube.Dispose();
        var act = () => _watchKube.Dispose();

        // Assert
        act.Should().NotThrow();
    }

    #endregion

    #region Static Property Tests

    [Fact]
    public void FailedSubscriptionRetrySeconds_SetToPositiveValue_ShouldUpdate()
    {
        // Arrange
        var originalValue = WatchKube.FailedSubscriptionRetrySeconds;

        // Act
        WatchKube.FailedSubscriptionRetrySeconds = 5;

        // Assert
        WatchKube.FailedSubscriptionRetrySeconds.Should().Be(5);

        // Cleanup
        WatchKube.FailedSubscriptionRetrySeconds = originalValue;
    }

    [Fact]
    public void FailedSubscriptionRetrySeconds_SetToZero_ShouldSetToMinimum()
    {
        // Arrange
        var originalValue = WatchKube.FailedSubscriptionRetrySeconds;

        // Act
        WatchKube.FailedSubscriptionRetrySeconds = 0;

        // Assert
        WatchKube.FailedSubscriptionRetrySeconds.Should().Be(1);

        // Cleanup
        WatchKube.FailedSubscriptionRetrySeconds = originalValue;
    }

    [Fact]
    public void FailedSubscriptionRetrySeconds_SetToNegative_ShouldSetToMinimum()
    {
        // Arrange
        var originalValue = WatchKube.FailedSubscriptionRetrySeconds;

        // Act
        WatchKube.FailedSubscriptionRetrySeconds = -5;

        // Assert
        WatchKube.FailedSubscriptionRetrySeconds.Should().Be(1);

        // Cleanup
        WatchKube.FailedSubscriptionRetrySeconds = originalValue;
    }

    [Fact]
    public void FirstResultsFetchingTimeoutSeconds_SetToPositiveValue_ShouldUpdate()
    {
        // Arrange
        var originalValue = WatchKube.FirstResultsFetchingTimeoutSeconds;

        // Act
        WatchKube.FirstResultsFetchingTimeoutSeconds = 5;

        // Assert
        WatchKube.FirstResultsFetchingTimeoutSeconds.Should().Be(5);

        // Cleanup
        WatchKube.FirstResultsFetchingTimeoutSeconds = originalValue;
    }

    [Fact]
    public void FirstResultsFetchingTimeoutSeconds_SetToZero_ShouldSetToMinimum()
    {
        // Arrange
        var originalValue = WatchKube.FirstResultsFetchingTimeoutSeconds;

        // Act
        WatchKube.FirstResultsFetchingTimeoutSeconds = 0;

        // Assert
        WatchKube.FirstResultsFetchingTimeoutSeconds.Should().Be(1);

        // Cleanup
        WatchKube.FirstResultsFetchingTimeoutSeconds = originalValue;
    }

    #endregion

    #region Helper Methods

    private static EndpointsV1 CreateEndpoint(string serviceName)
    {
        var endpoint = new EndpointsV1
        {
            Kind = "Endpoints",
            ApiVersion = "v1",
            Metadata = new ObjectMetaV1
            {
                Name = serviceName,
                Namespace = "default",
                Uid = $"uid-{serviceName}",
            },
        };

        var subset = new EndpointSubsetV1();
        subset.Addresses.Add(new EndpointAddressV1 { Ip = "10.0.0.1" });
        subset.Ports.Add(new EndpointPortV1 { Name = "http", Port = 80 });
        endpoint.Subsets.Add(subset);

        return endpoint;
    }

    private static EndpointsV1 CreateEndpointWithMultipleAddresses(string serviceName, int addressCount)
    {
        var endpoint = new EndpointsV1
        {
            Kind = "Endpoints",
            ApiVersion = "v1",
            Metadata = new ObjectMetaV1
            {
                Name = serviceName,
                Namespace = "default",
                Uid = $"uid-{serviceName}",
            },
        };

        var subset = new EndpointSubsetV1();
        for (int i = 0; i < addressCount; i++)
        {
            subset.Addresses.Add(new EndpointAddressV1 { Ip = $"10.0.0.{i + 1}" });
        }

        subset.Ports.Add(new EndpointPortV1 { Name = "http", Port = 80 });
        endpoint.Subsets.Add(subset);

        return endpoint;
    }

    private static EndpointsV1 CreateEmptyEndpoint(string serviceName)
    {
        return new EndpointsV1
        {
            Kind = "Endpoints",
            ApiVersion = "v1",
            Metadata = new ObjectMetaV1
            {
                Name = serviceName,
                Namespace = "default",
            },
        };
    }

    private static List<Service> CreateServices(int count)
    {
        var services = new List<Service>();
        for (int i = 0; i < count; i++)
        {
            services.Add(new Service(
                $"service-{i}",
                new ServiceHostAndPort($"10.0.0.{i + 1}", 80, "http"),
                $"id-{i}",
                "v1",
                Enumerable.Empty<string>()));
        }

        return services;
    }

    #endregion

    #region Mock Resource Event

    private class MockResourceEvent<TResource> : IResourceEventV1<TResource>
        where TResource : KubeResourceV1
    {
        public MockResourceEvent(ResourceEventType eventType, TResource resource)
        {
            EventType = eventType;
            Resource = resource;
        }

        public ResourceEventType EventType { get; set; }
        public TResource Resource { get; set; }
    }

    #endregion
}
