using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileRateLimitByIpRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileRateLimitByIpRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileRateLimitRule()
    {
        // Arrange & Act
        var sut = new FileRateLimitByIpRule();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitRule>();
    }

    [Fact]
    public void IPWhitelist_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByIpRule();

        // Assert
        sut.IPWhitelist.Should().BeNull();
    }

    [Fact]
    public void IPWhitelist_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileRateLimitByIpRule();

        // Act
        sut.IPWhitelist = new List<string> { "192.168.1.1", "10.0.0.0/8", "172.16.0.0/12" };

        // Assert
        sut.IPWhitelist.Should().HaveCount(3);
        sut.IPWhitelist.Should().Contain("192.168.1.1");
        sut.IPWhitelist.Should().Contain("10.0.0.0/8");
        sut.IPWhitelist.Should().Contain("172.16.0.0/12");
    }

    [Fact]
    public void ShouldInheritEnableRateLimitingProperty()
    {
        // Arrange
        var sut = new FileRateLimitByIpRule();

        // Act
        sut.EnableRateLimiting = true;

        // Assert
        sut.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritLimitProperty()
    {
        // Arrange
        var sut = new FileRateLimitByIpRule();

        // Act
        sut.Limit = 1000;

        // Assert
        sut.Limit.Should().Be(1000);
    }

    [Fact]
    public void ShouldInheritPeriodProperty()
    {
        // Arrange
        var sut = new FileRateLimitByIpRule();

        // Act
        sut.Period = "1h";

        // Assert
        sut.Period.Should().Be("1h");
    }

    [Fact]
    public void ShouldInheritWaitProperty()
    {
        // Arrange
        var sut = new FileRateLimitByIpRule();

        // Act
        sut.Wait = "30s";

        // Assert
        sut.Wait.Should().Be("30s");
    }

    [Fact]
    public void ShouldInheritStatusCodeProperty()
    {
        // Arrange
        var sut = new FileRateLimitByIpRule();

        // Act
        sut.StatusCode = 429;

        // Assert
        sut.StatusCode.Should().Be(429);
    }
}

public class FileRateLimitByMethodRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileRateLimitByMethodRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldInheritFromFileRateLimitRule()
    {
        // Arrange & Act
        var sut = new FileRateLimitByMethodRule();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitRule>();
    }

    [Fact]
    public void Methods_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByMethodRule();

        // Assert
        sut.Methods.Should().BeNull();
    }

    [Fact]
    public void Methods_ShouldStoreAndRetrieveValues()
    {
        // Arrange & Act - Methods is init-only
        var sut = new FileRateLimitByMethodRule
        {
            Methods = new HashSet<string> { "GET", "POST", "PUT" }
        };

        // Assert
        sut.Methods.Should().HaveCount(3);
        sut.Methods.Should().Contain("GET");
        sut.Methods.Should().Contain("POST");
        sut.Methods.Should().Contain("PUT");
    }

    [Fact]
    public void ShouldInheritEnableRateLimitingProperty()
    {
        // Arrange
        var sut = new FileRateLimitByMethodRule();

        // Act
        sut.EnableRateLimiting = true;

        // Assert
        sut.EnableRateLimiting.Should().BeTrue();
    }

    [Fact]
    public void ShouldInheritLimitProperty()
    {
        // Arrange
        var sut = new FileRateLimitByMethodRule();

        // Act
        sut.Limit = 500;

        // Assert
        sut.Limit.Should().Be(500);
    }
}

public class FileRateLimitByAspNetRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileRateLimitByAspNetRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void Policy_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileRateLimitByAspNetRule();

        // Assert
        sut.Policy.Should().BeNull();
    }

    [Fact]
    public void Policy_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileRateLimitByAspNetRule();

        // Act
        sut.Policy = "fixed-window-policy";

        // Assert
        sut.Policy.Should().Be("fixed-window-policy");
    }

    [Theory]
    [InlineData("fixed-window")]
    [InlineData("sliding-window")]
    [InlineData("token-bucket")]
    [InlineData("concurrency")]
    public void Policy_ShouldSupportVariousPolicies(string policy)
    {
        // Arrange
        var sut = new FileRateLimitByAspNetRule();

        // Act
        sut.Policy = policy;

        // Assert
        sut.Policy.Should().Be(policy);
    }
}
