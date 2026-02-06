using FluentAssertions;
using Ocelot.Cache;
using Ocelot.Configuration;
using Ocelot.Request.Middleware;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Cache;

/// <summary>
/// Tests for <see cref="DefaultCacheKeyGenerator"/>.
/// </summary>
public class DefaultCacheKeyGeneratorTests
{
    private readonly DefaultCacheKeyGenerator _generator;

    public DefaultCacheKeyGeneratorTests()
    {
        _generator = new DefaultCacheKeyGenerator();
    }

    #region GenerateRequestCacheKey Tests - Basic

    [Fact]
    public async Task GenerateRequestCacheKey_BasicRequest_ShouldReturnMd5Hash()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var downstreamRequest = new DownstreamRequest(request);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, false));

        // Act
        var result = await _generator.GenerateRequestCacheKey(downstreamRequest, downstreamRoute);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32); // MD5 hash is 32 hex characters
    }

    [Fact]
    public async Task GenerateRequestCacheKey_SameRequest_ShouldReturnSameKey()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_DifferentUrls_ShouldReturnDifferentKeys()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test1");
        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test2");
        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_DifferentMethods_ShouldReturnDifferentKeys()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var request2 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test");
        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().NotBe(result2);
    }

    #endregion

    #region GenerateRequestCacheKey Tests - Header-based Caching

    [Fact]
    public async Task GenerateRequestCacheKey_WithHeader_ShouldIncludeHeaderInKey()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request1.Headers.Add("X-Custom-Header", "value1");

        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request2.Headers.Add("X-Custom-Header", "value2");

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", "X-Custom-Header", false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_WithSameHeader_ShouldReturnSameKey()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request1.Headers.Add("X-Custom-Header", "same-value");

        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request2.Headers.Add("X-Custom-Header", "same-value");

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", "X-Custom-Header", false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_WithMissingHeader_ShouldUseEmptyString()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        // No header added

        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        // No header added

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", "X-Missing-Header", false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_WithMultipleHeaderValues_ShouldIncludeAllValues()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request1.Headers.Add("X-Custom-Header", new[] { "value1", "value2" });

        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request2.Headers.Add("X-Custom-Header", new[] { "value1", "value3" });

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", "X-Custom-Header", false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_EmptyHeaderName_ShouldNotIncludeHeader()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request2.Headers.Add("X-Some-Header", "value");

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", "", false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_NullHeaderOption_ShouldNotIncludeHeader()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        request2.Headers.Add("X-Some-Header", "value");

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    #endregion

    #region GenerateRequestCacheKey Tests - Content Hashing

    [Fact]
    public async Task GenerateRequestCacheKey_WithContentHashingEnabled_ShouldIncludeContentInKey()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("content1")
        };

        var request2 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("content2")
        };

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, true));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_WithContentHashingEnabled_SameContent_ShouldReturnSameKey()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("same-content")
        };

        var request2 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("same-content")
        };

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, true));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_WithContentHashingDisabled_DifferentContent_ShouldReturnSameKey()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("content1")
        };

        var request2 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("content2")
        };

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, false));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_WithContentHashingEnabled_NoContent_ShouldNotIncludeContent()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var request2 = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, true));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public async Task GenerateRequestCacheKey_WithContentHashingEnabled_EmptyContent_ShouldIncludeEmptyContent()
    {
        // Arrange
        var request1 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("")
        };

        var request2 = new HttpRequestMessage(HttpMethod.Post, "http://example.com/api/test")
        {
            Content = new StringContent("")
        };

        var downstreamRequest1 = new DownstreamRequest(request1);
        var downstreamRequest2 = new DownstreamRequest(request2);
        var downstreamRoute = CreateDownstreamRoute(new CacheOptions(60, "region", null, true));

        // Act
        var result1 = await _generator.GenerateRequestCacheKey(downstreamRequest1, downstreamRoute);
        var result2 = await _generator.GenerateRequestCacheKey(downstreamRequest2, downstreamRoute);

        // Assert
        result1.Should().Be(result2);
    }

    #endregion

    #region GenerateRequestCacheKey Tests - Null CacheOptions

    [Fact]
    public async Task GenerateRequestCacheKey_NullCacheOptions_ShouldUseDefaults()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "http://example.com/api/test");
        var downstreamRequest = new DownstreamRequest(request);
        var downstreamRoute = CreateDownstreamRouteWithNullCache();

        // Act
        var result = await _generator.GenerateRequestCacheKey(downstreamRequest, downstreamRoute);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    #endregion

    #region Delimiter Constant Test

    [Fact]
    public void Delimiter_ShouldBeDash()
    {
        // Assert
        DefaultCacheKeyGenerator.Delimiter.Should().Be('-');
    }

    #endregion

    #region Helper Methods

    private static DownstreamRoute CreateDownstreamRoute(CacheOptions cacheOptions)
    {
        return new DownstreamRoute(
            key: "test-key",
            upstreamPathTemplate: null,
            upstreamHeadersFindAndReplace: null,
            downstreamHeadersFindAndReplace: null,
            downstreamAddresses: new List<DownstreamHostAndPort>(),
            serviceName: null,
            serviceNamespace: null,
            httpHandlerOptions: null,
            qosOptions: null,
            downstreamScheme: "http",
            requestIdKey: null,
            cacheOptions: cacheOptions,
            loadBalancerOptions: null,
            rateLimitOptions: null,
            routeClaimsRequirement: null,
            claimsToQueries: null,
            claimsToHeaders: null,
            claimsToClaims: null,
            claimsToPath: null,
            authenticationOptions: null,
            downstreamPathTemplate: new DownstreamPathTemplate("/api/test"),
            loadBalancerKey: "test-lb-key",
            delegatingHandlers: null,
            addHeadersToDownstream: null,
            addHeadersToUpstream: null,
            dangerousAcceptAnyServerCertificateValidator: false,
            securityOptions: null,
            downstreamHttpMethod: null,
            downstreamHttpVersion: null,
            downstreamHttpVersionPolicy: System.Net.Http.HttpVersionPolicy.RequestVersionOrLower,
            upstreamHeaders: null,
            metadataOptions: null,
            timeout: null);
    }

    private static DownstreamRoute CreateDownstreamRouteWithNullCache()
    {
        return new DownstreamRoute(
            key: "test-key",
            upstreamPathTemplate: null,
            upstreamHeadersFindAndReplace: null,
            downstreamHeadersFindAndReplace: null,
            downstreamAddresses: new List<DownstreamHostAndPort>(),
            serviceName: null,
            serviceNamespace: null,
            httpHandlerOptions: null,
            qosOptions: null,
            downstreamScheme: "http",
            requestIdKey: null,
            cacheOptions: null,
            loadBalancerOptions: null,
            rateLimitOptions: null,
            routeClaimsRequirement: null,
            claimsToQueries: null,
            claimsToHeaders: null,
            claimsToClaims: null,
            claimsToPath: null,
            authenticationOptions: null,
            downstreamPathTemplate: new DownstreamPathTemplate("/api/test"),
            loadBalancerKey: "test-lb-key",
            delegatingHandlers: null,
            addHeadersToDownstream: null,
            addHeadersToUpstream: null,
            dangerousAcceptAnyServerCertificateValidator: false,
            securityOptions: null,
            downstreamHttpMethod: null,
            downstreamHttpVersion: null,
            downstreamHttpVersionPolicy: System.Net.Http.HttpVersionPolicy.RequestVersionOrLower,
            upstreamHeaders: null,
            metadataOptions: null,
            timeout: null);
    }

    #endregion
}
