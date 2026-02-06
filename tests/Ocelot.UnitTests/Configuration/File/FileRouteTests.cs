using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileRouteTests
{
    [Fact]
    public void Constructor_ShouldInitializeAddClaimsToRequest()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.AddClaimsToRequest.Should().NotBeNull();
        sut.AddClaimsToRequest.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeAddHeadersToRequest()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.AddHeadersToRequest.Should().NotBeNull();
        sut.AddHeadersToRequest.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeAddQueriesToRequest()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.AddQueriesToRequest.Should().NotBeNull();
        sut.AddQueriesToRequest.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeChangeDownstreamPathTemplate()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.ChangeDownstreamPathTemplate.Should().NotBeNull();
        sut.ChangeDownstreamPathTemplate.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeDelegatingHandlers()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.DelegatingHandlers.Should().NotBeNull();
        sut.DelegatingHandlers.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeDownstreamHeaderTransform()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.DownstreamHeaderTransform.Should().NotBeNull();
        sut.DownstreamHeaderTransform.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeDownstreamHostAndPorts()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.DownstreamHostAndPorts.Should().NotBeNull();
        sut.DownstreamHostAndPorts.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldSetPriorityToOne()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.Priority.Should().Be(1);
    }

    [Fact]
    public void Constructor_ShouldInitializeRouteClaimsRequirement()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.RouteClaimsRequirement.Should().NotBeNull();
        sut.RouteClaimsRequirement.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeSecurityOptions()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.SecurityOptions.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_ShouldInitializeUpstreamHeaderTemplates()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.UpstreamHeaderTemplates.Should().NotBeNull();
        sut.UpstreamHeaderTemplates.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeUpstreamHeaderTransform()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.UpstreamHeaderTransform.Should().NotBeNull();
        sut.UpstreamHeaderTransform.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldInitializeUpstreamHttpMethod()
    {
        // Act
        var sut = new FileRoute();

        // Assert
        sut.UpstreamHttpMethod.Should().NotBeNull();
        sut.UpstreamHttpMethod.Should().BeEmpty();
    }

    [Fact]
    public void CopyConstructor_ShouldPerformDeepCopy()
    {
        // Arrange
        var original = CreateFullyPopulatedFileRoute();

        // Act
        var copy = new FileRoute(original);

        // Assert
        copy.Should().NotBeSameAs(original);
        copy.AddClaimsToRequest.Should().NotBeSameAs(original.AddClaimsToRequest);
        copy.AddClaimsToRequest.Should().BeEquivalentTo(original.AddClaimsToRequest);
        copy.AddHeadersToRequest.Should().NotBeSameAs(original.AddHeadersToRequest);
        copy.AddQueriesToRequest.Should().NotBeSameAs(original.AddQueriesToRequest);
        copy.DownstreamHostAndPorts.Should().NotBeSameAs(original.DownstreamHostAndPorts);
        copy.DelegatingHandlers.Should().NotBeSameAs(original.DelegatingHandlers);
        copy.UpstreamHttpMethod.Should().NotBeSameAs(original.UpstreamHttpMethod);
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = CreateFullyPopulatedFileRoute();

        // Act
        var copy = new FileRoute(original);

        // Assert
        copy.UpstreamPathTemplate.Should().Be(original.UpstreamPathTemplate);
        copy.DownstreamPathTemplate.Should().Be(original.DownstreamPathTemplate);
        copy.DownstreamScheme.Should().Be(original.DownstreamScheme);
        copy.DownstreamHttpMethod.Should().Be(original.DownstreamHttpMethod);
        copy.DownstreamHttpVersion.Should().Be(original.DownstreamHttpVersion);
        copy.DownstreamHttpVersionPolicy.Should().Be(original.DownstreamHttpVersionPolicy);
        copy.Key.Should().Be(original.Key);
        copy.ServiceName.Should().Be(original.ServiceName);
        copy.ServiceNamespace.Should().Be(original.ServiceNamespace);
        copy.Priority.Should().Be(original.Priority);
        copy.RouteIsCaseSensitive.Should().Be(original.RouteIsCaseSensitive);
        copy.RequestIdKey.Should().Be(original.RequestIdKey);
        copy.UpstreamHost.Should().Be(original.UpstreamHost);
        copy.DangerousAcceptAnyServerCertificateValidator.Should().Be(original.DangerousAcceptAnyServerCertificateValidator);
        copy.Timeout.Should().Be(original.Timeout);
    }

    [Fact]
    public void CopyConstructor_ShouldDeepCopyDownstreamHostAndPorts()
    {
        // Arrange - Use fully populated route to avoid null reference issues in DeepCopy
        var original = CreateFullyPopulatedFileRoute();
        original.DownstreamHostAndPorts.Clear();
        original.DownstreamHostAndPorts.Add(new FileHostAndPort("localhost", 5000));

        // Act
        var copy = new FileRoute(original);

        // Assert
        copy.DownstreamHostAndPorts.Should().HaveCount(1);
        copy.DownstreamHostAndPorts[0].Should().NotBeSameAs(original.DownstreamHostAndPorts[0]);
        copy.DownstreamHostAndPorts[0].Host.Should().Be("localhost");
        copy.DownstreamHostAndPorts[0].Port.Should().Be(5000);
    }

    [Fact]
    public void Clone_ShouldReturnNewInstance()
    {
        // Arrange
        var original = CreateFullyPopulatedFileRoute();

        // Act
        var clone = original.Clone() as FileRoute;

        // Assert
        clone.Should().NotBeSameAs(original);
        clone.Should().NotBeNull();
    }

    [Fact]
    public void Clone_ShouldDeepCopyCollections()
    {
        // Arrange
        var original = CreateFullyPopulatedFileRoute();

        // Act
        var clone = original.Clone() as FileRoute;

        // Assert
        clone.AddClaimsToRequest.Should().NotBeSameAs(original.AddClaimsToRequest);
        clone.AddHeadersToRequest.Should().NotBeSameAs(original.AddHeadersToRequest);
        clone.DownstreamHostAndPorts.Should().NotBeSameAs(original.DownstreamHostAndPorts);
    }

    [Fact]
    public void Clone_ShouldDeepCopyNestedOptions()
    {
        // Arrange - Use fully populated route to avoid null reference issues in DeepCopy
        var original = CreateFullyPopulatedFileRoute();
        original.AuthenticationOptions = new FileAuthenticationOptions("Bearer");
        original.CacheOptions = new FileCacheOptions(60);
        original.SecurityOptions = new FileSecurityOptions("192.168.1.1");

        // Act
        var clone = original.Clone() as FileRoute;

        // Assert
        clone.AuthenticationOptions.Should().NotBeSameAs(original.AuthenticationOptions);
        clone.CacheOptions.Should().NotBeSameAs(original.CacheOptions);
        clone.SecurityOptions.Should().NotBeSameAs(original.SecurityOptions);
    }

    [Fact]
    public void ToString_ShouldReturnKey_WhenKeyIsSet()
    {
        // Arrange
        var sut = new FileRoute { Key = "test-key" };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be("test-key");
    }

    [Fact]
    public void ToString_ShouldReturnUpstreamPathTemplate_WhenKeyIsNotSetAndUpstreamPathExists()
    {
        // Arrange
        var sut = new FileRoute { UpstreamPathTemplate = "/api/test" };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be("/api/test");
    }

    [Fact]
    public void ToString_ShouldReturnDownstreamPathTemplate_WhenKeyAndUpstreamPathNotSet()
    {
        // Arrange
        var sut = new FileRoute { DownstreamPathTemplate = "/downstream/test" };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be("/downstream/test");
    }

    [Fact]
    public void ToString_ShouldReturnQuestionMark_WhenNoPathsSet()
    {
        // Arrange
        var sut = new FileRoute();

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be("?");
    }

    [Fact]
    public void ToString_ShouldIncludeServiceInfo_WhenServiceNameIsSet()
    {
        // Arrange
        var sut = new FileRoute
        {
            ServiceName = "MyService",
            ServiceNamespace = "MyNamespace",
            UpstreamPathTemplate = "/api/test"
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Be("MyNamespace:MyService:/api/test");
    }

    [Fact]
    public void DangerousAcceptAnyServerCertificateValidator_ShouldDefaultToFalse()
    {
        // Arrange & Act
        var sut = new FileRoute();

        // Assert
        sut.DangerousAcceptAnyServerCertificateValidator.Should().BeFalse();
    }

    [Fact]
    public void RouteIsCaseSensitive_ShouldDefaultToFalse()
    {
        // Arrange & Act
        var sut = new FileRoute();

        // Assert
        sut.RouteIsCaseSensitive.Should().BeFalse();
    }

    [Fact]
    public void Properties_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileRoute();

        // Act
        sut.UpstreamPathTemplate = "/upstream";
        sut.DownstreamPathTemplate = "/downstream";
        sut.DownstreamScheme = "https";
        sut.DownstreamHttpMethod = "POST";
        sut.DownstreamHttpVersion = "2.0";
        sut.DownstreamHttpVersionPolicy = "RequestVersionOrHigher";
        sut.Key = "route-key";
        sut.ServiceName = "service";
        sut.ServiceNamespace = "namespace";
        sut.Priority = 5;
        sut.RouteIsCaseSensitive = true;
        sut.DangerousAcceptAnyServerCertificateValidator = true;
        sut.RequestIdKey = "X-Request-Id";
        sut.UpstreamHost = "example.com";
        sut.Timeout = 30;

        // Assert
        sut.UpstreamPathTemplate.Should().Be("/upstream");
        sut.DownstreamPathTemplate.Should().Be("/downstream");
        sut.DownstreamScheme.Should().Be("https");
        sut.DownstreamHttpMethod.Should().Be("POST");
        sut.DownstreamHttpVersion.Should().Be("2.0");
        sut.DownstreamHttpVersionPolicy.Should().Be("RequestVersionOrHigher");
        sut.Key.Should().Be("route-key");
        sut.ServiceName.Should().Be("service");
        sut.ServiceNamespace.Should().Be("namespace");
        sut.Priority.Should().Be(5);
        sut.RouteIsCaseSensitive.Should().BeTrue();
        sut.DangerousAcceptAnyServerCertificateValidator.Should().BeTrue();
        sut.RequestIdKey.Should().Be("X-Request-Id");
        sut.UpstreamHost.Should().Be("example.com");
        sut.Timeout.Should().Be(30);
    }

    [Fact]
    public void DeepCopy_ShouldCopyNullAuthenticationOptions()
    {
        // Arrange - Use fully populated route to avoid null reference issues
        var original = CreateFullyPopulatedFileRoute();
        original.AuthenticationOptions = null;

        // Act
        var copy = new FileRoute(original);

        // Assert
        copy.AuthenticationOptions.Should().BeNull();
    }

    [Fact]
    public void DeepCopy_ShouldCopyNonNullAuthenticationOptions()
    {
        // Arrange - Use fully populated route to avoid null reference issues
        var original = CreateFullyPopulatedFileRoute();
        original.AuthenticationOptions = new FileAuthenticationOptions("Bearer");

        // Act
        var copy = new FileRoute(original);

        // Assert
        copy.AuthenticationOptions.Should().NotBeNull();
        copy.AuthenticationOptions.Should().NotBeSameAs(original.AuthenticationOptions);
    }

    [Fact]
    public void IRouteUpstream_ShouldHaveCorrectPropertyImplementation()
    {
        // Arrange
        IRouteUpstream sut = new FileRoute
        {
            UpstreamHeaderTemplates = new Dictionary<string, string> { { "header", "value" } },
            UpstreamPathTemplate = "/path",
            UpstreamHttpMethod = new HashSet<string> { "GET" },
            RouteIsCaseSensitive = true,
            Priority = 10
        };

        // Assert
        sut.UpstreamHeaderTemplates.Should().ContainKey("header");
        sut.UpstreamPathTemplate.Should().Be("/path");
        sut.UpstreamHttpMethod.Should().Contain("GET");
        sut.RouteIsCaseSensitive.Should().BeTrue();
        sut.Priority.Should().Be(10);
    }

    [Fact]
    public void IRouteGrouping_ShouldHaveCorrectKeyProperty()
    {
        // Arrange
        IRouteGrouping sut = new FileRoute { Key = "route-key" };

        // Assert
        sut.Key.Should().Be("route-key");
    }

    [Fact]
    public void IRouteRateLimiting_ShouldHaveCorrectRateLimitOptionsProperty()
    {
        // Arrange
        var rateLimitOptions = new FileRateLimitByHeaderRule { Limit = 100 };
        IRouteRateLimiting sut = new FileRoute { RateLimitOptions = rateLimitOptions };

        // Assert
        sut.RateLimitOptions.Should().NotBeNull();
        sut.RateLimitOptions.Limit.Should().Be(100);
    }

    private static FileRoute CreateFullyPopulatedFileRoute()
    {
#pragma warning disable CS0618 // Obsolete FileCacheOptions property
        return new FileRoute
        {
            AddClaimsToRequest = new Dictionary<string, string> { { "claim1", "value1" } },
            AddHeadersToRequest = new Dictionary<string, string> { { "header1", "value1" } },
            AddQueriesToRequest = new Dictionary<string, string> { { "query1", "value1" } },
            ChangeDownstreamPathTemplate = new Dictionary<string, string> { { "path1", "value1" } },
            DelegatingHandlers = new List<string> { "handler1" },
            DownstreamHeaderTransform = new Dictionary<string, string> { { "dheader", "dvalue" } },
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort("localhost", 5000)
            },
            DownstreamHttpMethod = "GET",
            DownstreamPathTemplate = "/downstream",
            DownstreamScheme = "https",
            DownstreamHttpVersion = "2.0",
            DownstreamHttpVersionPolicy = "RequestVersionOrHigher",
            Key = "test-key",
            Priority = 5,
            RequestIdKey = "X-Request-Id",
            RouteClaimsRequirement = new Dictionary<string, string> { { "role", "admin" } },
            RouteIsCaseSensitive = true,
            SecurityOptions = new FileSecurityOptions(),
            UpstreamHeaderTemplates = new Dictionary<string, string> { { "uheader", "uvalue" } },
            UpstreamHeaderTransform = new Dictionary<string, string> { { "transform", "value" } },
            UpstreamHost = "example.com",
            UpstreamHttpMethod = new HashSet<string> { "GET", "POST" },
            UpstreamPathTemplate = "/upstream",
            ServiceName = "TestService",
            ServiceNamespace = "TestNamespace",
            DangerousAcceptAnyServerCertificateValidator = true,
            Timeout = 30,
            AuthenticationOptions = new FileAuthenticationOptions("Bearer"),
            CacheOptions = new FileCacheOptions(60),
            FileCacheOptions = new FileCacheOptions(60), // Required for DeepCopy
            HttpHandlerOptions = new FileHttpHandlerOptions(),
            LoadBalancerOptions = new FileLoadBalancerOptions("RoundRobin"),
            Metadata = new Dictionary<string, string> { { "meta1", "value1" } }, // Required for DeepCopy
            QoSOptions = new FileQoSOptions(),
            RateLimitOptions = new FileRateLimitByHeaderRule()
        };
#pragma warning restore CS0618
    }
}
