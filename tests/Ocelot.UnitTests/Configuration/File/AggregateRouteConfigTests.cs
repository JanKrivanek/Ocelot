using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class AggregateRouteConfigTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new AggregateRouteConfig();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetRouteKeyToNull()
    {
        // Act
        var sut = new AggregateRouteConfig();

        // Assert
        sut.RouteKey.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetParameterToNull()
    {
        // Act
        var sut = new AggregateRouteConfig();

        // Assert
        sut.Parameter.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetJsonPathToNull()
    {
        // Act
        var sut = new AggregateRouteConfig();

        // Assert
        sut.JsonPath.Should().BeNull();
    }

    [Fact]
    public void RouteKey_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.RouteKey = "route-1";

        // Assert
        sut.RouteKey.Should().Be("route-1");
    }

    [Fact]
    public void RouteKey_ShouldSupportNull()
    {
        // Arrange
        var sut = new AggregateRouteConfig { RouteKey = "test" };

        // Act
        sut.RouteKey = null;

        // Assert
        sut.RouteKey.Should().BeNull();
    }

    [Fact]
    public void RouteKey_ShouldSupportEmptyString()
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.RouteKey = string.Empty;

        // Assert
        sut.RouteKey.Should().BeEmpty();
    }

    [Fact]
    public void Parameter_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.Parameter = "id";

        // Assert
        sut.Parameter.Should().Be("id");
    }

    [Fact]
    public void Parameter_ShouldSupportNull()
    {
        // Arrange
        var sut = new AggregateRouteConfig { Parameter = "test" };

        // Act
        sut.Parameter = null;

        // Assert
        sut.Parameter.Should().BeNull();
    }

    [Fact]
    public void Parameter_ShouldSupportEmptyString()
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.Parameter = string.Empty;

        // Assert
        sut.Parameter.Should().BeEmpty();
    }

    [Fact]
    public void JsonPath_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.JsonPath = "$.data.items";

        // Assert
        sut.JsonPath.Should().Be("$.data.items");
    }

    [Fact]
    public void JsonPath_ShouldSupportNull()
    {
        // Arrange
        var sut = new AggregateRouteConfig { JsonPath = "$.test" };

        // Act
        sut.JsonPath = null;

        // Assert
        sut.JsonPath.Should().BeNull();
    }

    [Fact]
    public void JsonPath_ShouldSupportEmptyString()
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.JsonPath = string.Empty;

        // Assert
        sut.JsonPath.Should().BeEmpty();
    }

    [Theory]
    [InlineData("$")]
    [InlineData("$.data")]
    [InlineData("$.data.items")]
    [InlineData("$.data[0]")]
    [InlineData("$.data[*].name")]
    [InlineData("$..name")]
    public void JsonPath_ShouldSupportVariousJsonPathExpressions(string jsonPath)
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.JsonPath = jsonPath;

        // Assert
        sut.JsonPath.Should().Be(jsonPath);
    }

    [Fact]
    public void AllProperties_ShouldBeSettable()
    {
        // Arrange
        var sut = new AggregateRouteConfig();

        // Act
        sut.RouteKey = "users-route";
        sut.Parameter = "userId";
        sut.JsonPath = "$.users[0].id";

        // Assert
        sut.RouteKey.Should().Be("users-route");
        sut.Parameter.Should().Be("userId");
        sut.JsonPath.Should().Be("$.users[0].id");
    }
}
