using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileAggregateRouteTests
{
    [Fact]
    public void Constructor_ShouldInitializeRouteKeys()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.RouteKeys.Should().NotBeNull();
        sut.RouteKeys.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeRouteKeysConfig()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.RouteKeysConfig.Should().NotBeNull();
        sut.RouteKeysConfig.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeUpstreamHeaderTemplates()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.UpstreamHeaderTemplates.Should().NotBeNull();
        sut.UpstreamHeaderTemplates.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeUpstreamHttpMethodToGet()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.UpstreamHttpMethod.Should().NotBeNull();
        sut.UpstreamHttpMethod.Should().HaveCount(1);
        sut.UpstreamHttpMethod.Should().Contain(HttpMethods.Get);
    }

    [Fact]
    public void Constructor_ShouldSetPriorityToOne()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.Priority.Should().Be(1);
    }

    [Fact]
    public void Constructor_ShouldSetRouteIsCaseSensitiveToFalse()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.RouteIsCaseSensitive.Should().BeFalse();
    }

    [Fact]
    public void Constructor_ShouldSetAggregatorToNull()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.Aggregator.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetUpstreamHostToNull()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.UpstreamHost.Should().BeNull();
    }

    [Fact]
    public void Constructor_ShouldSetUpstreamPathTemplateToNull()
    {
        // Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.UpstreamPathTemplate.Should().BeNull();
    }

    [Fact]
    public void Aggregator_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.Aggregator = "CustomAggregator";

        // Assert
        sut.Aggregator.Should().Be("CustomAggregator");
    }

    [Fact]
    public void Priority_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.Priority = 10;

        // Assert
        sut.Priority.Should().Be(10);
    }

    [Fact]
    public void RouteIsCaseSensitive_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.RouteIsCaseSensitive = true;

        // Assert
        sut.RouteIsCaseSensitive.Should().BeTrue();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.RouteKeys.Add("route1");
        sut.RouteKeys.Add("route2");

        // Assert
        sut.RouteKeys.Should().HaveCount(2);
        sut.RouteKeys.Should().Contain("route1");
        sut.RouteKeys.Should().Contain("route2");
    }

    [Fact]
    public void RouteKeys_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileAggregateRoute();
        var routeKeys = new HashSet<string> { "key1", "key2", "key3" };

        // Act
        sut.RouteKeys = routeKeys;

        // Assert
        sut.RouteKeys.Should().HaveCount(3);
    }

    [Fact]
    public void RouteKeysConfig_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileAggregateRoute();
        var config = new AggregateRouteConfig
        {
            RouteKey = "route1",
            Parameter = "param1",
            JsonPath = "$.data"
        };

        // Act
        sut.RouteKeysConfig.Add(config);

        // Assert
        sut.RouteKeysConfig.Should().HaveCount(1);
        sut.RouteKeysConfig[0].RouteKey.Should().Be("route1");
    }

    [Fact]
    public void UpstreamHeaderTemplates_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.UpstreamHeaderTemplates["Authorization"] = "Bearer {token}";

        // Assert
        sut.UpstreamHeaderTemplates.Should().ContainKey("Authorization");
    }

    [Fact]
    public void UpstreamHost_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.UpstreamHost = "example.com";

        // Assert
        sut.UpstreamHost.Should().Be("example.com");
    }

    [Fact]
    public void UpstreamHttpMethod_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.UpstreamHttpMethod = new HashSet<string> { "GET", "POST" };

        // Assert
        sut.UpstreamHttpMethod.Should().HaveCount(2);
        sut.UpstreamHttpMethod.Should().Contain("GET");
        sut.UpstreamHttpMethod.Should().Contain("POST");
    }

    [Fact]
    public void UpstreamPathTemplate_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileAggregateRoute();

        // Act
        sut.UpstreamPathTemplate = "/api/aggregate";

        // Assert
        sut.UpstreamPathTemplate.Should().Be("/api/aggregate");
    }

    [Fact]
    public void Should_ImplementIRouteUpstream()
    {
        // Arrange & Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.Should().BeAssignableTo<IRouteUpstream>();
    }

    [Fact]
    public void Should_ImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileAggregateRoute();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void IRouteUpstream_ShouldExposeCorrectProperties()
    {
        // Arrange
        var sut = new FileAggregateRoute
        {
            UpstreamHeaderTemplates = new Dictionary<string, string> { { "header", "value" } },
            UpstreamPathTemplate = "/api/aggregate",
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            RouteIsCaseSensitive = true,
            Priority = 5
        };

        // Act
        IRouteUpstream routeUpstream = sut;

        // Assert
        routeUpstream.UpstreamHeaderTemplates.Should().ContainKey("header");
        routeUpstream.UpstreamPathTemplate.Should().Be("/api/aggregate");
        routeUpstream.UpstreamHttpMethod.Should().Contain("GET");
        routeUpstream.RouteIsCaseSensitive.Should().BeTrue();
        routeUpstream.Priority.Should().Be(5);
    }

    [Fact]
    public void IRouteGroup_ShouldExposeCorrectProperties()
    {
        // Arrange
        var sut = new FileAggregateRoute();
        sut.RouteKeys = new HashSet<string> { "route1", "route2" };

        // Act
        IRouteGroup routeGroup = sut;

        // Assert
        routeGroup.RouteKeys.Should().HaveCount(2);
    }
}
