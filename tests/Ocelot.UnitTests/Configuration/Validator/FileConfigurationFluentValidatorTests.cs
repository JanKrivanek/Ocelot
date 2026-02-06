using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Ocelot.QualityOfService;
using Ocelot.Responses;
using Ocelot.ServiceDiscovery;
using Ocelot.ServiceDiscovery.Providers;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class FileConfigurationFluentValidatorTests
{
    #region Basic Validation Tests

    [Fact]
    public async Task IsValid_WithEmptyConfiguration_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration();

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
        result.Data.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task IsValid_WithValidSingleRoute_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/v1/values", "/api/values"),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithInvalidRoute_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = string.Empty, // Invalid
                    UpstreamPathTemplate = "/api",
                    DownstreamHostAndPorts = new List<FileHostAndPort>
                    {
                        new FileHostAndPort { Host = "localhost", Port = 80 },
                    },
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("Downstream Path Template"));
    }

    #endregion

    #region Duplicate Route Detection Tests

    [Fact]
    public async Task IsValid_WithDuplicateRoutes_SamePathAndMethod_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream1", new HashSet<string> { "GET" }),
                CreateValidRoute("/api/values", "/downstream2", new HashSet<string> { "GET" }),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("duplicate"));
    }

    [Fact]
    public async Task IsValid_WithSamePathDifferentMethods_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream1", new HashSet<string> { "GET" }),
                CreateValidRoute("/api/values", "/downstream2", new HashSet<string> { "POST" }),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithCatchAllMethod_AndSpecificMethod_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream1", new HashSet<string>()), // Catch-all
                CreateValidRoute("/api/values", "/downstream2", new HashSet<string> { "GET" }),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
    }

    [Fact]
    public async Task IsValid_WithMultipleCatchAllMethodRoutes_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream1", new HashSet<string>()), // Catch-all
                CreateValidRoute("/api/values", "/downstream2", new HashSet<string>()), // Catch-all
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
    }

    [Fact]
    public async Task IsValid_WithDifferentUpstreamHosts_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/values", "/downstream1", new HashSet<string> { "GET" });
        route1.UpstreamHost = "host1.com";
        var route2 = CreateValidRoute("/api/values", "/downstream2", new HashSet<string> { "GET" });
        route2.UpstreamHost = "host2.com";

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1, route2 },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithDifferentUpstreamHeaderTemplates_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/values", "/downstream1", new HashSet<string> { "GET" });
        route1.UpstreamHeaderTemplates = new Dictionary<string, string> { { "Version", "v1" } };
        var route2 = CreateValidRoute("/api/values", "/downstream2", new HashSet<string> { "GET" });
        route2.UpstreamHeaderTemplates = new Dictionary<string, string> { { "Version", "v2" } };

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1, route2 },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithSameHeaderTemplates_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/values", "/downstream1", new HashSet<string> { "GET" });
        route1.UpstreamHeaderTemplates = new Dictionary<string, string> { { "Version", "v1" } };
        var route2 = CreateValidRoute("/api/values", "/downstream2", new HashSet<string> { "GET" });
        route2.UpstreamHeaderTemplates = new Dictionary<string, string> { { "Version", "v1" } };

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1, route2 },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
    }

    #endregion

    #region Placeholder Validation Tests

    [Fact]
    public async Task IsValid_WithDuplicatePlaceholderInUpstreamPath_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/{id}/items/{id}", "/downstream/{id}/items/{id2}"),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("UpstreamPathTemplate") && e.Message.Contains("duplicated placeholder"));
    }

    [Fact]
    public async Task IsValid_WithDuplicatePlaceholderInDownstreamPath_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/{id}/items/{id2}", "/downstream/{id}/items/{id}"),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("DownstreamPathTemplate") && e.Message.Contains("duplicated placeholder"));
    }

    [Fact]
    public async Task IsValid_WithUniquePlaceholders_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/{id}/items/{itemId}", "/downstream/{id}/items/{itemId}"),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithCatchAllPlaceholder_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/{everything}", "/downstream/{everything}"),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    #endregion

    #region Service Discovery Provider Tests

    [Fact]
    public async Task IsValid_WithServiceDiscoveryInRoute_AndNoProviderRegistered_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route = CreateValidRoute("/api/values", "/downstream");
        route.ServiceName = "my-service";
        route.DownstreamHostAndPorts = new List<FileHostAndPort>(); // Empty, relies on service discovery

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    Type = "Consul",
                    Host = "localhost",
                    Port = 8500,
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("ServiceDiscoveryFinderDelegate"));
    }

    [Fact]
    public async Task IsValid_WithServiceDiscoveryInRoute_AndProviderRegistered_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: true, authSchemes: new List<string>());
        var route = CreateValidRoute("/api/values", "/downstream");
        route.ServiceName = "my-service";
        route.DownstreamHostAndPorts = new List<FileHostAndPort>(); // Empty, relies on service discovery

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    Type = "Consul",
                    Host = "localhost",
                    Port = 8500,
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithServiceFabricType_AndNoProviderRegistered_ShouldReturnNoError()
    {
        // Arrange - ServiceFabric is a built-in type that doesn't require registration
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route = CreateValidRoute("/api/values", "/downstream");
        route.ServiceName = "my-service";
        route.DownstreamHostAndPorts = new List<FileHostAndPort>();

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    Type = "ServiceFabric",
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithEmptyServiceDiscoveryType_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream"),
            },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                ServiceDiscoveryProvider = new FileServiceDiscoveryProvider
                {
                    Type = string.Empty,
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    #endregion

    #region Aggregate Routes Tests

    [Fact]
    public async Task IsValid_WithValidAggregateRoute_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/users", "/users");
        route1.Key = "users";
        var route2 = CreateValidRoute("/api/products", "/products");
        route2.Key = "products";

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1, route2 },
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    UpstreamPathTemplate = "/api/aggregate",
                    RouteKeys = new HashSet<string> { "users", "products" },
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithAggregateRoute_ReferencingNonExistentRoute_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/users", "/users");
        route1.Key = "users";

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1 },
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    UpstreamPathTemplate = "/api/aggregate",
                    RouteKeys = new HashSet<string> { "users", "products" }, // products doesn't exist
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("do not exist"));
    }

    [Fact]
    public async Task IsValid_WithDuplicateAggregateRoutes_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/users", "/users");
        route1.Key = "users";

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1 },
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    UpstreamPathTemplate = "/api/aggregate",
                    RouteKeys = new HashSet<string> { "users" },
                },
                new FileAggregateRoute
                {
                    UpstreamPathTemplate = "/api/aggregate",
                    RouteKeys = new HashSet<string> { "users" },
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("duplicate aggregate"));
    }

    [Fact]
    public async Task IsValid_WithRouteConflictingWithAggregate_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/users", "/users");
        route1.Key = "users";
        var route2 = CreateValidRoute("/api/aggregate", "/aggregate");
        route2.UpstreamHttpMethod = new HashSet<string> { "GET" }; // Aggregates use GET

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1, route2 },
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    UpstreamPathTemplate = "/api/aggregate",
                    RouteKeys = new HashSet<string> { "users" },
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("duplicate aggregate"));
    }

    [Fact]
    public async Task IsValid_WithAggregateRoute_ReferencingRouteWithRequestIdKey_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var route1 = CreateValidRoute("/api/users", "/users");
        route1.Key = "users";
        route1.RequestIdKey = "X-Request-Id"; // Has RequestIdKey

        var config = new FileConfiguration
        {
            Routes = new List<FileRoute> { route1 },
            Aggregates = new List<FileAggregateRoute>
            {
                new FileAggregateRoute
                {
                    UpstreamPathTemplate = "/api/aggregate",
                    RouteKeys = new HashSet<string> { "users" },
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().Contain(e => e.Message.Contains("RequestIdKey"));
    }

    #endregion

    #region Global Configuration Validation Tests

    [Fact]
    public async Task IsValid_WithInvalidGlobalAuthenticationOptions_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string> { "Bearer" });
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream"),
            },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                AuthenticationOptions = new FileGlobalAuthenticationOptions
                {
                    AuthenticationProviderKey = "InvalidScheme",
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
    }

    [Fact]
    public async Task IsValid_WithValidGlobalAuthenticationOptions_ShouldReturnNoError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string> { "Bearer" });
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream"),
            },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                AuthenticationOptions = new FileGlobalAuthenticationOptions
                {
                    AuthenticationProviderKey = "Bearer",
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task IsValid_WithGlobalQosEnabled_AndNoHandler_ShouldReturnError()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream"),
            },
            GlobalConfiguration = new FileGlobalConfiguration
            {
                QoSOptions = new FileGlobalQoSOptions
                {
                    Timeout = 5000,
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
    }

    #endregion

    #region Multiple Error Tests

    [Fact]
    public async Task IsValid_WithMultipleErrors_ShouldReturnAllErrors()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = string.Empty, // Error 1
                    UpstreamPathTemplate = string.Empty, // Error 2
                    DownstreamHostAndPorts = new List<FileHostAndPort>(), // Error 3
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Count.Should().BeGreaterThan(1);
    }

    #endregion

    #region Response Type Tests

    [Fact]
    public async Task IsValid_ShouldReturnOkResponse()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration();

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Should().BeOfType<OkResponse<ConfigurationValidationResult>>();
    }

    [Fact]
    public async Task IsValid_WhenValid_ShouldReturnResultWithIsErrorFalse()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                CreateValidRoute("/api/values", "/downstream"),
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeFalse();
        result.Data.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task IsValid_WhenInvalid_ShouldReturnResultWithIsErrorTrue()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, withServiceDiscovery: false, authSchemes: new List<string>());
        var config = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = string.Empty,
                    UpstreamPathTemplate = "/api",
                },
            },
        };

        // Act
        var result = await validator.IsValid(config);

        // Assert
        result.Data.IsError.Should().BeTrue();
        result.Data.Errors.Should().NotBeEmpty();
    }

    #endregion

    #region Helper Methods

    private static FileRoute CreateValidRoute(string upstreamPath, string downstreamPath, HashSet<string> httpMethods = null)
    {
        return new FileRoute
        {
            UpstreamPathTemplate = upstreamPath,
            DownstreamPathTemplate = downstreamPath,
            UpstreamHttpMethod = httpMethods ?? new HashSet<string> { "GET" },
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "localhost", Port = 80 },
            },
        };
    }

    private static FileConfigurationFluentValidator CreateValidator(bool withQosHandler, bool withServiceDiscovery, List<string> authSchemes)
    {
        var services = new ServiceCollection();

        if (withQosHandler)
        {
            QosDelegatingHandlerDelegate handler = (route, accessor, factory) => null;
            services.AddSingleton(handler);
        }

        if (withServiceDiscovery)
        {
            ServiceDiscoveryFinderDelegate sdFinder = (provider, config, route) => Mock.Of<IServiceDiscoveryProvider>();
            services.AddSingleton(sdFinder);
        }

        // Setup authentication scheme provider
        var authSchemeProvider = new Mock<IAuthenticationSchemeProvider>();
        var schemes = authSchemes
            .Select(name => new AuthenticationScheme(name, name, typeof(TestAuthHandler)))
            .ToList();
        authSchemeProvider.Setup(x => x.GetAllSchemesAsync()).ReturnsAsync(schemes);
        services.AddSingleton(authSchemeProvider.Object);

        var serviceProvider = services.BuildServiceProvider();

        var hostAndPortValidator = new HostAndPortValidator();
        var qosValidator = new FileQoSOptionsFluentValidator(serviceProvider);
        var authValidator = new FileAuthenticationOptionsValidator(authSchemeProvider.Object);

        var routeFluentValidator = new RouteFluentValidator(hostAndPortValidator, qosValidator, authValidator);
        var globalConfigValidator = new FileGlobalConfigurationFluentValidator(qosValidator, authValidator);

        return new FileConfigurationFluentValidator(serviceProvider, routeFluentValidator, globalConfigValidator);
    }

    // Dummy handler type for creating AuthenticationScheme instances
    private class TestAuthHandler : IAuthenticationHandler
    {
        public Task<AuthenticateResult> AuthenticateAsync() => throw new NotImplementedException();
        public Task ChallengeAsync(AuthenticationProperties properties) => throw new NotImplementedException();
        public Task ForbidAsync(AuthenticationProperties properties) => throw new NotImplementedException();
        public Task InitializeAsync(AuthenticationScheme scheme, Microsoft.AspNetCore.Http.HttpContext context) => throw new NotImplementedException();
    }

    #endregion
}
