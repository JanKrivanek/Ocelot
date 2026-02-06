using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.DownstreamRouteFinder;
using Ocelot.DownstreamRouteFinder.Finder;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Responses;
using Ocelot.Values;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.DownstreamRouteFinder.Finder;

/// <summary>
/// Tests for <see cref="DiscoveryDownstreamRouteFinder"/>.
/// </summary>
public class DiscoveryDownstreamRouteFinderTests
{
    private readonly Mock<IRouteKeyCreator> _mockRouteKeyCreator;
    private readonly Mock<IUpstreamHeaderTemplatePatternCreator> _mockHeaderTemplatePatternCreator;
    private readonly DiscoveryDownstreamRouteFinder _finder;

    public DiscoveryDownstreamRouteFinderTests()
    {
        _mockRouteKeyCreator = new Mock<IRouteKeyCreator>();
        _mockHeaderTemplatePatternCreator = new Mock<IUpstreamHeaderTemplatePatternCreator>();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("default-key");

        _mockHeaderTemplatePatternCreator
            .Setup(x => x.Create(It.IsAny<IDictionary<string, string>>(), It.IsAny<bool>()))
            .Returns(new Dictionary<string, UpstreamHeaderTemplate>());

        _finder = new DiscoveryDownstreamRouteFinder(
            _mockRouteKeyCreator.Object,
            _mockHeaderTemplatePatternCreator.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldCreateInstance()
    {
        // Arrange & Act
        var finder = new DiscoveryDownstreamRouteFinder(
            _mockRouteKeyCreator.Object,
            _mockHeaderTemplatePatternCreator.Object);

        // Assert
        finder.Should().NotBeNull();
    }

    #endregion

    #region Get - Basic Service Name Extraction Tests

    [Fact]
    public void Get_WithSimpleServiceName_ShouldExtractServiceName()
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(string.Empty, "myservice", It.IsAny<LoadBalancerOptions>()))
            .Returns("myservice-key");

        // Act
        var result = _finder.Get("/myservice/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute.Should().ContainSingle();
        result.Data.Route.DownstreamRoute[0].ServiceName.Should().Be("myservice");
    }

    [Fact]
    public void Get_WithServiceNameAndNamespace_ShouldExtractBoth()
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create("namespace", "myservice", It.IsAny<LoadBalancerOptions>()))
            .Returns("namespace-myservice-key");

        // Act
        var result = _finder.Get("/namespace.myservice/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].ServiceName.Should().Be("myservice");
        result.Data.Route.DownstreamRoute[0].ServiceNamespace.Should().Be("namespace");
    }

    [Theory]
    [InlineData("/myservice", "myservice", "")]
    [InlineData("/myservice/", "myservice", "")]
    [InlineData("/myservice/api", "myservice", "")]
    [InlineData("/ns.service", "service", "ns")]
    [InlineData("/ns.service/", "service", "ns")]
    [InlineData("/ns.service/api/test", "service", "ns")]
    public void Get_WithVariousUrlFormats_ShouldExtractServiceNameAndNamespace(
        string upstreamPath, string expectedService, string expectedNamespace)
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key");

        // Act
        var result = _finder.Get(upstreamPath, "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].ServiceName.Should().Be(expectedService);
        result.Data.Route.DownstreamRoute[0].ServiceNamespace.Should().Be(expectedNamespace);
    }

    #endregion

    #region Get - Downstream Path Extraction Tests

    [Theory]
    [InlineData("/myservice", "/")]
    [InlineData("/myservice/", "/")]
    [InlineData("/myservice/api", "/api")]
    [InlineData("/myservice/api/test", "/api/test")]
    [InlineData("/myservice/api/test/nested", "/api/test/nested")]
    public void Get_WithVariousUrlFormats_ShouldExtractCorrectDownstreamPath(
        string upstreamPath, string expectedDownstreamPath)
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key");

        // Act
        var result = _finder.Get(upstreamPath, "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].DownstreamPathTemplate.Value.Should().Be(expectedDownstreamPath);
    }

    #endregion

    #region Get - Caching Tests

    [Fact]
    public void Get_WithSameRequest_ShouldReturnCachedResult()
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("cached-key");

        // Act
        var result1 = _finder.Get("/myservice/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());
        var result2 = _finder.Get("/myservice/api/test", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result1.Should().BeSameAs(result2);
    }

    [Fact]
    public void Get_WithDifferentServices_ShouldNotUseCachedResult()
    {
        // Arrange
        var configuration = CreateConfiguration();
        var callCount = 0;

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns(() => $"key-{callCount++}");

        // Act
        var result1 = _finder.Get("/service1/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());
        var result2 = _finder.Get("/service2/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result1.Should().NotBeSameAs(result2);
    }

    #endregion

    #region Get - Configuration Options Tests

    [Fact]
    public void Get_ShouldUseConfigurationAuthenticationOptions()
    {
        // Arrange
        var authOptions = new AuthenticationOptions(new List<string> { "Bearer" }, Array.Empty<string>());
        var configuration = CreateConfigurationWithAuth(authOptions);

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-auth");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].AuthenticationOptions.Should().Be(authOptions);
    }

    [Fact]
    public void Get_ShouldUseConfigurationCacheOptions()
    {
        // Arrange
        var cacheOptions = new CacheOptions(300, "region", "header", false);
        var configuration = CreateConfigurationWithCache(cacheOptions);

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-cache");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].CacheOptions.Should().Be(cacheOptions);
    }

    [Fact]
    public void Get_ShouldUseConfigurationDownstreamScheme()
    {
        // Arrange
        var configuration = CreateConfigurationWithScheme("https");

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-scheme");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].DownstreamScheme.Should().Be("https");
    }

    [Fact]
    public void Get_ShouldUseConfigurationLoadBalancerOptions()
    {
        // Arrange
        var loadBalancerOptions = new LoadBalancerOptions("RoundRobin", "key", 60000);
        var configuration = CreateConfigurationWithLoadBalancer(loadBalancerOptions);

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), loadBalancerOptions))
            .Returns("key-lb");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].LoadBalancerOptions.Should().Be(loadBalancerOptions);
    }

    [Fact]
    public void Get_ShouldUseConfigurationTimeout()
    {
        // Arrange
        var configuration = CreateConfigurationWithTimeout(30000);

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-timeout");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].Timeout.Should().Be(30000);
    }

    [Fact]
    public void Get_ShouldUseConfigurationHttpVersion()
    {
        // Arrange
        var version = new Version(2, 0);
        var configuration = CreateConfigurationWithHttpVersion(version);

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-version");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].DownstreamHttpVersion.Should().Be(version);
    }

    #endregion

    #region Get - Dynamic Route Matching Tests

    [Fact]
    public void Get_WithMatchingDynamicRoute_ShouldUseDynamicRouteOptions()
    {
        // Arrange
        var dynamicRoute = CreateDynamicRoute("myservice", "mynamespace");
        var configuration = CreateConfigurationWithDynamicRoutes(new[] { dynamicRoute });

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("dynamic-key");

        // Act
        var result = _finder.Get("/mynamespace.myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].DownstreamScheme.Should().Be("https"); // From dynamic route
    }

    [Fact]
    public void Get_WithMatchingDynamicRouteServiceOnly_ShouldUseDynamicRouteOptions()
    {
        // Arrange
        var dynamicRoute = CreateDynamicRoute("myservice", string.Empty);
        var configuration = CreateConfigurationWithDynamicRoutes(new[] { dynamicRoute });

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("dynamic-key");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].DownstreamScheme.Should().Be("https"); // From dynamic route
    }

    [Fact]
    public void Get_WithNonMatchingDynamicRoute_ShouldUseGlobalConfiguration()
    {
        // Arrange
        var dynamicRoute = CreateDynamicRoute("otherservice", "");
        var configuration = CreateConfigurationWithDynamicRoutes(new[] { dynamicRoute });

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("global-key");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.DownstreamRoute[0].DownstreamScheme.Should().Be("http"); // From global config
    }

    #endregion

    #region Get - Route Properties Tests

    [Fact]
    public void Get_ShouldSetRouteAsDynamic()
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.IsDynamic.Should().BeTrue();
    }

    [Fact]
    public void Get_ShouldSetUpstreamHttpMethod()
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-method");

        // Act
        var result = _finder.Get("/myservice/api", "", "POST", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.UpstreamHttpMethod.Should().ContainSingle();
        result.Data.Route.UpstreamHttpMethod.First().Method.Should().Be("POST");
    }

    [Fact]
    public void Get_ShouldSetUpstreamHost()
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-host");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "api.example.com", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.UpstreamHost.Should().Be("api.example.com");
    }

    [Fact]
    public void Get_ShouldReturnEmptyPlaceholders()
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-placeholder");

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.TemplatePlaceholderNameAndValues.Should().BeEmpty();
    }

    [Theory]
    [InlineData(" GET ")]
    [InlineData("get")]
    [InlineData("GET")]
    public void Get_ShouldTrimHttpMethod(string httpMethod)
    {
        // Arrange
        var configuration = CreateConfiguration();

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-trim");

        // Act
        var result = _finder.Get("/myservice/api", "", httpMethod, configuration, "localhost", new Dictionary<string, string>());

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Route.UpstreamHttpMethod.First().Method.Should().Be(httpMethod.Trim()); // HttpMethod preserves case
    }

    #endregion

    #region Get - Header Template Tests

    [Fact]
    public void Get_ShouldCreateHeaderTemplates()
    {
        // Arrange
        var configuration = CreateConfiguration();
        var upstreamHeaders = new Dictionary<string, string>
        {
            { "X-Custom-Header", "value" }
        };
        var expectedTemplates = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Custom-Header", new UpstreamHeaderTemplate("value", "value") }
        };

        _mockRouteKeyCreator
            .Setup(x => x.Create(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<LoadBalancerOptions>()))
            .Returns("key-header");

        _mockHeaderTemplatePatternCreator
            .Setup(x => x.Create(upstreamHeaders, false))
            .Returns(expectedTemplates);

        // Act
        var result = _finder.Get("/myservice/api", "", "GET", configuration, "localhost", upstreamHeaders);

        // Assert
        result.IsError.Should().BeFalse();
        _mockHeaderTemplatePatternCreator.Verify(x => x.Create(upstreamHeaders, false), Times.Once);
    }

    #endregion

    #region Helper Methods

    private IInternalConfiguration CreateConfiguration()
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(Array.Empty<Route>());
        mock.Setup(x => x.LoadBalancerOptions).Returns(new LoadBalancerOptions("RoundRobin", "", 0));
        mock.Setup(x => x.DownstreamScheme).Returns("http");
        mock.Setup(x => x.DownstreamHttpVersion).Returns(new Version(1, 1));
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(new AuthenticationOptions(new List<string>(), Array.Empty<string>()));
        mock.Setup(x => x.CacheOptions).Returns(new CacheOptions(0, "", null, null));
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        return mock.Object;
    }

    private IInternalConfiguration CreateConfigurationWithAuth(AuthenticationOptions authOptions)
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(Array.Empty<Route>());
        mock.Setup(x => x.LoadBalancerOptions).Returns(new LoadBalancerOptions("RoundRobin", "", 0));
        mock.Setup(x => x.DownstreamScheme).Returns("http");
        mock.Setup(x => x.DownstreamHttpVersion).Returns(new Version(1, 1));
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(authOptions);
        mock.Setup(x => x.CacheOptions).Returns(new CacheOptions(0, "", null, null));
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        return mock.Object;
    }

    private IInternalConfiguration CreateConfigurationWithCache(CacheOptions cacheOptions)
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(Array.Empty<Route>());
        mock.Setup(x => x.LoadBalancerOptions).Returns(new LoadBalancerOptions("RoundRobin", "", 0));
        mock.Setup(x => x.DownstreamScheme).Returns("http");
        mock.Setup(x => x.DownstreamHttpVersion).Returns(new Version(1, 1));
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(new AuthenticationOptions(new List<string>(), Array.Empty<string>()));
        mock.Setup(x => x.CacheOptions).Returns(cacheOptions);
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        return mock.Object;
    }

    private IInternalConfiguration CreateConfigurationWithScheme(string scheme)
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(Array.Empty<Route>());
        mock.Setup(x => x.LoadBalancerOptions).Returns(new LoadBalancerOptions("RoundRobin", "", 0));
        mock.Setup(x => x.DownstreamScheme).Returns(scheme);
        mock.Setup(x => x.DownstreamHttpVersion).Returns(new Version(1, 1));
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(new AuthenticationOptions(new List<string>(), Array.Empty<string>()));
        mock.Setup(x => x.CacheOptions).Returns(new CacheOptions(0, "", null, null));
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        return mock.Object;
    }

    private IInternalConfiguration CreateConfigurationWithLoadBalancer(LoadBalancerOptions loadBalancerOptions)
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(Array.Empty<Route>());
        mock.Setup(x => x.LoadBalancerOptions).Returns(loadBalancerOptions);
        mock.Setup(x => x.DownstreamScheme).Returns("http");
        mock.Setup(x => x.DownstreamHttpVersion).Returns(new Version(1, 1));
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(new AuthenticationOptions(new List<string>(), Array.Empty<string>()));
        mock.Setup(x => x.CacheOptions).Returns(new CacheOptions(0, "", null, null));
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        return mock.Object;
    }

    private IInternalConfiguration CreateConfigurationWithTimeout(int timeout)
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(Array.Empty<Route>());
        mock.Setup(x => x.LoadBalancerOptions).Returns(new LoadBalancerOptions("RoundRobin", "", 0));
        mock.Setup(x => x.DownstreamScheme).Returns("http");
        mock.Setup(x => x.DownstreamHttpVersion).Returns(new Version(1, 1));
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(new AuthenticationOptions(new List<string>(), Array.Empty<string>()));
        mock.Setup(x => x.CacheOptions).Returns(new CacheOptions(0, "", null, null));
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        mock.Setup(x => x.Timeout).Returns(timeout);
        return mock.Object;
    }

    private IInternalConfiguration CreateConfigurationWithHttpVersion(Version version)
    {
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(Array.Empty<Route>());
        mock.Setup(x => x.LoadBalancerOptions).Returns(new LoadBalancerOptions("RoundRobin", "", 0));
        mock.Setup(x => x.DownstreamScheme).Returns("http");
        mock.Setup(x => x.DownstreamHttpVersion).Returns(version);
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(new AuthenticationOptions(new List<string>(), Array.Empty<string>()));
        mock.Setup(x => x.CacheOptions).Returns(new CacheOptions(0, "", null, null));
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        return mock.Object;
    }

    private IInternalConfiguration CreateConfigurationWithDynamicRoutes(DownstreamRoute[] dynamicRoutes)
    {
        var routes = dynamicRoutes.Select(dr => new Route(isDynamic: true, dr)).ToArray();
        var mock = new Mock<IInternalConfiguration>();
        mock.Setup(x => x.Routes).Returns(routes);
        mock.Setup(x => x.LoadBalancerOptions).Returns(new LoadBalancerOptions("RoundRobin", "", 0));
        mock.Setup(x => x.DownstreamScheme).Returns("http");
        mock.Setup(x => x.DownstreamHttpVersion).Returns(new Version(1, 1));
        mock.Setup(x => x.DownstreamHttpVersionPolicy).Returns(HttpVersionPolicy.RequestVersionOrLower);
        mock.Setup(x => x.AuthenticationOptions).Returns(new AuthenticationOptions(new List<string>(), Array.Empty<string>()));
        mock.Setup(x => x.CacheOptions).Returns(new CacheOptions(0, "", null, null));
        mock.Setup(x => x.HttpHandlerOptions).Returns(new HttpHandlerOptions());
        mock.Setup(x => x.QoSOptions).Returns(new QoSOptions());
        mock.Setup(x => x.RateLimitOptions).Returns(new RateLimitOptions(false));
        mock.Setup(x => x.MetadataOptions).Returns(new MetadataOptions());
        return mock.Object;
    }

    private DownstreamRoute CreateDynamicRoute(string serviceName, string serviceNamespace)
    {
        return new DownstreamRouteBuilder()
            .WithServiceName(serviceName)
            .WithServiceNamespace(serviceNamespace)
            .WithDownstreamScheme("https")
            .WithLoadBalancerKey($"{serviceName}-lb")
            .WithLoadBalancerOptions(new LoadBalancerOptions("RoundRobin", "", 0))
            .WithAuthenticationOptions(new AuthenticationOptions(new List<string>(), Array.Empty<string>()))
            .WithCacheOptions(new CacheOptions(0, "", null, null))
            .WithHttpHandlerOptions(new HttpHandlerOptions())
            .WithQosOptions(new QoSOptions())
            .WithRateLimitOptions(new RateLimitOptions(false))
            .WithMetadata(new MetadataOptions())
            .WithDownstreamHttpVersion(new Version(1, 1))
            .WithDownstreamHttpVersionPolicy(HttpVersionPolicy.RequestVersionOrLower)
            .Build();
    }

    #endregion
}
