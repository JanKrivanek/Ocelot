using FluentAssertions;
using KubeClient;
using KubeClient.Models;
using Moq;
using Ocelot.Provider.Kubernetes.Interfaces;
using Xunit;

namespace Ocelot.Provider.Kubernetes.UnitTests;

public class EndPointClientV1Tests
{
    private readonly Mock<IKubeApiClient> _kubeApiClient;

    public EndPointClientV1Tests()
    {
        _kubeApiClient = new Mock<IKubeApiClient>();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidClient_ShouldInitialize()
    {
        // Arrange & Act
        var client = new EndPointClientV1(_kubeApiClient.Object);

        // Assert
        client.Should().NotBeNull();
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_WithNullServiceName_ShouldThrowArgumentException()
    {
        // Arrange
        var client = new EndPointClientV1(_kubeApiClient.Object);

        // Act
        var act = async () => await client.GetAsync(null);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetAsync_WithEmptyServiceName_ShouldThrowArgumentException()
    {
        // Arrange
        var client = new EndPointClientV1(_kubeApiClient.Object);

        // Act
        var act = async () => await client.GetAsync(string.Empty);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    #endregion

    #region Watch Tests

    [Fact]
    public void Watch_WithNullServiceName_ShouldThrowArgumentException()
    {
        // Arrange
        var client = new EndPointClientV1(_kubeApiClient.Object);

        // Act
        var act = () => client.Watch(null, "default");

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Watch_WithEmptyServiceName_ShouldThrowArgumentException()
    {
        // Arrange
        var client = new EndPointClientV1(_kubeApiClient.Object);

        // Act
        var act = () => client.Watch(string.Empty, "default");

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    #endregion
}
