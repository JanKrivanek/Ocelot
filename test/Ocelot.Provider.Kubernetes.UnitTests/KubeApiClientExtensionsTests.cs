using FluentAssertions;
using KubeClient;
using KubeClient.Models;
using Moq;
using Ocelot.Provider.Kubernetes.Interfaces;
using System.Reactive.Subjects;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class KubeApiClientExtensionsTests
{
    private readonly Mock<IKubeApiClient> _kubeApiClient;

    public KubeApiClientExtensionsTests()
    {
        _kubeApiClient = new Mock<IKubeApiClient>();
    }

    #region EndpointsV1 Tests

    [Fact]
    public void EndpointsV1_ShouldReturnEndPointClient()
    {
        // Arrange
        var endPointClient = new Mock<IEndPointClient>();

        _kubeApiClient
            .Setup(x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()))
            .Returns(endPointClient.Object);

        // Act
        var result = _kubeApiClient.Object.EndpointsV1();

        // Assert
        result.Should().NotBeNull();
        result.Should().Be(endPointClient.Object);
    }

    [Fact]
    public void EndpointsV1_ShouldCallResourceClientWithFactory()
    {
        // Arrange
        var endPointClient = new Mock<IEndPointClient>();

        _kubeApiClient
            .Setup(x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()))
            .Returns(endPointClient.Object);

        // Act
        _kubeApiClient.Object.EndpointsV1();

        // Assert
        _kubeApiClient.Verify(
            x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()),
            Times.Once);
    }

    [Fact]
    public void EndpointsV1_MultipleCalls_ShouldCallResourceClientEachTime()
    {
        // Arrange
        var endPointClient = new Mock<IEndPointClient>();

        _kubeApiClient
            .Setup(x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()))
            .Returns(endPointClient.Object);

        // Act
        _kubeApiClient.Object.EndpointsV1();
        _kubeApiClient.Object.EndpointsV1();
        _kubeApiClient.Object.EndpointsV1();

        // Assert
        _kubeApiClient.Verify(
            x => x.ResourceClient<IEndPointClient>(It.IsAny<Func<IKubeApiClient, IEndPointClient>>()),
            Times.Exactly(3));
    }

    #endregion
}
