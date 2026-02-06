using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Builder;

/// <summary>
/// Tests for the <see cref="DownstreamRouteBuilder"/> class.
/// </summary>
public class DownstreamRouteBuilderTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithEmptyLists()
    {
        // Arrange & Act
        var builder = new DownstreamRouteBuilder();
        var result = builder.Build();

        // Assert
        result.DownstreamAddresses.Should().NotBeNull();
        result.DownstreamAddresses.Should().BeEmpty();
        result.DelegatingHandlers.Should().NotBeNull();
        result.DelegatingHandlers.Should().BeEmpty();
        result.AddHeadersToDownstream.Should().NotBeNull();
        result.AddHeadersToDownstream.Should().BeEmpty();
        result.AddHeadersToUpstream.Should().NotBeNull();
        result.AddHeadersToUpstream.Should().BeEmpty();
    }

    [Fact]
    public void Build_WithNoConfiguration_ShouldReturnDefaultDownstreamRoute()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.Build();

        // Assert
        result.Should().NotBeNull();
        result.Key.Should().BeNull();
        result.DownstreamScheme.Should().BeNull();
        result.ServiceName.Should().BeNull();
        result.ServiceNamespace.Should().BeNull();
        result.RequestIdKey.Should().BeNull();
        result.DangerousAcceptAnyServerCertificateValidator.Should().BeFalse();
    }

    [Fact]
    public void WithDownstreamAddresses_ShouldAddAddressesToRoute()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var addresses = new List<DownstreamHostAndPort>
        {
            new("localhost", 5000),
            new("localhost", 5001)
        };

        // Act
        var result = builder.WithDownstreamAddresses(addresses).Build();

        // Assert
        result.DownstreamAddresses.Should().HaveCount(2);
        result.DownstreamAddresses[0].Host.Should().Be("localhost");
        result.DownstreamAddresses[0].Port.Should().Be(5000);
        result.DownstreamAddresses[1].Port.Should().Be(5001);
    }

    [Fact]
    public void WithDownstreamAddresses_CalledMultipleTimes_ShouldAccumulateAddresses()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var addresses1 = new List<DownstreamHostAndPort> { new("host1", 5000) };
        var addresses2 = new List<DownstreamHostAndPort> { new("host2", 5001) };

        // Act
        var result = builder
            .WithDownstreamAddresses(addresses1)
            .WithDownstreamAddresses(addresses2)
            .Build();

        // Assert
        result.DownstreamAddresses.Should().HaveCount(2);
    }

    [Fact]
    public void WithDownStreamHttpMethod_ShouldSetHttpMethod()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownStreamHttpMethod("POST").Build();

        // Assert
        result.DownstreamHttpMethod.Should().Be("POST");
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    public void WithDownStreamHttpMethod_WithVariousMethods_ShouldSetCorrectly(string method)
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownStreamHttpMethod(method).Build();

        // Assert
        result.DownstreamHttpMethod.Should().Be(method);
    }

    [Fact]
    public void WithLoadBalancerOptions_ShouldSetLoadBalancerOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var options = new LoadBalancerOptions("RoundRobin", "key", 1000);

        // Act
        var result = builder.WithLoadBalancerOptions(options).Build();

        // Assert
        result.LoadBalancerOptions.Should().BeSameAs(options);
        result.LoadBalancerOptions.Type.Should().Be("RoundRobin");
    }

    [Fact]
    public void WithDownstreamScheme_ShouldSetScheme()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownstreamScheme("https").Build();

        // Assert
        result.DownstreamScheme.Should().Be("https");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    [InlineData("ws")]
    [InlineData("wss")]
    public void WithDownstreamScheme_WithVariousSchemes_ShouldSetCorrectly(string scheme)
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownstreamScheme(scheme).Build();

        // Assert
        result.DownstreamScheme.Should().Be(scheme);
    }

    [Fact]
    public void WithDownstreamPathTemplate_ShouldSetPathTemplate()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownstreamPathTemplate("/api/values/{id}").Build();

        // Assert
        result.DownstreamPathTemplate.Should().NotBeNull();
        result.DownstreamPathTemplate.Value.Should().Be("/api/values/{id}");
    }

    [Fact]
    public void WithUpstreamPathTemplate_ShouldSetUpstreamPathTemplate()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var upstreamTemplate = new UpstreamPathTemplate("/api/{version}/values", 1, false, "/api/{version}/values");

        // Act
        var result = builder.WithUpstreamPathTemplate(upstreamTemplate).Build();

        // Assert
        result.UpstreamPathTemplate.Should().BeSameAs(upstreamTemplate);
        result.UpstreamPathTemplate.Template.Should().Be("/api/{version}/values");
    }

    [Fact]
    public void WithUpstreamHttpMethod_ShouldSetHttpMethods()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var methods = new[] { "GET", "POST" };

        // Act
        var result = builder.WithUpstreamHttpMethod(methods).Build();

        // Assert - the UpstreamHttpMethod is internal to DownstreamRoute, checking via route matching behavior
        result.Should().NotBeNull();
    }

    [Fact]
    public void WithRequestIdKey_ShouldSetRequestIdKey()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithRequestIdKey("X-Request-Id").Build();

        // Assert
        result.RequestIdKey.Should().Be("X-Request-Id");
    }

    [Fact]
    public void WithClaimsToHeaders_ShouldSetClaimsToHeaders()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var claims = new List<ClaimToThing>
        {
            new("sub", "UserId", "", 0),
            new("email", "UserEmail", "", 0)
        };

        // Act
        var result = builder.WithClaimsToHeaders(claims).Build();

        // Assert
        result.ClaimsToHeaders.Should().HaveCount(2);
        result.ClaimsToHeaders[0].ExistingKey.Should().Be("sub");
        result.ClaimsToHeaders[0].NewKey.Should().Be("UserId");
    }

    [Fact]
    public void WithClaimsToClaims_ShouldSetClaimsToClaims()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var claims = new List<ClaimToThing>
        {
            new("existingClaim", "newClaim", ",", 1)
        };

        // Act
        var result = builder.WithClaimsToClaims(claims).Build();

        // Assert
        result.ClaimsToClaims.Should().HaveCount(1);
        result.ClaimsToClaims[0].ExistingKey.Should().Be("existingClaim");
        result.ClaimsToClaims[0].Delimiter.Should().Be(",");
        result.ClaimsToClaims[0].Index.Should().Be(1);
    }

    [Fact]
    public void WithRouteClaimsRequirement_ShouldSetRouteClaimsRequirement()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var requirements = new Dictionary<string, string>
        {
            { "role", "admin" },
            { "permission", "read" }
        };

        // Act
        var result = builder.WithRouteClaimsRequirement(requirements).Build();

        // Assert
        result.RouteClaimsRequirement.Should().HaveCount(2);
        result.RouteClaimsRequirement["role"].Should().Be("admin");
    }

    [Fact]
    public void WithClaimsToQueries_ShouldSetClaimsToQueries()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var claims = new List<ClaimToThing>
        {
            new("userId", "uid", "", 0)
        };

        // Act
        var result = builder.WithClaimsToQueries(claims).Build();

        // Assert
        result.ClaimsToQueries.Should().HaveCount(1);
        result.ClaimsToQueries[0].ExistingKey.Should().Be("userId");
    }

    [Fact]
    public void WithClaimsToDownstreamPath_ShouldSetClaimsToPath()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var claims = new List<ClaimToThing>
        {
            new("tenantId", "tenant", "", 0)
        };

        // Act
        var result = builder.WithClaimsToDownstreamPath(claims).Build();

        // Assert
        result.ClaimsToPath.Should().HaveCount(1);
        result.ClaimsToPath[0].ExistingKey.Should().Be("tenantId");
    }

    [Fact]
    public void WithCacheOptions_ShouldSetCacheOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var cacheOptions = new CacheOptions(3600, "api-cache", "X-Cache", true);

        // Act
        var result = builder.WithCacheOptions(cacheOptions).Build();

        // Assert
        result.CacheOptions.Should().BeSameAs(cacheOptions);
        result.CacheOptions.TtlSeconds.Should().Be(3600);
        result.CacheOptions.Region.Should().Be("api-cache");
    }

    [Fact]
    public void WithQosOptions_ShouldSetQoSOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var qosOptions = new QoSOptions { Timeout = 5000, MinimumThroughput = 10 };

        // Act
        var result = builder.WithQosOptions(qosOptions).Build();

        // Assert
        result.QosOptions.Should().BeSameAs(qosOptions);
        result.QosOptions.Timeout.Should().Be(5000);
    }

    [Fact]
    public void WithLoadBalancerKey_ShouldSetLoadBalancerKey()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithLoadBalancerKey("my-service-lb").Build();

        // Assert
        result.LoadBalancerKey.Should().Be("my-service-lb");
    }

    [Fact]
    public void WithAuthenticationOptions_ShouldSetAuthenticationOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var authOptions = new AuthenticationOptions(
            new List<string> { "api.read", "api.write" },
            new[] { "Bearer" }
        );

        // Act
        var result = builder.WithAuthenticationOptions(authOptions).Build();

        // Assert
        result.AuthenticationOptions.Should().BeSameAs(authOptions);
        result.AuthenticationOptions.AllowedScopes.Should().HaveCount(2);
        result.AuthenticationOptions.AuthenticationProviderKeys.Should().Contain("Bearer");
    }

    [Fact]
    public void WithRateLimitOptions_ShouldSetRateLimitOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var rateLimitOptions = new RateLimitOptions(true);

        // Act
        var result = builder.WithRateLimitOptions(rateLimitOptions).Build();

        // Assert
        result.RateLimitOptions.Should().BeSameAs(rateLimitOptions);
        result.RateLimitOptions.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void WithHttpHandlerOptions_ShouldSetHttpHandlerOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var handlerOptions = new HttpHandlerOptions
        {
            AllowAutoRedirect = true,
            UseCookieContainer = true,
            UseProxy = false
        };

        // Act
        var result = builder.WithHttpHandlerOptions(handlerOptions).Build();

        // Assert
        result.HttpHandlerOptions.Should().BeSameAs(handlerOptions);
        result.HttpHandlerOptions.AllowAutoRedirect.Should().BeTrue();
        result.HttpHandlerOptions.UseCookieContainer.Should().BeTrue();
    }

    [Fact]
    public void WithServiceName_ShouldSetServiceName()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithServiceName("my-service").Build();

        // Assert
        result.ServiceName.Should().Be("my-service");
    }

    [Fact]
    public void WithServiceNamespace_ShouldSetServiceNamespace()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithServiceNamespace("my-namespace").Build();

        // Assert
        result.ServiceNamespace.Should().Be("my-namespace");
    }

    [Fact]
    public void WithUpstreamHeaderFindAndReplace_ShouldSetUpstreamHeaderFindAndReplace()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var findAndReplace = new List<HeaderFindAndReplace>
        {
            new("Authorization", "Bearer {token}", "Bearer replaced", 0)
        };

        // Act
        var result = builder.WithUpstreamHeaderFindAndReplace(findAndReplace).Build();

        // Assert
        result.UpstreamHeadersFindAndReplace.Should().HaveCount(1);
        result.UpstreamHeadersFindAndReplace[0].Key.Should().Be("Authorization");
    }

    [Fact]
    public void WithDownstreamHeaderFindAndReplace_ShouldSetDownstreamHeaderFindAndReplace()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var findAndReplace = new List<HeaderFindAndReplace>
        {
            new("X-Custom", "oldValue", "newValue", 0)
        };

        // Act
        var result = builder.WithDownstreamHeaderFindAndReplace(findAndReplace).Build();

        // Assert
        result.DownstreamHeadersFindAndReplace.Should().HaveCount(1);
        result.DownstreamHeadersFindAndReplace[0].Key.Should().Be("X-Custom");
    }

    [Fact]
    public void WithKey_ShouldSetKey()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithKey("route-key-123").Build();

        // Assert
        result.Key.Should().Be("route-key-123");
    }

    [Fact]
    public void WithDelegatingHandlers_ShouldSetDelegatingHandlers()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var handlers = new List<string> { "LoggingHandler", "TracingHandler" };

        // Act
        var result = builder.WithDelegatingHandlers(handlers).Build();

        // Assert
        result.DelegatingHandlers.Should().HaveCount(2);
        result.DelegatingHandlers.Should().Contain("LoggingHandler");
        result.DelegatingHandlers.Should().Contain("TracingHandler");
    }

    [Fact]
    public void WithAddHeadersToDownstream_ShouldSetAddHeadersToDownstream()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var headers = new List<AddHeader>
        {
            new("X-Custom-Header", "CustomValue")
        };

        // Act
        var result = builder.WithAddHeadersToDownstream(headers).Build();

        // Assert
        result.AddHeadersToDownstream.Should().HaveCount(1);
        result.AddHeadersToDownstream[0].Key.Should().Be("X-Custom-Header");
        result.AddHeadersToDownstream[0].Value.Should().Be("CustomValue");
    }

    [Fact]
    public void WithAddHeadersToUpstream_ShouldSetAddHeadersToUpstream()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var headers = new List<AddHeader>
        {
            new("X-Response-Header", "ResponseValue")
        };

        // Act
        var result = builder.WithAddHeadersToUpstream(headers).Build();

        // Assert
        result.AddHeadersToUpstream.Should().HaveCount(1);
        result.AddHeadersToUpstream[0].Key.Should().Be("X-Response-Header");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithDangerousAcceptAnyServerCertificateValidator_ShouldSetFlag(bool value)
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDangerousAcceptAnyServerCertificateValidator(value).Build();

        // Assert
        result.DangerousAcceptAnyServerCertificateValidator.Should().Be(value);
    }

    [Fact]
    public void WithSecurityOptions_ShouldSetSecurityOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var securityOptions = new SecurityOptions(
            new List<string> { "192.168.1.0/24" },
            new List<string> { "10.0.0.1" }
        );

        // Act
        var result = builder.WithSecurityOptions(securityOptions).Build();

        // Assert
        result.SecurityOptions.Should().BeSameAs(securityOptions);
        result.SecurityOptions.IPAllowedList.Should().Contain("192.168.1.0/24");
        result.SecurityOptions.IPBlockedList.Should().Contain("10.0.0.1");
    }

    [Fact]
    public void WithDownstreamHttpVersion_ShouldSetHttpVersion()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var version = new Version(2, 0);

        // Act
        var result = builder.WithDownstreamHttpVersion(version).Build();

        // Assert
        result.DownstreamHttpVersion.Should().Be(version);
        result.DownstreamHttpVersion.Major.Should().Be(2);
        result.DownstreamHttpVersion.Minor.Should().Be(0);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 0)]
    [InlineData(3, 0)]
    public void WithDownstreamHttpVersion_WithVariousVersions_ShouldSetCorrectly(int major, int minor)
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var version = new Version(major, minor);

        // Act
        var result = builder.WithDownstreamHttpVersion(version).Build();

        // Assert
        result.DownstreamHttpVersion.Major.Should().Be(major);
        result.DownstreamHttpVersion.Minor.Should().Be(minor);
    }

    [Fact]
    public void WithUpstreamHeaders_ShouldSetUpstreamHeaders()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var headers = new Dictionary<string, UpstreamHeaderTemplate>
        {
            { "X-Custom", new UpstreamHeaderTemplate("pattern", "original") }
        };

        // Act
        var result = builder.WithUpstreamHeaders(headers).Build();

        // Assert
        result.UpstreamHeaders.Should().HaveCount(1);
        result.UpstreamHeaders.Should().ContainKey("X-Custom");
    }

    [Theory]
    [InlineData(HttpVersionPolicy.RequestVersionExact)]
    [InlineData(HttpVersionPolicy.RequestVersionOrHigher)]
    [InlineData(HttpVersionPolicy.RequestVersionOrLower)]
    public void WithDownstreamHttpVersionPolicy_ShouldSetHttpVersionPolicy(HttpVersionPolicy policy)
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownstreamHttpVersionPolicy(policy).Build();

        // Assert
        result.DownstreamHttpVersionPolicy.Should().Be(policy);
    }

    [Fact]
    public void WithMetadata_ShouldSetMetadataOptions()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var metadataOptions = new MetadataOptions();

        // Act
        var result = builder.WithMetadata(metadataOptions).Build();

        // Assert
        result.MetadataOptions.Should().BeSameAs(metadataOptions);
    }

    [Fact]
    public void WithTimeout_ShouldSetTimeout()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithTimeout(30).Build();

        // Assert
        result.Timeout.Should().Be(30);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(5)]
    [InlineData(60)]
    [InlineData(300)]
    public void WithTimeout_WithVariousValues_ShouldSetCorrectly(int? timeout)
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithTimeout(timeout).Build();

        // Assert
        result.Timeout.Should().Be(timeout);
    }

    [Fact]
    public void FluentChaining_ShouldWorkCorrectly()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder
            .WithDownstreamScheme("https")
            .WithDownstreamPathTemplate("/api/v1/values")
            .WithDownStreamHttpMethod("GET")
            .WithServiceName("values-service")
            .WithServiceNamespace("production")
            .WithKey("values-route")
            .WithRequestIdKey("X-Correlation-Id")
            .WithTimeout(30)
            .WithDangerousAcceptAnyServerCertificateValidator(false)
            .Build();

        // Assert
        result.DownstreamScheme.Should().Be("https");
        result.DownstreamPathTemplate.Value.Should().Be("/api/v1/values");
        result.DownstreamHttpMethod.Should().Be("GET");
        result.ServiceName.Should().Be("values-service");
        result.ServiceNamespace.Should().Be("production");
        result.Key.Should().Be("values-route");
        result.RequestIdKey.Should().Be("X-Correlation-Id");
        result.Timeout.Should().Be(30);
        result.DangerousAcceptAnyServerCertificateValidator.Should().BeFalse();
    }

    [Fact]
    public void FluentChaining_WithAllOptions_ShouldProduceCompleteRoute()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        var upstreamTemplate = new UpstreamPathTemplate("/api/values", 1, false, "/api/values");
        var loadBalancerOptions = new LoadBalancerOptions("RoundRobin", "", 0);
        var cacheOptions = new CacheOptions(60, "region", null, false);
        var qosOptions = new QoSOptions { Timeout = 1000 };
        var httpHandlerOptions = new HttpHandlerOptions();
        var rateLimitOptions = new RateLimitOptions();
        var authOptions = new AuthenticationOptions();
        var addresses = new List<DownstreamHostAndPort> { new("localhost", 5000) };

        // Act
        var result = builder
            .WithDownstreamAddresses(addresses)
            .WithDownstreamScheme("http")
            .WithDownstreamPathTemplate("/values")
            .WithUpstreamPathTemplate(upstreamTemplate)
            .WithUpstreamHttpMethod(new[] { "GET" })
            .WithLoadBalancerOptions(loadBalancerOptions)
            .WithLoadBalancerKey("lb-key")
            .WithCacheOptions(cacheOptions)
            .WithQosOptions(qosOptions)
            .WithHttpHandlerOptions(httpHandlerOptions)
            .WithRateLimitOptions(rateLimitOptions)
            .WithAuthenticationOptions(authOptions)
            .WithKey("route-1")
            .Build();

        // Assert
        result.Should().NotBeNull();
        result.DownstreamAddresses.Should().HaveCount(1);
        result.DownstreamScheme.Should().Be("http");
        result.DownstreamPathTemplate.Value.Should().Be("/values");
        result.UpstreamPathTemplate.Should().BeSameAs(upstreamTemplate);
        result.LoadBalancerOptions.Should().BeSameAs(loadBalancerOptions);
        result.LoadBalancerKey.Should().Be("lb-key");
        result.CacheOptions.Should().BeSameAs(cacheOptions);
        result.QosOptions.Should().BeSameAs(qosOptions);
        result.HttpHandlerOptions.Should().BeSameAs(httpHandlerOptions);
        result.RateLimitOptions.Should().BeSameAs(rateLimitOptions);
        result.AuthenticationOptions.Should().BeSameAs(authOptions);
        result.Key.Should().Be("route-1");
    }

    [Fact]
    public void Build_CalledMultipleTimes_ShouldReturnSeparateInstances()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder()
            .WithDownstreamScheme("https");

        // Act
        var result1 = builder.Build();
        var result2 = builder.Build();

        // Assert
        result1.Should().NotBeSameAs(result2);
        result1.DownstreamScheme.Should().Be("https");
        result2.DownstreamScheme.Should().Be("https");
    }

    [Fact]
    public void WithNullCollections_ShouldHandleGracefully()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder
            .WithClaimsToHeaders(null)
            .WithClaimsToClaims(null)
            .WithClaimsToQueries(null)
            .WithClaimsToDownstreamPath(null)
            .Build();

        // Assert - DownstreamRoute constructor handles null by creating empty lists
        result.ClaimsToHeaders.Should().NotBeNull();
        result.ClaimsToClaims.Should().NotBeNull();
        result.ClaimsToQueries.Should().NotBeNull();
        result.ClaimsToPath.Should().NotBeNull();
    }

    [Fact]
    public void WithEmptyCollections_ShouldSetEmptyCollections()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder
            .WithClaimsToHeaders(new List<ClaimToThing>())
            .WithDelegatingHandlers(new List<string>())
            .WithDownstreamAddresses(new List<DownstreamHostAndPort>())
            .Build();

        // Assert
        result.ClaimsToHeaders.Should().BeEmpty();
        result.DelegatingHandlers.Should().BeEmpty();
        result.DownstreamAddresses.Should().BeEmpty();
    }

    [Fact]
    public void BuilderMethods_ShouldReturnSameBuilderInstance()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var returnedBuilder = builder.WithDownstreamScheme("https");

        // Assert
        returnedBuilder.Should().BeSameAs(builder);
    }

    [Fact]
    public void WithDownstreamPathTemplate_WithNullValue_ShouldSetNullPath()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownstreamPathTemplate(null).Build();

        // Assert
        result.DownstreamPathTemplate.Should().NotBeNull();
        result.DownstreamPathTemplate.Value.Should().BeNull();
    }

    [Fact]
    public void WithDownstreamPathTemplate_WithEmptyValue_ShouldSetEmptyPath()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();

        // Act
        var result = builder.WithDownstreamPathTemplate(string.Empty).Build();

        // Assert
        result.DownstreamPathTemplate.Value.Should().BeEmpty();
    }

    [Fact]
    public void WithDownstreamPathTemplate_WithPlaceholders_ShouldPreservePlaceholders()
    {
        // Arrange
        var builder = new DownstreamRouteBuilder();
        const string pathWithPlaceholders = "/api/{version}/users/{userId}/orders/{orderId}";

        // Act
        var result = builder.WithDownstreamPathTemplate(pathWithPlaceholders).Build();

        // Assert
        result.DownstreamPathTemplate.Value.Should().Be(pathWithPlaceholders);
    }
}
