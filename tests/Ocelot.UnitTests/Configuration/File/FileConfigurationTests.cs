using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileConfigurationTests
{
    [Fact]
    public void Constructor_ShouldInitializeRoutesCollection()
    {
        // Act
        var sut = new FileConfiguration();

        // Assert
        sut.Routes.Should().NotBeNull();
        sut.Routes.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeDynamicRoutesCollection()
    {
        // Act
        var sut = new FileConfiguration();

        // Assert
        sut.DynamicRoutes.Should().NotBeNull();
        sut.DynamicRoutes.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeAggregatesCollection()
    {
        // Act
        var sut = new FileConfiguration();

        // Assert
        sut.Aggregates.Should().NotBeNull();
        sut.Aggregates.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeGlobalConfiguration()
    {
        // Act
        var sut = new FileConfiguration();

        // Assert
        sut.GlobalConfiguration.Should().NotBeNull();
    }

    [Fact]
    public void Routes_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileConfiguration();
        var route = new FileRoute { UpstreamPathTemplate = "/api/test" };

        // Act
        sut.Routes.Add(route);

        // Assert
        sut.Routes.Should().HaveCount(1);
        sut.Routes[0].UpstreamPathTemplate.Should().Be("/api/test");
    }

    [Fact]
    public void DynamicRoutes_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileConfiguration();
        var dynamicRoute = new FileDynamicRoute { ServiceName = "TestService" };

        // Act
        sut.DynamicRoutes.Add(dynamicRoute);

        // Assert
        sut.DynamicRoutes.Should().HaveCount(1);
        sut.DynamicRoutes[0].ServiceName.Should().Be("TestService");
    }

    [Fact]
    public void Aggregates_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileConfiguration();
        var aggregate = new FileAggregateRoute { UpstreamPathTemplate = "/api/aggregate" };

        // Act
        sut.Aggregates.Add(aggregate);

        // Assert
        sut.Aggregates.Should().HaveCount(1);
        sut.Aggregates[0].UpstreamPathTemplate.Should().Be("/api/aggregate");
    }

    [Fact]
    public void GlobalConfiguration_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileConfiguration();
        var globalConfig = new FileGlobalConfiguration { BaseUrl = "http://localhost:5000" };

        // Act
        sut.GlobalConfiguration = globalConfig;

        // Assert
        sut.GlobalConfiguration.BaseUrl.Should().Be("http://localhost:5000");
    }

    [Fact]
    public void Routes_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileConfiguration();
        var routes = new List<FileRoute>
        {
            new FileRoute { UpstreamPathTemplate = "/route1" },
            new FileRoute { UpstreamPathTemplate = "/route2" }
        };

        // Act
        sut.Routes = routes;

        // Assert
        sut.Routes.Should().HaveCount(2);
    }

    [Fact]
    public void DynamicRoutes_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileConfiguration();
        var dynamicRoutes = new List<FileDynamicRoute>
        {
            new FileDynamicRoute { ServiceName = "Service1" },
            new FileDynamicRoute { ServiceName = "Service2" }
        };

        // Act
        sut.DynamicRoutes = dynamicRoutes;

        // Assert
        sut.DynamicRoutes.Should().HaveCount(2);
    }

    [Fact]
    public void Aggregates_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileConfiguration();
        var aggregates = new List<FileAggregateRoute>
        {
            new FileAggregateRoute { UpstreamPathTemplate = "/agg1" },
            new FileAggregateRoute { UpstreamPathTemplate = "/agg2" }
        };

        // Act
        sut.Aggregates = aggregates;

        // Assert
        sut.Aggregates.Should().HaveCount(2);
    }
}
