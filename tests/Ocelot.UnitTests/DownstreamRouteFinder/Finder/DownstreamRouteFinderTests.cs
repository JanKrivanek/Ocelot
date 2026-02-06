using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.DownstreamRouteFinder;
using Ocelot.DownstreamRouteFinder.Finder;
using Ocelot.DownstreamRouteFinder.HeaderMatcher;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Responses;
using Ocelot.Values;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.DownstreamRouteFinder.Finder;

/// <summary>
/// Tests for <see cref="Ocelot.DownstreamRouteFinder.Finder.DownstreamRouteFinder"/>.
/// </summary>
public class DownstreamRouteFinderTests
{
    private readonly Mock<IUrlPathToUrlTemplateMatcher> _mockUrlMatcher;
    private readonly Mock<IPlaceholderNameAndValueFinder> _mockPathPlaceholderFinder;
    private readonly Mock<IHeadersToHeaderTemplatesMatcher> _mockHeaderMatcher;
    private readonly Mock<IHeaderPlaceholderNameAndValueFinder> _mockHeaderPlaceholderFinder;
    private readonly Ocelot.DownstreamRouteFinder.Finder.DownstreamRouteFinder _finder;

    public DownstreamRouteFinderTests()
    {
        _mockUrlMatcher = new Mock<IUrlPathToUrlTemplateMatcher>();
        _mockPathPlaceholderFinder = new Mock<IPlaceholderNameAndValueFinder>();
        _mockHeaderMatcher = new Mock<IHeadersToHeaderTemplatesMatcher>();
        _mockHeaderPlaceholderFinder = new Mock<IHeaderPlaceholderNameAndValueFinder>();

        _finder = new Ocelot.DownstreamRouteFinder.Finder.DownstreamRouteFinder(
            _mockUrlMatcher.Object,
            _mockPathPlaceholderFinder.Object,
            _mockHeaderMatcher.Object,
            _mockHeaderPlaceholderFinder.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldCreateInstance()
    {
        // Arrange & Act
        var finder = new Ocelot.DownstreamRouteFinder.Finder.DownstreamRouteFinder(
            _mockUrlMatcher.Object,
            _mockPathPlaceholderFinder.Object,
            _mockHeaderMatcher.Object,
            _mockHeaderPlaceholderFinder.Object);

        // Assert
        finder.Should().NotBeNull();
    }

    #endregion

    #region Get - Basic Matching Tests

    [Fact]
    public void Get_WithNoRoutes_ShouldReturnError()
    {
        // Arrange
        var configuration = CreateConfiguration(Array.Empty<Route>());

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is UnableToFindDownstreamRouteError);
    }

    [Fact]
    public void Get_WithMatchingRoute_ShouldReturnOkResponse()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });

        _mockUrlMatcher
            .Setup(x => x.Match(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(true));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(true);

        _mockPathPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<PlaceholderNameAndValue>>(new List<PlaceholderNameAndValue>()));

        _mockHeaderPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(new List<PlaceholderNameAndValue>());

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
        result.Data.Route.Should().Be(route);
    }

    [Fact]
    public void Get_WithNonMatchingUrl_ShouldReturnError()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });

        _mockUrlMatcher
            .Setup(x => x.Match(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(false));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(true);

        // Act
        var result = _finder.Get("/api/other", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is UnableToFindDownstreamRouteError);
    }

    [Fact]
    public void Get_WithNonMatchingHeaders_ShouldReturnError()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });

        _mockUrlMatcher
            .Setup(x => x.Match(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(true));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(false);

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeTrue();
    }

    #endregion

    #region Get - HTTP Method Tests

    [Fact]
    public void Get_WithMatchingHttpMethod_ShouldReturnRoute()
    {
        // Arrange
        var route = CreateRoute("/api/test", "POST");
        var configuration = CreateConfiguration(new[] { route });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", "POST", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.Should().Be(route);
    }

    [Fact]
    public void Get_WithNonMatchingHttpMethod_ShouldReturnError()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });

        // Act
        var result = _finder.Get("/api/test", "", "POST", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WithEmptyHttpMethodList_ShouldMatchAnyMethod()
    {
        // Arrange
        var route = CreateRouteWithEmptyMethods("/api/test");
        var configuration = CreateConfiguration(new[] { route });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", "DELETE", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.Should().Be(route);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("GET")]
    [InlineData(" GET ")]
    public void Get_WithHttpMethodVariants_ShouldMatch(string httpMethod)
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", httpMethod, configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
    }

    #endregion

    #region Get - Host Matching Tests

    [Fact]
    public void Get_WithMatchingHost_ShouldReturnRoute()
    {
        // Arrange
        var route = CreateRouteWithHost("/api/test", "GET", "example.com");
        var configuration = CreateConfiguration(new[] { route });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "example.com", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.Should().Be(route);
    }

    [Fact]
    public void Get_WithNonMatchingHost_ShouldReturnError()
    {
        // Arrange
        var route = CreateRouteWithHost("/api/test", "GET", "example.com");
        var configuration = CreateConfiguration(new[] { route });

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "different.com", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WithEmptyRouteHost_ShouldMatchAnyHost()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET"); // No host specified
        var configuration = CreateConfiguration(new[] { route });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "anyhost.com", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.Should().Be(route);
    }

    [Fact]
    public void Get_WithMultipleRoutes_ShouldPreferRouteWithMatchingHost()
    {
        // Arrange
        var routeWithoutHost = CreateRoute("/api/test", "GET");
        var routeWithHost = CreateRouteWithHost("/api/test", "GET", "specific.com");
        var configuration = CreateConfiguration(new[] { routeWithoutHost, routeWithHost });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "specific.com", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.UpstreamHost.Should().Be("specific.com");
    }

    [Fact]
    public void Get_WithMultipleMatchingRoutes_WhenNoSpecificHost_ShouldFallbackToRouteWithoutHost()
    {
        // Arrange
        var routeWithoutHost = CreateRoute("/api/test", "GET");
        var routeWithHost = CreateRouteWithHost("/api/test", "GET", "specific.com");
        var configuration = CreateConfiguration(new[] { routeWithoutHost, routeWithHost });

        // Only the route without host should match (different host)
        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "other.com", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.UpstreamHost.Should().BeNullOrEmpty();
    }

    #endregion

    #region Get - Dynamic Route Tests

    [Fact]
    public void Get_WithDynamicRoute_ShouldSkipDynamicRoutes()
    {
        // Arrange
        var dynamicRoute = CreateDynamicRoute("/api/test", "GET");
        var staticRoute = CreateRoute("/api/static", "GET");
        var configuration = CreateConfiguration(new[] { dynamicRoute, staticRoute });

        _mockUrlMatcher
            .Setup(x => x.Match("/api/static", It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(true));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(true);

        _mockPathPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<PlaceholderNameAndValue>>(new List<PlaceholderNameAndValue>()));

        _mockHeaderPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(new List<PlaceholderNameAndValue>());

        // Act
        var result = _finder.Get("/api/static", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.IsDynamic.Should().BeFalse();
    }

    [Fact]
    public void Get_WithOnlyDynamicRoutes_ShouldReturnError()
    {
        // Arrange
        var dynamicRoute = CreateDynamicRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { dynamicRoute });

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is UnableToFindDownstreamRouteError);
    }

    #endregion

    #region Get - Priority Tests

    [Fact]
    public void Get_WithMultipleMatchingRoutes_ShouldOrderByPriority()
    {
        // Arrange
        var lowPriorityRoute = CreateRouteWithPriority("/api/{id}", "GET", 1);
        var highPriorityRoute = CreateRouteWithPriority("/api/test", "GET", 100);
        var configuration = CreateConfiguration(new[] { lowPriorityRoute, highPriorityRoute });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.UpstreamTemplatePattern.Priority.Should().Be(100);
    }

    #endregion

    #region Get - Placeholder Extraction Tests

    [Fact]
    public void Get_WithPlaceholders_ShouldExtractPlaceholderValues()
    {
        // Arrange
        var route = CreateRoute("/api/{id}", "GET");
        var configuration = CreateConfiguration(new[] { route });
        var expectedPlaceholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123")
        };

        _mockUrlMatcher
            .Setup(x => x.Match(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(true));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(true);

        _mockPathPlaceholderFinder
            .Setup(x => x.Find("/api/123", "", "/api/{id}"))
            .Returns(new OkResponse<List<PlaceholderNameAndValue>>(expectedPlaceholders));

        _mockHeaderPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(new List<PlaceholderNameAndValue>());

        // Act
        var result = _finder.Get("/api/123", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.TemplatePlaceholderNameAndValues.Should().HaveCount(1);
        result.Data.TemplatePlaceholderNameAndValues[0].Name.Should().Be("{id}");
        result.Data.TemplatePlaceholderNameAndValues[0].Value.Should().Be("123");
    }

    [Fact]
    public void Get_WithHeaderPlaceholders_ShouldExtractHeaderPlaceholderValues()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });
        var pathPlaceholders = new List<PlaceholderNameAndValue>();
        var headerPlaceholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{tenant}", "acme")
        };

        _mockUrlMatcher
            .Setup(x => x.Match(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(true));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(true);

        _mockPathPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<PlaceholderNameAndValue>>(pathPlaceholders));

        _mockHeaderPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(headerPlaceholders);

        // Act
        var result = _finder.Get("/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string> { { "X-Tenant", "acme" } });

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.TemplatePlaceholderNameAndValues.Should().ContainSingle(p => p.Name == "{tenant}" && p.Value == "acme");
    }

    [Fact]
    public void Get_WithBothPathAndHeaderPlaceholders_ShouldCombineThem()
    {
        // Arrange
        var route = CreateRoute("/api/{id}", "GET");
        var configuration = CreateConfiguration(new[] { route });
        var pathPlaceholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{id}", "123")
        };
        var headerPlaceholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{tenant}", "acme")
        };

        _mockUrlMatcher
            .Setup(x => x.Match(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(true));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(true);

        _mockPathPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<PlaceholderNameAndValue>>(pathPlaceholders));

        _mockHeaderPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(headerPlaceholders);

        // Act
        var result = _finder.Get("/api/123", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.TemplatePlaceholderNameAndValues.Should().HaveCount(2);
    }

    #endregion

    #region Get - Query String Tests

    [Fact]
    public void Get_WithQueryString_ShouldPassQueryStringToMatcher()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "?name=value", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        _mockUrlMatcher.Verify(x => x.Match("/api/test", "?name=value", It.IsAny<UpstreamPathTemplate>()), Times.Once);
    }

    [Fact]
    public void Get_WithQueryString_ShouldPassQueryStringToPlaceholderFinder()
    {
        // Arrange
        var route = CreateRoute("/api/test", "GET");
        var configuration = CreateConfiguration(new[] { route });

        SetupMatchingRoute();

        // Act
        var result = _finder.Get("/api/test", "?name=value", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        _mockPathPlaceholderFinder.Verify(x => x.Find("/api/test", "?name=value", "/api/test"), Times.Once);
    }

    #endregion

    #region Get - Error Response Tests

    [Fact]
    public void Get_WhenNoMatchFound_ShouldIncludePathInErrorMessage()
    {
        // Arrange
        var configuration = CreateConfiguration(Array.Empty<Route>());

        // Act
        var result = _finder.Get("/api/not-found", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeTrue();
        var error = result.Errors.First() as UnableToFindDownstreamRouteError;
        error.Should().NotBeNull();
        error.Message.Should().Contain("/api/not-found");
        error.Message.Should().Contain("GET");
    }

    #endregion

    #region Helper Methods

    private void SetupMatchingRoute()
    {
        _mockUrlMatcher
            .Setup(x => x.Match(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<UpstreamPathTemplate>()))
            .Returns(new UrlMatch(true));

        _mockHeaderMatcher
            .Setup(x => x.Match(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(true);

        _mockPathPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new OkResponse<List<PlaceholderNameAndValue>>(new List<PlaceholderNameAndValue>()));

        _mockHeaderPlaceholderFinder
            .Setup(x => x.Find(It.IsAny<IDictionary<string, string>>(), It.IsAny<IDictionary<string, UpstreamHeaderTemplate>>()))
            .Returns(new List<PlaceholderNameAndValue>());
    }

    private static IInternalConfiguration CreateConfiguration(Route[] routes)
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(routes);
        return mock.Object;
    }

    private static Route CreateRoute(string template, string httpMethod)
    {
        var upstreamPathTemplate = new UpstreamPathTemplate(template, 1, false, template);
        upstreamPathTemplate.Pattern = new Regex($"^{Regex.Escape(template)}$");

        return new Route
        {
            UpstreamTemplatePattern = upstreamPathTemplate,
            UpstreamHttpMethod = new HashSet<HttpMethod> { new HttpMethod(httpMethod) },
            UpstreamHeaderTemplates = new Dictionary<string, UpstreamHeaderTemplate>()
        };
    }

    private static Route CreateRouteWithEmptyMethods(string template)
    {
        var upstreamPathTemplate = new UpstreamPathTemplate(template, 1, false, template);
        upstreamPathTemplate.Pattern = new Regex($"^{Regex.Escape(template)}$");

        return new Route
        {
            UpstreamTemplatePattern = upstreamPathTemplate,
            UpstreamHttpMethod = new HashSet<HttpMethod>(),
            UpstreamHeaderTemplates = new Dictionary<string, UpstreamHeaderTemplate>()
        };
    }

    private static Route CreateRouteWithHost(string template, string httpMethod, string host)
    {
        var upstreamPathTemplate = new UpstreamPathTemplate(template, 1, false, template);
        upstreamPathTemplate.Pattern = new Regex($"^{Regex.Escape(template)}$");

        return new Route
        {
            UpstreamTemplatePattern = upstreamPathTemplate,
            UpstreamHttpMethod = new HashSet<HttpMethod> { new HttpMethod(httpMethod) },
            UpstreamHost = host,
            UpstreamHeaderTemplates = new Dictionary<string, UpstreamHeaderTemplate>()
        };
    }

    private static Route CreateRouteWithPriority(string template, string httpMethod, int priority)
    {
        var upstreamPathTemplate = new UpstreamPathTemplate(template, priority, false, template);
        upstreamPathTemplate.Pattern = new Regex($"^{Regex.Escape(template).Replace("\\{id\\}", "[^/]+")}$");

        return new Route
        {
            UpstreamTemplatePattern = upstreamPathTemplate,
            UpstreamHttpMethod = new HashSet<HttpMethod> { new HttpMethod(httpMethod) },
            UpstreamHeaderTemplates = new Dictionary<string, UpstreamHeaderTemplate>()
        };
    }

    private static Route CreateDynamicRoute(string template, string httpMethod)
    {
        var upstreamPathTemplate = new UpstreamPathTemplate(template, 1, false, template);
        upstreamPathTemplate.Pattern = new Regex($"^{Regex.Escape(template)}$");

        return new Route(isDynamic: true)
        {
            UpstreamTemplatePattern = upstreamPathTemplate,
            UpstreamHttpMethod = new HashSet<HttpMethod> { new HttpMethod(httpMethod) },
            UpstreamHeaderTemplates = new Dictionary<string, UpstreamHeaderTemplate>()
        };
    }

    #endregion
}
