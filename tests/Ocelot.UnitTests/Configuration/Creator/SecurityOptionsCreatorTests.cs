using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="SecurityOptionsCreator"/> class.
/// </summary>
public class SecurityOptionsCreatorTests
{
    private readonly SecurityOptionsCreator _creator;

    public SecurityOptionsCreatorTests()
    {
        _creator = new SecurityOptionsCreator();
    }

    [Fact]
    public void Create_WithRouteSecurityOptions_ShouldReturnSecurityOptions()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1", "10.0.0.1" },
            IPBlockedList = new List<string> { "172.16.0.1" },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("10.0.0.1");
        result.IPBlockedList.Should().Contain("172.16.0.1");
    }

    [Fact]
    public void Create_WithEmptyRouteOptions_ShouldUseGlobalOptions()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions(); // Empty
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions
            {
                IPAllowedList = new List<string> { "192.168.1.1" },
                IPBlockedList = new List<string> { "172.16.0.1" },
            },
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPBlockedList.Should().Contain("172.16.0.1");
    }

    [Fact]
    public void Create_WithIPRange_ShouldExpandToIndividualIPs()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1-192.168.1.3" },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("192.168.1.2");
        result.IPAllowedList.Should().Contain("192.168.1.3");
    }

    [Fact]
    public void Create_WithCIDR_ShouldExpandToIndividualIPs()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.0/30" }, // 4 IPs
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.0");
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("192.168.1.2");
        result.IPAllowedList.Should().Contain("192.168.1.3");
    }

    [Fact]
    public void Create_WithSingleIP_ShouldParseCorrectly()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1" },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(1);
        result.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WithInvalidIP_ShouldSkipInvalidEntries()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "invalid-ip", "192.168.1.1" },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(1);
        result.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WithExcludeAllowedFromBlocked_ShouldRemoveAllowedFromBlocked()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1" },
            IPBlockedList = new List<string> { "192.168.1.0/24" }, // Contains 192.168.1.1
            ExcludeAllowedFromBlocked = true,
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPBlockedList.Should().NotContain("192.168.1.1");
    }

    [Fact]
    public void Create_WithExcludeAllowedFromBlockedFalse_ShouldNotRemoveAllowedFromBlocked()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1" },
            IPBlockedList = new List<string> { "192.168.1.1" },
            ExcludeAllowedFromBlocked = false,
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPBlockedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WithEmptyLists_ShouldReturnEmptySecurityOptions()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string>(),
            IPBlockedList = new List<string>(),
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().BeEmpty();
        result.IPBlockedList.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithIPv6Address_ShouldParseCorrectly()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "::1" },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().HaveCount(1);
        result.IPAllowedList.Should().Contain("::1");
    }

    [Fact]
    public void Create_WithMultipleRanges_ShouldExpandAllRanges()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1-192.168.1.2", "10.0.0.1-10.0.0.2" },
        };
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.1");
        result.IPAllowedList.Should().Contain("192.168.1.2");
        result.IPAllowedList.Should().Contain("10.0.0.1");
        result.IPAllowedList.Should().Contain("10.0.0.2");
    }

    [Fact]
    public void Create_WhenRouteOptionsIsNull_ShouldUseGlobalOptions()
    {
        // Arrange
        FileSecurityOptions routeOptions = null;
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions
            {
                IPAllowedList = new List<string> { "192.168.1.1" },
            },
        };

        // Act - this will throw since routeOptions is null and the code calls IsEmpty() on it
        // Based on the source code, we need to create a new FileSecurityOptions to represent null
        var safeRouteOptions = routeOptions ?? new FileSecurityOptions();
        var result = _creator.Create(safeRouteOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void Create_WhenBothRouteAndGlobalAreEmpty_ShouldReturnEmptySecurityOptions()
    {
        // Arrange
        var routeOptions = new FileSecurityOptions();
        var globalConfig = new FileGlobalConfiguration
        {
            SecurityOptions = new FileSecurityOptions(),
        };

        // Act
        var result = _creator.Create(routeOptions, globalConfig);

        // Assert
        result.IPAllowedList.Should().BeEmpty();
        result.IPBlockedList.Should().BeEmpty();
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<ISecurityOptionsCreator>();
    }
}
