using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class InterfaceTests
{
    // IRouteGroup tests
    public class IRouteGroupTests
    {
        [Fact]
        public void IRouteGroup_ShouldHaveRouteKeysProperty()
        {
            // Arrange - Using a concrete implementation
            IRouteGroup routeGroup = new FileGlobalAuthenticationOptions
            {
                RouteKeys = new HashSet<string> { "key1", "key2" }
            };

            // Assert
            routeGroup.RouteKeys.Should().NotBeNull();
            routeGroup.RouteKeys.Should().HaveCount(2);
            routeGroup.RouteKeys.Should().Contain("key1");
            routeGroup.RouteKeys.Should().Contain("key2");
        }

        [Fact]
        public void IRouteGroup_RouteKeys_ShouldBeSettable()
        {
            // Arrange
            IRouteGroup routeGroup = new FileGlobalCacheOptions();
            var newKeys = new HashSet<string> { "new-key" };

            // Act
            routeGroup.RouteKeys = newKeys;

            // Assert
            routeGroup.RouteKeys.Should().BeSameAs(newKeys);
        }

        [Fact]
        public void IRouteGroup_RouteKeys_ShouldSupportNull()
        {
            // Arrange
            IRouteGroup routeGroup = new FileGlobalQoSOptions
            {
                RouteKeys = new HashSet<string> { "temp" }
            };

            // Act
            routeGroup.RouteKeys = null;

            // Assert
            routeGroup.RouteKeys.Should().BeNull();
        }
    }

    // IRouteGrouping tests
    public class IRouteGroupingTests
    {
        [Fact]
        public void IRouteGrouping_ShouldHaveKeyProperty()
        {
            // Arrange
            IRouteGrouping routeGrouping = new FileRoute { Key = "my-route-key" };

            // Assert
            routeGrouping.Key.Should().Be("my-route-key");
        }

        [Fact]
        public void IRouteGrouping_Key_ShouldBeSettable()
        {
            // Arrange
            IRouteGrouping routeGrouping = new FileDynamicRoute();

            // Act
            routeGrouping.Key = "dynamic-key";

            // Assert
            routeGrouping.Key.Should().Be("dynamic-key");
        }

        [Fact]
        public void IRouteGrouping_Key_ShouldSupportNull()
        {
            // Arrange
            IRouteGrouping routeGrouping = new FileRoute { Key = "temp" };

            // Act
            routeGrouping.Key = null;

            // Assert
            routeGrouping.Key.Should().BeNull();
        }
    }

    // IRouteRateLimiting tests
    public class IRouteRateLimitingTests
    {
        [Fact]
        public void IRouteRateLimiting_ShouldInheritFromIRouteGrouping()
        {
            // Arrange
            IRouteRateLimiting routeRateLimiting = new FileRoute();

            // Assert
            routeRateLimiting.Should().BeAssignableTo<IRouteGrouping>();
        }

        [Fact]
        public void IRouteRateLimiting_ShouldHaveRateLimitOptionsProperty()
        {
            // Arrange
            var rateLimitOptions = new FileRateLimitByHeaderRule { Limit = 100 };
            IRouteRateLimiting routeRateLimiting = new FileRoute
            {
                RateLimitOptions = rateLimitOptions
            };

            // Assert
            routeRateLimiting.RateLimitOptions.Should().NotBeNull();
            routeRateLimiting.RateLimitOptions.Limit.Should().Be(100);
        }

        [Fact]
        public void IRouteRateLimiting_RateLimitOptions_ShouldSupportNull()
        {
            // Arrange
            IRouteRateLimiting routeRateLimiting = new FileRoute
            {
                RateLimitOptions = null
            };

            // Assert
            routeRateLimiting.RateLimitOptions.Should().BeNull();
        }
    }

    // IRouteUpstream tests
    public class IRouteUpstreamTests
    {
        [Fact]
        public void IRouteUpstream_ShouldHaveUpstreamHeaderTemplatesProperty()
        {
            // Arrange
            IRouteUpstream routeUpstream = new FileRoute
            {
                UpstreamHeaderTemplates = new Dictionary<string, string> { { "Auth", "Bearer {token}" } }
            };

            // Assert
            routeUpstream.UpstreamHeaderTemplates.Should().ContainKey("Auth");
        }

        [Fact]
        public void IRouteUpstream_ShouldHaveUpstreamPathTemplateProperty()
        {
            // Arrange
            IRouteUpstream routeUpstream = new FileRoute
            {
                UpstreamPathTemplate = "/api/users"
            };

            // Assert
            routeUpstream.UpstreamPathTemplate.Should().Be("/api/users");
        }

        [Fact]
        public void IRouteUpstream_ShouldHaveUpstreamHttpMethodProperty()
        {
            // Arrange
            IRouteUpstream routeUpstream = new FileRoute
            {
                UpstreamHttpMethod = new HashSet<string> { "GET", "POST" }
            };

            // Assert
            routeUpstream.UpstreamHttpMethod.Should().HaveCount(2);
            routeUpstream.UpstreamHttpMethod.Should().Contain("GET");
        }

        [Fact]
        public void IRouteUpstream_ShouldHaveRouteIsCaseSensitiveProperty()
        {
            // Arrange
            IRouteUpstream routeUpstream = new FileRoute
            {
                RouteIsCaseSensitive = true
            };

            // Assert
            routeUpstream.RouteIsCaseSensitive.Should().BeTrue();
        }

        [Fact]
        public void IRouteUpstream_ShouldHavePriorityProperty()
        {
            // Arrange
            IRouteUpstream routeUpstream = new FileRoute
            {
                Priority = 10
            };

            // Assert
            routeUpstream.Priority.Should().Be(10);
        }

        [Fact]
        public void IRouteUpstream_FileAggregateRoute_ShouldImplementInterface()
        {
            // Arrange
            IRouteUpstream routeUpstream = new FileAggregateRoute
            {
                UpstreamPathTemplate = "/api/aggregate",
                UpstreamHttpMethod = new HashSet<string> { "GET" },
                Priority = 5
            };

            // Assert
            routeUpstream.UpstreamPathTemplate.Should().Be("/api/aggregate");
            routeUpstream.UpstreamHttpMethod.Should().Contain("GET");
            routeUpstream.Priority.Should().Be(5);
        }
    }

    // Test implementations with multiple interfaces
    public class MultipleInterfaceImplementationTests
    {
        [Fact]
        public void FileRoute_ShouldImplementMultipleInterfaces()
        {
            // Arrange
            var fileRoute = new FileRoute
            {
                Key = "test-key",
                UpstreamPathTemplate = "/api/test",
                RateLimitOptions = new FileRateLimitByHeaderRule { Limit = 100 }
            };

            // Assert - FileRoute implements IRouteUpstream, IRouteGrouping, IRouteRateLimiting
            fileRoute.Should().BeAssignableTo<IRouteUpstream>();
            fileRoute.Should().BeAssignableTo<IRouteGrouping>();
            fileRoute.Should().BeAssignableTo<IRouteRateLimiting>();
            fileRoute.Should().BeAssignableTo<ICloneable>();
        }

        [Fact]
        public void FileDynamicRoute_ShouldImplementMultipleInterfaces()
        {
            // Arrange
            var fileDynamicRoute = new FileDynamicRoute
            {
                Key = "dynamic-key",
                RateLimitOptions = new FileRateLimitByHeaderRule { Limit = 50 }
            };

            // Assert
            fileDynamicRoute.Should().BeAssignableTo<IRouteGrouping>();
            fileDynamicRoute.Should().BeAssignableTo<IRouteRateLimiting>();
        }

        [Fact]
        public void FileAggregateRoute_ShouldImplementMultipleInterfaces()
        {
            // Arrange
            var fileAggregateRoute = new FileAggregateRoute
            {
                UpstreamPathTemplate = "/api/aggregate",
                RouteKeys = new HashSet<string> { "route1", "route2" }
            };

            // Assert
            fileAggregateRoute.Should().BeAssignableTo<IRouteUpstream>();
            fileAggregateRoute.Should().BeAssignableTo<IRouteGroup>();
        }
    }
}
