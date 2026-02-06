using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileSecurityOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileSecurityOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInitializeIPAllowedList()
    {
        // Act
        var sut = new FileSecurityOptions();

        // Assert
        sut.IPAllowedList.Should().NotBeNull();
        sut.IPAllowedList.Should().BeEmpty();
    }

    [Fact]
    public void DefaultConstructor_ShouldInitializeIPBlockedList()
    {
        // Act
        var sut = new FileSecurityOptions();

        // Assert
        sut.IPBlockedList.Should().NotBeNull();
        sut.IPBlockedList.Should().BeEmpty();
    }

    [Fact]
    public void DefaultConstructor_ShouldSetExcludeAllowedFromBlockedToFalse()
    {
        // Act
        var sut = new FileSecurityOptions();

        // Assert
        sut.ExcludeAllowedFromBlocked.Should().BeFalse();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1", "10.0.0.1" },
            IPBlockedList = new List<string> { "172.16.0.1" },
            ExcludeAllowedFromBlocked = true
        };

        // Act
        var copy = new FileSecurityOptions(original);

        // Assert
        copy.IPAllowedList.Should().BeEquivalentTo(original.IPAllowedList);
        copy.IPBlockedList.Should().BeEquivalentTo(original.IPBlockedList);
        copy.ExcludeAllowedFromBlocked.Should().Be(original.ExcludeAllowedFromBlocked);
    }

    [Fact]
    public void CopyConstructor_ShouldCreateDeepCopyOfIPAllowedList()
    {
        // Arrange
        var original = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1" }
        };

        // Act
        var copy = new FileSecurityOptions(original);
        original.IPAllowedList.Add("10.0.0.1");

        // Assert
        copy.IPAllowedList.Should().HaveCount(1);
        copy.IPAllowedList.Should().NotBeSameAs(original.IPAllowedList);
    }

    [Fact]
    public void CopyConstructor_ShouldCreateDeepCopyOfIPBlockedList()
    {
        // Arrange
        var original = new FileSecurityOptions
        {
            IPBlockedList = new List<string> { "172.16.0.1" }
        };

        // Act
        var copy = new FileSecurityOptions(original);
        original.IPBlockedList.Add("192.168.0.0/16");

        // Assert
        copy.IPBlockedList.Should().HaveCount(1);
        copy.IPBlockedList.Should().NotBeSameAs(original.IPBlockedList);
    }

    [Fact]
    public void StringConstructor_ShouldAddAllowedIP()
    {
        // Act
        var sut = new FileSecurityOptions(allowedIPs: "192.168.1.1");

        // Assert
        sut.IPAllowedList.Should().HaveCount(1);
        sut.IPAllowedList.Should().Contain("192.168.1.1");
    }

    [Fact]
    public void StringConstructor_ShouldAddBlockedIP()
    {
        // Act
        var sut = new FileSecurityOptions(blockedIPs: "10.0.0.1");

        // Assert
        sut.IPBlockedList.Should().HaveCount(1);
        sut.IPBlockedList.Should().Contain("10.0.0.1");
    }

    [Fact]
    public void StringConstructor_ShouldSetExcludeAllowedFromBlocked()
    {
        // Act
        var sut = new FileSecurityOptions(allowedIPs: "192.168.1.1", excludeAllowedFromBlocked: true);

        // Assert
        sut.ExcludeAllowedFromBlocked.Should().BeTrue();
    }

    [Fact]
    public void StringConstructor_ShouldIgnoreNullAllowedIPs()
    {
        // Act
        var sut = new FileSecurityOptions(allowedIPs: (string)null);

        // Assert
        sut.IPAllowedList.Should().BeEmpty();
    }

    [Fact]
    public void StringConstructor_ShouldIgnoreEmptyAllowedIPs()
    {
        // Act
        var sut = new FileSecurityOptions(allowedIPs: string.Empty);

        // Assert
        sut.IPAllowedList.Should().BeEmpty();
    }

    [Fact]
    public void StringConstructor_ShouldIgnoreNullBlockedIPs()
    {
        // Act
        var sut = new FileSecurityOptions(blockedIPs: (string)null);

        // Assert
        sut.IPBlockedList.Should().BeEmpty();
    }

    [Fact]
    public void StringConstructor_ShouldIgnoreEmptyBlockedIPs()
    {
        // Act
        var sut = new FileSecurityOptions(blockedIPs: string.Empty);

        // Assert
        sut.IPBlockedList.Should().BeEmpty();
    }

    [Fact]
    public void EnumerableConstructor_ShouldAddAllowedIPs()
    {
        // Act
        var allowedIPs = new[] { "192.168.1.1", "10.0.0.1" };
        var sut = new FileSecurityOptions(allowedIPs: allowedIPs);

        // Assert
        sut.IPAllowedList.Should().HaveCount(2);
        sut.IPAllowedList.Should().Contain("192.168.1.1");
        sut.IPAllowedList.Should().Contain("10.0.0.1");
    }

    [Fact]
    public void EnumerableConstructor_ShouldAddBlockedIPs()
    {
        // Act
        var blockedIPs = new[] { "172.16.0.1", "172.16.0.2" };
        var sut = new FileSecurityOptions(blockedIPs: blockedIPs);

        // Assert
        sut.IPBlockedList.Should().HaveCount(2);
        sut.IPBlockedList.Should().Contain("172.16.0.1");
        sut.IPBlockedList.Should().Contain("172.16.0.2");
    }

    [Fact]
    public void EnumerableConstructor_ShouldSetExcludeAllowedFromBlocked()
    {
        // Act
        var sut = new FileSecurityOptions(
            allowedIPs: new[] { "192.168.1.1" },
            blockedIPs: new[] { "10.0.0.0/8" },
            excludeAllowedFromBlocked: true);

        // Assert
        sut.ExcludeAllowedFromBlocked.Should().BeTrue();
    }

    [Fact]
    public void EnumerableConstructor_ShouldHandleNullAllowedIPs()
    {
        // Act
        var sut = new FileSecurityOptions(allowedIPs: (IEnumerable<string>)null);

        // Assert
        sut.IPAllowedList.Should().BeEmpty();
    }

    [Fact]
    public void EnumerableConstructor_ShouldHandleNullBlockedIPs()
    {
        // Act
        var sut = new FileSecurityOptions(blockedIPs: (IEnumerable<string>)null);

        // Assert
        sut.IPBlockedList.Should().BeEmpty();
    }

    [Fact]
    public void IPAllowedList_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileSecurityOptions();

        // Act
        sut.IPAllowedList.Add("192.168.1.1");
        sut.IPAllowedList.Add("10.0.0.0/8");

        // Assert
        sut.IPAllowedList.Should().HaveCount(2);
    }

    [Fact]
    public void IPAllowedList_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileSecurityOptions();
        var ips = new List<string> { "1.1.1.1", "8.8.8.8" };

        // Act
        sut.IPAllowedList = ips;

        // Assert
        sut.IPAllowedList.Should().BeSameAs(ips);
    }

    [Fact]
    public void IPBlockedList_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileSecurityOptions();

        // Act
        sut.IPBlockedList.Add("172.16.0.0/12");
        sut.IPBlockedList.Add("192.168.0.0/16");

        // Assert
        sut.IPBlockedList.Should().HaveCount(2);
    }

    [Fact]
    public void IPBlockedList_ShouldBeSettable()
    {
        // Arrange
        var sut = new FileSecurityOptions();
        var ips = new List<string> { "0.0.0.0/0" };

        // Act
        sut.IPBlockedList = ips;

        // Assert
        sut.IPBlockedList.Should().BeSameAs(ips);
    }

    [Fact]
    public void ExcludeAllowedFromBlocked_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileSecurityOptions();

        // Act
        sut.ExcludeAllowedFromBlocked = true;

        // Assert
        sut.ExcludeAllowedFromBlocked.Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_ShouldReturnTrue_WhenBothListsAreEmpty()
    {
        // Arrange
        var sut = new FileSecurityOptions();

        // Assert
        sut.IsEmpty().Should().BeTrue();
    }

    [Fact]
    public void IsEmpty_ShouldReturnFalse_WhenIPAllowedListHasItems()
    {
        // Arrange
        var sut = new FileSecurityOptions { IPAllowedList = new List<string> { "192.168.1.1" } };

        // Assert
        sut.IsEmpty().Should().BeFalse();
    }

    [Fact]
    public void IsEmpty_ShouldReturnFalse_WhenIPBlockedListHasItems()
    {
        // Arrange
        var sut = new FileSecurityOptions { IPBlockedList = new List<string> { "10.0.0.1" } };

        // Assert
        sut.IsEmpty().Should().BeFalse();
    }

    [Fact]
    public void IsEmpty_ShouldReturnFalse_WhenBothListsHaveItems()
    {
        // Arrange
        var sut = new FileSecurityOptions
        {
            IPAllowedList = new List<string> { "192.168.1.1" },
            IPBlockedList = new List<string> { "10.0.0.1" }
        };

        // Assert
        sut.IsEmpty().Should().BeFalse();
    }
}
