using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Middleware;
using Ocelot.Responses;
using Ocelot.Security.IPSecurity;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Security.IPSecurity;

public class IPSecurityPolicyTests
{
    private readonly IPSecurityPolicy _policy;

    public IPSecurityPolicyTests()
    {
        _policy = new IPSecurityPolicy();
    }

    #region Security Method Tests - Null/Empty Scenarios

    [Fact]
    public void Security_WithNullSecurityOptions_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var route = CreateDownstreamRoute(null);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Should().BeOfType<OkResponse>();
    }

    [Fact]
    public void Security_WithNullClientIp_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext(null);
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.1" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Should().BeOfType<OkResponse>();
    }

    [Fact]
    public void Security_WithEmptyBlockedList_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string>());
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Security_WithEmptyAllowedList_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string>(),
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Security_WithBothListsEmpty_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string>(),
            blockedList: new List<string>());
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }

    #endregion

    #region Security Method Tests - Blocked List

    [Fact]
    public void Security_WithIpInBlockedList_ShouldReturnErrorResponse()
    {
        // Arrange
        var clientIp = "192.168.1.100";
        var context = CreateHttpContext(clientIp);
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string> { "192.168.1.100", "10.0.0.1" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Should().BeOfType<ErrorResponse>();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Message.Should().Contain(clientIp);
        result.Errors[0].Message.Should().Contain("rejects access");
    }

    [Fact]
    public void Security_WithIpNotInBlockedList_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.200");
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string> { "192.168.1.100", "10.0.0.1" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }

    [Theory]
    [InlineData("192.168.1.1")]
    [InlineData("192.168.1.2")]
    [InlineData("192.168.1.3")]
    public void Security_WithMultipleBlockedIps_ShouldBlockEachOne(string blockedIp)
    {
        // Arrange
        var context = CreateHttpContext(blockedIp);
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string> { "192.168.1.1", "192.168.1.2", "192.168.1.3" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeTrue();
    }

    #endregion

    #region Security Method Tests - Allowed List

    [Fact]
    public void Security_WithIpInAllowedList_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100", "10.0.0.1" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Security_WithIpNotInAllowedList_ShouldReturnErrorResponse()
    {
        // Arrange
        var clientIp = "192.168.1.200";
        var context = CreateHttpContext(clientIp);
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100", "10.0.0.1" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Should().BeOfType<ErrorResponse>();
        result.Errors.Should().ContainSingle();
        result.Errors[0].Message.Should().Contain(clientIp);
        result.Errors[0].Message.Should().Contain("does not allow access");
    }

    [Theory]
    [InlineData("10.0.0.1")]
    [InlineData("10.0.0.2")]
    [InlineData("10.0.0.3")]
    public void Security_WithMultipleAllowedIps_ShouldAllowEachOne(string allowedIp)
    {
        // Arrange
        var context = CreateHttpContext(allowedIp);
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "10.0.0.1", "10.0.0.2", "10.0.0.3" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeFalse();
    }

    #endregion

    #region Security Method Tests - Both Lists

    [Fact]
    public void Security_WithBothListsAndIpInAllowed_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100" },
            blockedList: new List<string> { "10.0.0.1" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Security_WithBothListsAndIpInBlocked_ShouldReturnErrorResponse()
    {
        // Arrange
        var context = CreateHttpContext("10.0.0.1");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100" },
            blockedList: new List<string> { "10.0.0.1" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Message.Should().Contain("rejects access");
    }

    [Fact]
    public void Security_WithBothListsAndIpNotInEither_ShouldReturnErrorFromAllowedList()
    {
        // Arrange
        var clientIp = "172.16.0.1";
        var context = CreateHttpContext(clientIp);
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100" },
            blockedList: new List<string> { "10.0.0.1" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        // The IP is not blocked, but also not allowed, so it should be denied by the allow list
        result.IsError.Should().BeTrue();
        result.Errors[0].Message.Should().Contain("does not allow access");
    }

    [Fact]
    public void Security_BlockedListIsCheckedBeforeAllowedList()
    {
        // Arrange
        // IP is in both blocked and allowed lists - blocked should take precedence
        var clientIp = "192.168.1.100";
        var context = CreateHttpContext(clientIp);
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100" },
            blockedList: new List<string> { "192.168.1.100" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        // Blocked list is checked first, so this should be blocked
        result.IsError.Should().BeTrue();
        result.Errors[0].Message.Should().Contain("rejects access");
    }

    #endregion

    #region Security Method Tests - IPv6

    [Fact]
    public void Security_WithIPv6AddressInBlockedList_ShouldReturnErrorResponse()
    {
        // Arrange
        var ipv6Address = "::1";
        var context = CreateHttpContext(ipv6Address);
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string> { "::1", "fe80::1" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Security_WithIPv6AddressInAllowedList_ShouldReturnOkResponse()
    {
        // Arrange
        var ipv6Address = "::1";
        var context = CreateHttpContext(ipv6Address);
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "::1", "fe80::1" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Security_WithIPv6AddressNotInAllowedList_ShouldReturnErrorResponse()
    {
        // Arrange
        var ipv6Address = "2001:db8::1";
        var context = CreateHttpContext(ipv6Address);
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "::1", "fe80::1" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Security_WithFullIPv6Address_ShouldMatchCorrectly()
    {
        // Arrange
        // Note: Full IPv6 addresses get normalized when parsed by IPAddress.Parse
        // "2001:0db8:0000:0000:0000:0000:0000:0001" becomes "2001:db8::1"
        // So we need to use the normalized form in the blocked list
        var fullIpv6 = "2001:0db8:0000:0000:0000:0000:0000:0001";
        var normalizedIpv6 = "2001:db8::1"; // Normalized form
        var context = CreateHttpContext(fullIpv6);
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string> { normalizedIpv6 });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeTrue();
    }

    #endregion

    #region SecurityAsync Method Tests

    [Fact]
    public async Task SecurityAsync_WithNullSecurityOptions_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var route = CreateDownstreamRoute(null);

        // Act
        var result = await _policy.SecurityAsync(route, context);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task SecurityAsync_WithBlockedIp_ShouldReturnErrorResponse()
    {
        // Arrange
        var clientIp = "192.168.1.100";
        var context = CreateHttpContext(clientIp);
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string> { "192.168.1.100" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = await _policy.SecurityAsync(route, context);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Message.Should().Contain("rejects access");
    }

    [Fact]
    public async Task SecurityAsync_WithAllowedIp_ShouldReturnOkResponse()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = await _policy.SecurityAsync(route, context);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public async Task SecurityAsync_WithIpNotInAllowedList_ShouldReturnErrorResponse()
    {
        // Arrange
        var context = CreateHttpContext("10.0.0.99");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "192.168.1.100" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = await _policy.SecurityAsync(route, context);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Message.Should().Contain("does not allow access");
    }

    [Fact]
    public async Task SecurityAsync_ShouldProduceSameResultAsSyncMethod()
    {
        // Arrange
        var context = CreateHttpContext("192.168.1.100");
        var securityOptions = new SecurityOptions(
            allowedList: null,
            blockedList: new List<string> { "192.168.1.100" });
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var syncResult = _policy.Security(route, context);
        var asyncResult = await _policy.SecurityAsync(route, context);

        // Assert
        syncResult.IsError.Should().Be(asyncResult.IsError);
        syncResult.Errors.Count.Should().Be(asyncResult.Errors.Count);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Security_WithLocalhostIp_ShouldMatchCorrectly()
    {
        // Arrange
        var context = CreateHttpContext("127.0.0.1");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "127.0.0.1" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Security_WithSingleIpInList_ShouldWorkCorrectly()
    {
        // Arrange
        var context = CreateHttpContext("10.0.0.1");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "10.0.0.1" },
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void Security_CaseSensitiveIpComparison()
    {
        // Arrange - IPv6 addresses can have different case representations
        var context = CreateHttpContext("fe80::1");
        var securityOptions = new SecurityOptions(
            allowedList: new List<string> { "FE80::1" }, // Different case
            blockedList: null);
        var route = CreateDownstreamRoute(securityOptions);

        // Act
        var result = _policy.Security(route, context);

        // Assert
        // This tests the current behavior - IP comparison is case-sensitive in the implementation
        // fe80::1 != FE80::1 when doing string comparison
        result.IsError.Should().BeTrue();
    }

    #endregion

    #region Helper Methods

    private static HttpContext CreateHttpContext(string remoteIpAddress)
    {
        var context = new DefaultHttpContext();
        if (remoteIpAddress != null)
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIpAddress);
        }
        return context;
    }

    private static DownstreamRoute CreateDownstreamRoute(SecurityOptions securityOptions)
    {
        return new DownstreamRouteBuilder()
            .WithSecurityOptions(securityOptions)
            .Build();
    }

    #endregion
}
