using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="AuthenticationOptionsCreator"/> class.
/// </summary>
public class AuthenticationOptionsCreatorTests
{
    private readonly AuthenticationOptionsCreator _creator;

    public AuthenticationOptionsCreatorTests()
    {
        _creator = new AuthenticationOptionsCreator();
    }

    [Fact]
    public void Create_FromFileAuthenticationOptions_ShouldReturnAuthenticationOptions()
    {
        // Arrange
        var fileOptions = new FileAuthenticationOptions
        {
            AuthenticationProviderKeys = new[] { "Bearer" },
            AllowedScopes = new List<string> { "read", "write" },
            AllowAnonymous = true,
        };

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.AuthenticationProviderKeys.Should().Contain("Bearer");
        result.AllowedScopes.Should().Contain("read");
        result.AllowedScopes.Should().Contain("write");
        result.AllowAnonymous.Should().BeTrue();
    }

    [Fact]
    public void Create_FromFileAuthenticationOptions_WithNullOptions_ShouldReturnDefaultAuthenticationOptions()
    {
        // Arrange
        var fileOptions = new FileAuthenticationOptions();

        // Act
        var result = _creator.Create(fileOptions);

        // Assert
        result.Should().NotBeNull();
        result.AuthenticationProviderKeys.Should().BeEmpty();
        result.AllowedScopes.Should().BeEmpty();
        result.AllowAnonymous.Should().BeFalse();
    }

    [Fact]
    public void Create_FromFileRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        FileRoute route = null;
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("route");
    }

    [Fact]
    public void Create_FromFileRoute_WithNullGlobalConfiguration_ShouldThrowArgumentNullException()
    {
        // Arrange
        var route = new FileRoute();
        FileGlobalConfiguration globalConfig = null;

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("globalConfiguration");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WithNullRoute_ShouldThrowArgumentNullException()
    {
        // Arrange
        FileDynamicRoute route = null;
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("route");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WithNullGlobalConfiguration_ShouldThrowArgumentNullException()
    {
        // Arrange
        var route = new FileDynamicRoute();
        FileGlobalConfiguration globalConfig = null;

        // Act
        var act = () => _creator.Create(route, globalConfig);

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("globalConfiguration");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "GlobalBearer" },
                AllowedScopes = new List<string> { "global-scope" },
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("GlobalBearer");
        result.AllowedScopes.Should().Contain("global-scope");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalHasEmptyRouteKeys_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "GlobalBearer" },
                RouteKeys = new HashSet<string>(), // Empty means global
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("GlobalBearer");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsSpecificToRoute_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "GlobalBearer" },
                RouteKeys = new HashSet<string> { "route1" }, // Specific to this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("GlobalBearer");
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasNoOptions_AndGlobalIsNotForThisRoute_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "GlobalBearer" },
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().BeEmpty();
    }

    [Fact]
    public void Create_FromFileRoute_WhenRouteHasOptions_AndNoGlobalOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            AuthenticationOptions = new FileAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "RouteBearer" },
                AllowedScopes = new List<string> { "route-scope" },
            },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("RouteBearer");
        result.AllowedScopes.Should().Contain("route-scope");
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndIsGlobal_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            AuthenticationOptions = new FileAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "RouteBearer" },
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "GlobalBearer" },
                AllowedScopes = new List<string> { "global-scope" },
                RouteKeys = null, // Applies to all routes
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("RouteBearer"); // Route wins
        result.AllowedScopes.Should().Contain("global-scope"); // From global
    }

    [Fact]
    public void Create_FromFileRoute_WhenBothRouteAndGlobalHaveOptions_AndNotInGroup_ShouldUseRouteOnly()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            AuthenticationOptions = new FileAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "RouteBearer" },
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "GlobalBearer" },
                AllowedScopes = new List<string> { "global-scope" },
                RouteKeys = new HashSet<string> { "other-route" }, // Not for this route
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("RouteBearer");
        result.AllowedScopes.Should().BeEmpty(); // Not merged
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenRouteHasNoOptions_AndGlobalIsGlobal_ShouldUseGlobalOptions()
    {
        // Arrange
        var route = new FileDynamicRoute { Key = "dynamic1" };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "GlobalBearer" },
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("GlobalBearer");
    }

    [Fact]
    public void Create_FromFileDynamicRoute_WhenBothHaveOptions_ShouldMergeOptions()
    {
        // Arrange
        var route = new FileDynamicRoute
        {
            Key = "dynamic1",
            AuthenticationOptions = new FileAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "DynamicBearer" },
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AllowedScopes = new List<string> { "global-scope" },
                AllowAnonymous = true,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("DynamicBearer");
        result.AllowedScopes.Should().Contain("global-scope");
        result.AllowAnonymous.Should().BeTrue();
    }

    [Fact]
    public void Create_WhenBothOptionsAreNull_ShouldReturnDefaultOptions()
    {
        // Arrange
        var route = new FileRoute { Key = "route1" };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.AuthenticationProviderKeys.Should().BeEmpty();
        result.AllowedScopes.Should().BeEmpty();
        result.AllowAnonymous.Should().BeFalse();
    }

    [Fact]
    public void Create_MergeWithAllowAnonymous_RouteNullGlobalTrue_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            AuthenticationOptions = new FileAuthenticationOptions
            {
                AllowAnonymous = null, // Route doesn't specify
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AllowAnonymous = true,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAnonymous.Should().BeTrue();
    }

    [Fact]
    public void Create_MergeWithAllowAnonymous_RouteFalseGlobalTrue_ShouldUseRouteValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            AuthenticationOptions = new FileAuthenticationOptions
            {
                AllowAnonymous = false, // Route specifies false
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AllowAnonymous = true,
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AllowAnonymous.Should().BeFalse();
    }

    [Fact]
    public void Create_MergeAuthenticationProviderKey_RouteEmptyGlobalSet_ShouldUseGlobalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            Key = "route1",
            AuthenticationOptions = new FileAuthenticationOptions
            {
#pragma warning disable CS0618 // Type or member is obsolete
                AuthenticationProviderKey = string.Empty, // Route doesn't specify
#pragma warning restore CS0618 // Type or member is obsolete
            },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
#pragma warning disable CS0618 // Type or member is obsolete
                AuthenticationProviderKey = "GlobalKey",
#pragma warning restore CS0618 // Type or member is obsolete
            },
        };

        // Act
        var result = _creator.Create(route, globalConfig);

        // Assert
        result.AuthenticationProviderKeys.Should().Contain("GlobalKey");
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IAuthenticationOptionsCreator>();
    }
}
