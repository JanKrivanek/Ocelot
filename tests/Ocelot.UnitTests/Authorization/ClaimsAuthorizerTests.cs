using FluentAssertions;
using Moq;
using Ocelot.Authorization;
using Ocelot.DownstreamRouteFinder.UrlMatcher;
using Ocelot.Infrastructure.Claims;
using Ocelot.Responses;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.Authorization;

/// <summary>
/// Tests for <see cref="ClaimsAuthorizer"/>.
/// </summary>
public class ClaimsAuthorizerTests
{
    private readonly Mock<IClaimsParser> _mockClaimsParser;
    private readonly ClaimsAuthorizer _authorizer;

    public ClaimsAuthorizerTests()
    {
        _mockClaimsParser = new Mock<IClaimsParser>();
        _authorizer = new ClaimsAuthorizer(_mockClaimsParser.Object);
    }

    [Fact]
    public void Authorize_WithNoRouteClaimsRequirement_ReturnsOk()
    {
        // Arrange
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("Role", "Admin")
        }));
        var routeClaimsRequirement = new Dictionary<string, string>();
        var placeholders = new List<PlaceholderNameAndValue>();

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithMatchingStaticClaim_ReturnsOk()
    {
        // Arrange
        var claims = new[] { new Claim("Role", "Admin") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "Role", "Admin" } };
        var placeholders = new List<PlaceholderNameAndValue>();

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Role"))
            .Returns(new OkResponse<List<string>>(new List<string> { "Admin" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithNonMatchingStaticClaim_ReturnsError()
    {
        // Arrange
        var claims = new[] { new Claim("Role", "User") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "Role", "Admin" } };
        var placeholders = new List<PlaceholderNameAndValue>();

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Role"))
            .Returns(new OkResponse<List<string>>(new List<string> { "User" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is ClaimValueNotAuthorizedError);
    }

    [Fact]
    public void Authorize_WhenClaimsParserReturnsError_ReturnsError()
    {
        // Arrange
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
        var routeClaimsRequirement = new Dictionary<string, string> { { "Role", "Admin" } };
        var placeholders = new List<PlaceholderNameAndValue>();

        var error = new CannotFindClaimError("Cannot find claim for key: Role");
        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Role"))
            .Returns(new ErrorResponse<List<string>>(error));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithNullClaimValues_ReturnsUserDoesNotHaveClaimError()
    {
        // Arrange
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
        var routeClaimsRequirement = new Dictionary<string, string> { { "Role", "Admin" } };
        var placeholders = new List<PlaceholderNameAndValue>();

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Role"))
            .Returns(new OkResponse<List<string>>(null));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is UserDoesNotHaveClaimError);
    }

    [Fact]
    public void Authorize_WithDynamicClaimValue_AndMatchingPlaceholder_ReturnsOk()
    {
        // Arrange
        var claims = new[] { new Claim("UserId", "123") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "UserId", "{userId}" } };
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{userId}", "123")
        };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "UserId"))
            .Returns(new OkResponse<List<string>>(new List<string> { "123" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithDynamicClaimValue_AndNonMatchingPlaceholder_ReturnsError()
    {
        // Arrange
        var claims = new[] { new Claim("UserId", "456") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "UserId", "{userId}" } };
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{userId}", "123")
        };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "UserId"))
            .Returns(new OkResponse<List<string>>(new List<string> { "456" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is ClaimValueNotAuthorizedError);
    }

    [Fact]
    public void Authorize_WithDynamicClaimValue_AndNoMatchingPlaceholder_ReturnsConfigError()
    {
        // Arrange
        var claims = new[] { new Claim("UserId", "123") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "UserId", "{userId}" } };
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{otherPlaceholder}", "value")
        };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "UserId"))
            .Returns(new OkResponse<List<string>>(new List<string> { "123" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is ClaimValueNotAuthorizedError);
        result.Errors[0].Message.Should().Contain("config error");
    }

    [Fact]
    public void Authorize_WithDynamicClaimValue_AndAmbiguousPlaceholders_ReturnsConfigError()
    {
        // Arrange
        var claims = new[] { new Claim("UserId", "123") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "UserId", "{userId}" } };
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{userId}", "123"),
            new PlaceholderNameAndValue("{userId}", "456")
        };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "UserId"))
            .Returns(new OkResponse<List<string>>(new List<string> { "123" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is ClaimValueNotAuthorizedError);
        result.Errors[0].Message.Should().Contain("config error");
        result.Errors[0].Message.Should().Contain("ambiguous");
    }

    [Fact]
    public void Authorize_WithMultipleClaimsRequirements_AllMatch_ReturnsOk()
    {
        // Arrange
        var claims = new[]
        {
            new Claim("Role", "Admin"),
            new Claim("Department", "IT")
        };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string>
        {
            { "Role", "Admin" },
            { "Department", "IT" }
        };
        var placeholders = new List<PlaceholderNameAndValue>();

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Role"))
            .Returns(new OkResponse<List<string>>(new List<string> { "Admin" }));
        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Department"))
            .Returns(new OkResponse<List<string>>(new List<string> { "IT" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithMultipleClaimsRequirements_OneDoesNotMatch_ReturnsError()
    {
        // Arrange
        var claims = new[]
        {
            new Claim("Role", "Admin"),
            new Claim("Department", "Finance")
        };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string>
        {
            { "Role", "Admin" },
            { "Department", "IT" }
        };
        var placeholders = new List<PlaceholderNameAndValue>();

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Role"))
            .Returns(new OkResponse<List<string>>(new List<string> { "Admin" }));
        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Department"))
            .Returns(new OkResponse<List<string>>(new List<string> { "Finance" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithMultipleClaimValues_AndOneMatches_ReturnsOk()
    {
        // Arrange
        var claims = new[]
        {
            new Claim("Role", "User"),
            new Claim("Role", "Admin")
        };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "Role", "Admin" } };
        var placeholders = new List<PlaceholderNameAndValue>();

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Role"))
            .Returns(new OkResponse<List<string>>(new List<string> { "User", "Admin" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithEmptyPlaceholdersList_AndStaticClaim_ReturnsOk()
    {
        // Arrange
        var claims = new[] { new Claim("Scope", "read") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "Scope", "read" } };
        var placeholders = new List<PlaceholderNameAndValue>();

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "Scope"))
            .Returns(new OkResponse<List<string>>(new List<string> { "read" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithDynamicClaim_MatchingValue_WithMultipleUserClaims_ReturnsOk()
    {
        // Arrange
        var claims = new[]
        {
            new Claim("TenantId", "tenant-a"),
            new Claim("TenantId", "tenant-b")
        };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeClaimsRequirement = new Dictionary<string, string> { { "TenantId", "{tenantId}" } };
        var placeholders = new List<PlaceholderNameAndValue>
        {
            new PlaceholderNameAndValue("{tenantId}", "tenant-b")
        };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), "TenantId"))
            .Returns(new OkResponse<List<string>>(new List<string> { "tenant-a", "tenant-b" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeClaimsRequirement, placeholders);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }
}
