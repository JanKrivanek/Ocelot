using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Security;

public class SecurityOptionsCreatorTests
{
    private readonly SecurityOptionsCreator _creator;

    public SecurityOptionsCreatorTests()
    {
        _creator = new SecurityOptionsCreator();
    }

    #region Create Method Tests - Basic Scenarios

    [Fact]
    public void Create_WithEmptyRouteOptions_ShouldUseGlobalOptions()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(); // Empty
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions(
                allowedIPs: new[] { "192.168.1.1" },
                blockedIPs: new[] { "10.0.0.1" })
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPBlockedList.Should().Contain("10.0.0.1");
    }

    [Fact]
    public void Create_WithNonEmptyRouteOptions_ShouldUseRouteOptions()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "172.16.0.1" },
            blockedIPs: new[] { "172.16.0.2" });
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions(
                allowedIPs: new[] { "192.168.1.1" },
                blockedIPs: new[] { "10.0.0.1" })
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.IPAllowedList.Should().Contain("172.16.0.1");
        result.IPAllowedList.Should().NotContain("192.168.1.1");
        result.IPBlockedList.Should().Contain("172.16.0.2");
        result.IPBlockedList.Should().NotContain("10.0.0.1");
    }

    [Fact]
    public void Create_WithBothOptionsEmpty_ShouldReturnEmptyLists()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions();
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.IPAllowedList.Should().BeEmpty();
        result.IPBlockedList.Should().BeEmpty();
    }

    #endregion

    #region Create Method Tests - CIDR Notation / IP Range Parsing

    [Fact]
    public void Create_WithSingleIpAddress_ShouldParseCorrectly()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().ContainSingle();
        result.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WithCidrNotation_ShouldExpandToIpRange()
    {
        // Arrange - /30 subnet has 4 IPs: network, 2 usable, broadcast
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.0/30" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(4);
        result.IPAllowedList.Should().Contain("192.168.1.0");
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("192.168.1.2");
        result.IPAllowedList.Should().Contain("192.168.1.3");
    }

    [Fact]
    public void Create_WithSlash32Cidr_ShouldReturnSingleIp()
    {
        // Arrange - /32 is a single host
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "10.0.0.1/32" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().ContainSingle();
        result.IPAllowedList.Should().Contain("10.0.0.1");
    }

    [Fact]
    public void Create_WithIpRange_ShouldExpandToAllIps()
    {
        // Arrange - IP range notation
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1-192.168.1.3" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(3);
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("192.168.1.2");
        result.IPAllowedList.Should().Contain("192.168.1.3");
    }

    [Fact]
    public void Create_WithInvalidIpFormat_ShouldReturnEmptyForThatEntry()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "invalid-ip-address" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithMixedValidAndInvalidIps_ShouldOnlyIncludeValid()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1", "not-an-ip", "10.0.0.1" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(2);
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("10.0.0.1");
    }

    [Fact]
    public void Create_WithMultipleCidrRanges_ShouldExpandAll()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.0/31", "10.0.0.0/31" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(4);
        result.IPAllowedList.Should().Contain("192.168.1.0");
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("10.0.0.0");
        result.IPAllowedList.Should().Contain("10.0.0.1");
    }

    #endregion

    #region Create Method Tests - ExcludeAllowedFromBlocked

    [Fact]
    public void Create_WithExcludeAllowedFromBlockedTrue_ShouldRemoveAllowedIpsFromBlocked()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1", "192.168.1.2" },
            blockedIPs: new[] { "192.168.1.1", "192.168.1.3" },
            excludeAllowedFromBlocked: true);
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(2);
        result.IPBlockedList.Should().ContainSingle();
        result.IPBlockedList.Should().Contain("192.168.1.3");
        result.IPBlockedList.Should().NotContain("192.168.1.1"); // Excluded because it's allowed
    }

    [Fact]
    public void Create_WithExcludeAllowedFromBlockedFalse_ShouldKeepAllBlockedIps()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1", "192.168.1.2" },
            blockedIPs: new[] { "192.168.1.1", "192.168.1.3" },
            excludeAllowedFromBlocked: false);
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(2);
        result.IPBlockedList.Should().HaveCount(2);
        result.IPBlockedList.Should().Contain("192.168.1.1");
        result.IPBlockedList.Should().Contain("192.168.1.3");
    }

    [Fact]
    public void Create_WithExcludeAllowedFromBlockedAndCidrOverlap_ShouldExcludeExpandedIps()
    {
        // Arrange - Allow a specific IP that's part of a blocked CIDR range
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1" },
            blockedIPs: new[] { "192.168.1.0/30" }, // Includes .0, .1, .2, .3
            excludeAllowedFromBlocked: true);
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().ContainSingle();
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPBlockedList.Should().HaveCount(3); // .0, .2, .3 (not .1)
        result.IPBlockedList.Should().Contain("192.168.1.0");
        result.IPBlockedList.Should().NotContain("192.168.1.1");
        result.IPBlockedList.Should().Contain("192.168.1.2");
        result.IPBlockedList.Should().Contain("192.168.1.3");
    }

    [Fact]
    public void Create_WithExcludeAllowedFromBlockedDefaultFalse_ShouldNotExclude()
    {
        // Arrange - Default value should be false
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1" },
            blockedIPs: new[] { "192.168.1.1", "192.168.1.2" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPBlockedList.Should().Contain("192.168.1.1");
    }

    #endregion

    #region Create Method Tests - IPv6

    [Fact]
    public void Create_WithIPv6Address_ShouldParseCorrectly()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "::1" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().ContainSingle();
        result.IPAllowedList.Should().Contain("::1");
    }

    [Fact]
    public void Create_WithFullIPv6Address_ShouldParseCorrectly()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "2001:db8:85a3:0000:0000:8a2e:0370:7334" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().ContainSingle();
    }

    [Fact]
    public void Create_WithIPv6CidrNotation_ShouldExpandRange()
    {
        // Arrange - /126 has 4 addresses
        var routeOptions = new FileSecurityOptions(
            blockedIPs: new[] { "2001:db8::/126" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPBlockedList.Should().HaveCount(4);
    }

    #endregion

    #region Create Method Tests - Global Configuration

    [Fact]
    public void Create_WithOnlyGlobalAllowedList_ShouldUseGlobalConfig()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions();
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions(
                allowedIPs: new[] { "192.168.1.1", "192.168.1.2" })
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(2);
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("192.168.1.2");
    }

    [Fact]
    public void Create_WithOnlyGlobalBlockedList_ShouldUseGlobalConfig()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions();
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions(
                blockedIPs: new[] { "10.0.0.1", "10.0.0.2" })
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPBlockedList.Should().HaveCount(2);
        result.IPBlockedList.Should().Contain("10.0.0.1");
        result.IPBlockedList.Should().Contain("10.0.0.2");
    }

    [Fact]
    public void Create_RouteOptionsOverrideGlobalCompletely()
    {
        // Arrange - Route has only allowed, global has both
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "172.16.0.1" });
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions(
                allowedIPs: new[] { "192.168.1.1" },
                blockedIPs: new[] { "10.0.0.1" })
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        // Route options are used entirely, global is ignored
        result.IPAllowedList.Should().ContainSingle();
        result.IPAllowedList.Should().Contain("172.16.0.1");
        result.IPBlockedList.Should().BeEmpty(); // Route didn't specify blocked list
    }

    #endregion

    #region Create Method Tests - Edge Cases

    [Fact]
    public void Create_WithNullFileSecurityOptions_ShouldUseGlobalConfig()
    {
        // Arrange - Can't pass null directly, but empty is equivalent
        var routeOptions = new FileSecurityOptions();
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions(allowedIPs: new[] { "192.168.1.1" })
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WithEmptyStringInList_ShouldIgnoreEmptyEntries()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "", "192.168.1.1", "" }
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().ContainSingle();
        result.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WithDuplicateIps_ShouldIncludeAllExpanded()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1", "192.168.1.1" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        // Each IP is expanded separately, so duplicates may exist
        result.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WithLocalhost_ShouldParseCorrectly()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(
            allowedIPs: new[] { "127.0.0.1" });
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().ContainSingle();
        result.IPAllowedList.Should().Contain("127.0.0.1");
    }

    [Fact]
    public void Create_ReturnsSecurityOptionsInstance()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions();
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.Should().BeOfType<SecurityOptions>();
    }

    #endregion
}
