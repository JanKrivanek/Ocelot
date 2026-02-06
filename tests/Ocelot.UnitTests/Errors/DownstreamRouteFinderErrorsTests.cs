using FluentAssertions;
using Ocelot.DownstreamRouteFinder.Finder;
using Ocelot.Errors;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="UnableToFindDownstreamRouteError"/> class.
/// </summary>
public class DownstreamRouteFinderErrorsTests
{
    [Fact]
    public void UnableToFindDownstreamRouteError_Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnableToFindDownstreamRouteError("/api/values", "GET");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnableToFindDownstreamRouteError);
    }

    [Fact]
    public void UnableToFindDownstreamRouteError_Constructor_ShouldSetHttpStatusCode404NotFound()
    {
        // Arrange & Act
        var error = new UnableToFindDownstreamRouteError("/api/values", "GET");

        // Assert
        error.HttpStatusCode.Should().Be((int)HttpStatusCode.NotFound);
    }

    [Fact]
    public void UnableToFindDownstreamRouteError_Constructor_ShouldSetMessageWithPathAndVerb()
    {
        // Arrange
        const string path = "/api/users/123";
        const string httpVerb = "POST";

        // Act
        var error = new UnableToFindDownstreamRouteError(path, httpVerb);

        // Assert
        error.Message.Should().Contain(path);
        error.Message.Should().Contain(httpVerb);
        error.Message.Should().Be($"Failed to match route configuration for upstream: {httpVerb} {path}");
    }

    [Theory]
    [InlineData("/api/products", "GET")]
    [InlineData("/users/{id}", "DELETE")]
    [InlineData("/orders", "PUT")]
    [InlineData("/", "OPTIONS")]
    public void UnableToFindDownstreamRouteError_WithDifferentPathsAndVerbs_ShouldSetMessageCorrectly(
        string path, string httpVerb)
    {
        // Act
        var error = new UnableToFindDownstreamRouteError(path, httpVerb);

        // Assert
        error.Message.Should().Contain(path);
        error.Message.Should().Contain(httpVerb);
    }

    [Fact]
    public void UnableToFindDownstreamRouteError_ToString_ShouldReturnFormattedMessage()
    {
        // Arrange
        var error = new UnableToFindDownstreamRouteError("/test", "GET");

        // Act
        var result = error.ToString();

        // Assert
        result.Should().StartWith(OcelotErrorCode.UnableToFindDownstreamRouteError.ToString());
        result.Should().Contain("/test");
        result.Should().Contain("GET");
    }

    [Fact]
    public void UnableToFindDownstreamRouteError_MessageFormat_ShouldBeConsistent()
    {
        // Arrange
        var error = new UnableToFindDownstreamRouteError("/api/test", "PATCH");

        // Act & Assert
        error.Message.Should().StartWith("Failed to match route configuration for upstream:");
    }
}
