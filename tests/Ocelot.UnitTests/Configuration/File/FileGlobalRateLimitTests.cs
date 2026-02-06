using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileGlobalRateLimitTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalRateLimit();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void ShouldInheritFromFileGlobalRateLimitByMethodRule()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimit();

        // Assert
        sut.Should().BeAssignableTo<FileGlobalRateLimitByMethodRule>();
    }

    [Fact]
    public void ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimit();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void Name_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimit();

        // Assert
        sut.Name.Should().BeNull();
    }

    [Fact]
    public void Name_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileGlobalRateLimit();

        // Act - Name is init-only
        var sut2 = new FileGlobalRateLimit { Name = "TestRateLimit" };

        // Assert
        sut2.Name.Should().Be("TestRateLimit");
    }

    [Fact]
    public void Pattern_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimit();

        // Assert
        sut.Pattern.Should().BeNull();
    }

    [Fact]
    public void Pattern_ShouldStoreAndRetrieveValue()
    {
        // Arrange & Act - Pattern is init-only
        var sut = new FileGlobalRateLimit { Pattern = "/api/*" };

        // Assert
        sut.Pattern.Should().Be("/api/*");
    }

    [Theory]
    [InlineData("/api/*")]
    [InlineData("/users/{id}")]
    [InlineData("**")]
    [InlineData("/v1/resources")]
    public void Pattern_ShouldSupportVariousPatterns(string pattern)
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimit { Pattern = pattern };

        // Assert
        sut.Pattern.Should().Be(pattern);
    }

    [Fact]
    public void ShouldInheritMethodsProperty()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimit
        {
            Methods = new HashSet<string> { "GET", "POST" }
        };

        // Assert
        sut.Methods.Should().HaveCount(2);
        sut.Methods.Should().Contain("GET");
        sut.Methods.Should().Contain("POST");
    }

    [Fact]
    public void ShouldInheritRouteKeysProperty()
    {
        // Arrange
        var sut = new FileGlobalRateLimit
        {
            RouteKeys = new HashSet<string> { "route-1", "route-2" }
        };

        // Assert
        sut.RouteKeys.Should().HaveCount(2);
        sut.RouteKeys.Should().Contain("route-1");
    }

    [Fact]
    public void IRouteGroup_RouteKeys_ShouldReturnCorrectValue()
    {
        // Arrange
        var sut = new FileGlobalRateLimit
        {
            RouteKeys = new HashSet<string> { "global-key" }
        };

        // Act
        IRouteGroup routeGroup = sut;

        // Assert
        routeGroup.RouteKeys.Should().Contain("global-key");
    }
}

public class FileGlobalRateLimitByHeaderRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalRateLimitByHeaderRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void ShouldInheritFromFileRateLimitByHeaderRule()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByHeaderRule();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitByHeaderRule>();
    }

    [Fact]
    public void ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByHeaderRule();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void CopyConstructor_ShouldCopyBaseClassProperties()
    {
        // Arrange
        var original = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Limit = 100,
            Period = "1h",
            ClientIdHeader = "X-Client-Id"
        };

        // Act
        var sut = new FileGlobalRateLimitByHeaderRule(original);

        // Assert
        sut.EnableRateLimiting.Should().Be(original.EnableRateLimiting);
        sut.Limit.Should().Be(original.Limit);
        sut.Period.Should().Be(original.Period);
        sut.ClientIdHeader.Should().Be(original.ClientIdHeader);
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimitByHeaderRule();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalRateLimitByHeaderRule();

        // Act
        sut.RouteKeys = new HashSet<string> { "header-rule-1" };

        // Assert
        sut.RouteKeys.Should().Contain("header-rule-1");
    }
}

public class FileGlobalRateLimitByIpRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalRateLimitByIpRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void ShouldInheritFromFileRateLimitByIpRule()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByIpRule();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitByIpRule>();
    }

    [Fact]
    public void ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByIpRule();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimitByIpRule();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalRateLimitByIpRule();

        // Act
        sut.RouteKeys = new HashSet<string> { "ip-rule-1" };

        // Assert
        sut.RouteKeys.Should().Contain("ip-rule-1");
    }
}

public class FileGlobalRateLimitByMethodRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalRateLimitByMethodRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void ShouldInheritFromFileRateLimitByMethodRule()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByMethodRule();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitByMethodRule>();
    }

    [Fact]
    public void ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByMethodRule();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimitByMethodRule();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalRateLimitByMethodRule();

        // Act
        sut.RouteKeys = new HashSet<string> { "method-rule-1" };

        // Assert
        sut.RouteKeys.Should().Contain("method-rule-1");
    }
}

public class FileGlobalRateLimitByAspNetRuleTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileGlobalRateLimitByAspNetRule();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void ShouldInheritFromFileRateLimitByAspNetRule()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByAspNetRule();

        // Assert
        sut.Should().BeAssignableTo<FileRateLimitByAspNetRule>();
    }

    [Fact]
    public void ShouldImplementIRouteGroup()
    {
        // Arrange & Act
        var sut = new FileGlobalRateLimitByAspNetRule();

        // Assert
        sut.Should().BeAssignableTo<IRouteGroup>();
    }

    [Fact]
    public void RouteKeys_ShouldBeNullByDefault()
    {
        // Act
        var sut = new FileGlobalRateLimitByAspNetRule();

        // Assert
        sut.RouteKeys.Should().BeNull();
    }

    [Fact]
    public void RouteKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileGlobalRateLimitByAspNetRule();

        // Act
        sut.RouteKeys = new HashSet<string> { "aspnet-rule-1" };

        // Assert
        sut.RouteKeys.Should().Contain("aspnet-rule-1");
    }
}
