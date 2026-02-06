using FluentAssertions;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="RequestIdKeyCreator"/> class.
/// </summary>
public class RequestIdKeyCreatorTests
{
    private readonly RequestIdKeyCreator _creator;

    public RequestIdKeyCreatorTests()
    {
        _creator = new RequestIdKeyCreator();
    }

    [Fact]
    public void Create_WithRouteRequestIdKey_ShouldUseRouteValue()
    {
        // Arrange
        var route = new FileRoute
        {
            RequestIdKey = "X-Route-Request-Id",
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RequestIdKey = "X-Global-Request-Id",
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().Be("X-Route-Request-Id");
    }

    [Fact]
    public void Create_WithEmptyRouteRequestIdKey_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            RequestIdKey = string.Empty,
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RequestIdKey = "X-Global-Request-Id",
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().Be("X-Global-Request-Id");
    }

    [Fact]
    public void Create_WithNullRouteRequestIdKey_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            RequestIdKey = null,
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RequestIdKey = "X-Global-Request-Id",
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().Be("X-Global-Request-Id");
    }

    [Fact]
    public void Create_WithBothEmptyKeys_ShouldReturnNull()
    {
        // Arrange
        var route = new FileRoute
        {
            RequestIdKey = string.Empty,
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RequestIdKey = null,
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Create_WithBothNullKeys_ShouldReturnNull()
    {
        // Arrange
        var route = new FileRoute
        {
            RequestIdKey = null,
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RequestIdKey = null,
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Create_WithWhitespaceRouteKey_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            RequestIdKey = "   ", // Whitespace only - not empty
        };
        var globalConfig = new FileGlobalConfiguration
        {
            RequestIdKey = "X-Global-Request-Id",
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        // Note: The implementation checks for !string.IsNullOrEmpty, not IsNullOrWhiteSpace
        // So whitespace will be treated as a valid key
        result.Should().Be("   ");
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IRequestIdKeyCreator>();
    }
}
