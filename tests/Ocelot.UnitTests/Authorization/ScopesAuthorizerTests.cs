using FluentAssertions;
using Moq;
using Ocelot.Authorization;
using Ocelot.Infrastructure.Claims;
using Ocelot.Responses;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.Authorization;

/// <summary>
/// Tests for <see cref="ScopesAuthorizer"/>.
/// </summary>
public class ScopesAuthorizerTests
{
    private readonly Mock<IClaimsParser> _mockClaimsParser;
    private readonly ScopesAuthorizer _authorizer;

    public ScopesAuthorizerTests()
    {
        _mockClaimsParser = new Mock<IClaimsParser>();
        _authorizer = new ScopesAuthorizer(_mockClaimsParser.Object);
    }

    [Fact]
    public void ScopeClaim_ReturnsScope()
    {
        // Act
        var result = _authorizer.ScopeClaim;

        // Assert
        result.Should().Be("scope");
    }

    [Fact]
    public void Authorize_WithNullRouteAllowedScopes_ReturnsOk()
    {
        // Arrange
        var claimsPrincipal = new ClaimsPrincipal();

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, null);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithEmptyRouteAllowedScopes_ReturnsOk()
    {
        // Arrange
        var claimsPrincipal = new ClaimsPrincipal();
        var routeAllowedScopes = new List<string>();

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WhenClaimsParserReturnsError_ReturnsError()
    {
        // Arrange
        var claimsPrincipal = new ClaimsPrincipal();
        var routeAllowedScopes = new List<string> { "read" };

        var error = new CannotFindClaimError("Cannot find claim for key: scope");
        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new ErrorResponse<List<string>>(error));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithMatchingScope_ReturnsOk()
    {
        // Arrange
        var claims = new[] { new Claim("scope", "read") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "read" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "read" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithNoMatchingScope_ReturnsError()
    {
        // Arrange
        var claims = new[] { new Claim("scope", "write") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "read" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "write" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is ScopeNotAuthorizedError);
    }

    [Fact]
    public void Authorize_WithMultipleUserScopes_AndOneMatches_ReturnsOk()
    {
        // Arrange
        var claims = new[]
        {
            new Claim("scope", "write"),
            new Claim("scope", "read")
        };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "read" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "write", "read" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithMultipleAllowedScopes_AndOneMatches_ReturnsOk()
    {
        // Arrange
        var claims = new[] { new Claim("scope", "read") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "read", "write", "admin" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "read" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithSpaceSeparatedScopes_ParsesCorrectly()
    {
        // Arrange
        // Some providers return scopes as a single space-separated string
        var claims = new[] { new Claim("scope", "read write admin") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "write" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "read write admin" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithSpaceSeparatedScopes_AndNoMatch_ReturnsError()
    {
        // Arrange
        var claims = new[] { new Claim("scope", "read write") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "admin" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "read write" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is ScopeNotAuthorizedError);
    }

    [Fact]
    public void Authorize_WithMultipleScopeClaims_NotSpaceSeparated_ReturnsOk()
    {
        // Arrange
        // Some providers return scopes as separate claims
        var claims = new[]
        {
            new Claim("scope", "read"),
            new Claim("scope", "write")
        };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "write" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "read", "write" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_WithEmptyUserScopes_ReturnsError()
    {
        // Arrange
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
        var routeAllowedScopes = new List<string> { "read" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string>()));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e is ScopeNotAuthorizedError);
    }

    [Fact]
    public void Authorize_WithSpaceSeparatedScopes_AndMultipleSpaces_ParsesCorrectly()
    {
        // Arrange
        // Test handling of multiple spaces (edge case)
        var claims = new[] { new Claim("scope", "read  write   admin") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "admin" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "read  write   admin" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeTrue();
    }

    [Fact]
    public void Authorize_ErrorMessage_ContainsUserScopesAndAllowedScopes()
    {
        // Arrange
        var claims = new[] { new Claim("scope", "read") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "write", "admin" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "read" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        result.IsError.Should().BeTrue();
        var error = result.Errors[0];
        error.Message.Should().Contain("read"); // user scope
        error.Message.Should().Contain("write"); // allowed scope
        error.Message.Should().Contain("admin"); // allowed scope
    }

    [Fact]
    public void Authorize_WithCaseSensitiveScopes_ReturnsCorrectResult()
    {
        // Arrange
        // Note: Scope matching should be case-sensitive by default
        var claims = new[] { new Claim("scope", "Read") };
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(claims));
        var routeAllowedScopes = new List<string> { "read" };

        _mockClaimsParser
            .Setup(x => x.GetValuesByClaimType(It.IsAny<IEnumerable<Claim>>(), ScopesAuthorizer.Scope))
            .Returns(new OkResponse<List<string>>(new List<string> { "Read" }));

        // Act
        var result = _authorizer.Authorize(claimsPrincipal, routeAllowedScopes);

        // Assert
        // Case-sensitive comparison means Read != read
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void SpaceChar_IsCorrectValue()
    {
        // Assert
        ScopesAuthorizer.SpaceChar.Should().Be((char)32);
    }
}
