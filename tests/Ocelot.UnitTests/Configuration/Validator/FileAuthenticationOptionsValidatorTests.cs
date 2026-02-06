using FluentAssertions;
using FluentValidation.TestHelper;
using Microsoft.AspNetCore.Authentication;
using Moq;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class FileAuthenticationOptionsValidatorTests
{
    private readonly Mock<IAuthenticationSchemeProvider> _authSchemeProvider;
    private readonly FileAuthenticationOptionsValidator _validator;

    public FileAuthenticationOptionsValidatorTests()
    {
        _authSchemeProvider = new Mock<IAuthenticationSchemeProvider>();
        _validator = new FileAuthenticationOptionsValidator(_authSchemeProvider.Object);
    }

    [Fact]
    public async Task ValidateAsync_WithNoAuthenticationProviders_ShouldBeValid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = null,
            AuthenticationProviderKeys = null,
        };

        SetupAuthSchemes(new List<string>());

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithEmptyAuthenticationProviderKey_AndEmptyKeys_ShouldBeValid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = string.Empty,
            AuthenticationProviderKeys = Array.Empty<string>(),
        };

        SetupAuthSchemes(new List<string>());

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithValidPrimaryAuthenticationProviderKey_ShouldBeValid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "Bearer",
            AuthenticationProviderKeys = null,
        };

        SetupAuthSchemes(new List<string> { "Bearer", "Cookie" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidPrimaryAuthenticationProviderKey_ShouldBeInvalid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "InvalidScheme",
            AuthenticationProviderKeys = null,
        };

        SetupAuthSchemes(new List<string> { "Bearer", "Cookie" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("unsupported authentication provider"));
    }

    [Fact]
    public async Task ValidateAsync_WithValidAuthenticationProviderKeys_ShouldBeValid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = null,
            AuthenticationProviderKeys = new[] { "Bearer", "Cookie" },
        };

        SetupAuthSchemes(new List<string> { "Bearer", "Cookie", "OAuth" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithPartiallyInvalidAuthenticationProviderKeys_ShouldBeInvalid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = null,
            AuthenticationProviderKeys = new[] { "Bearer", "InvalidScheme" },
        };

        SetupAuthSchemes(new List<string> { "Bearer", "Cookie" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithAllInvalidAuthenticationProviderKeys_ShouldBeInvalid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = null,
            AuthenticationProviderKeys = new[] { "Invalid1", "Invalid2" },
        };

        SetupAuthSchemes(new List<string> { "Bearer", "Cookie" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithPrimaryKeySet_ShouldPrioritizePrimaryKey()
    {
        // Arrange - Primary key is valid, array keys are invalid
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "Bearer",
            AuthenticationProviderKeys = new[] { "Invalid1", "Invalid2" },
        };

        SetupAuthSchemes(new List<string> { "Bearer" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert - Should be valid because primary key takes precedence
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithWhitespacePrimaryKey_AndValidKeys_ShouldUseKeys()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "   ",
            AuthenticationProviderKeys = new[] { "Bearer" },
        };

        SetupAuthSchemes(new List<string> { "Bearer" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_ErrorMessage_ShouldMentionAuthenticationOptions()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "InvalidScheme",
        };

        SetupAuthSchemes(new List<string> { "Bearer" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains(nameof(FileRoute.AuthenticationOptions)));
    }

    [Theory]
    [InlineData("Bearer")]
    [InlineData("Cookies")]
    [InlineData("OAuth")]
    [InlineData("JWT")]
    [InlineData("CustomScheme")]
    public async Task ValidateAsync_WithSingleValidScheme_ShouldBeValid(string scheme)
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = scheme,
        };

        SetupAuthSchemes(new List<string> { scheme });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithCaseSensitiveScheme_ShouldRespectCase()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "bearer", // lowercase
        };

        SetupAuthSchemes(new List<string> { "Bearer" }); // uppercase

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithEmptySchemesList_AndValidPrimaryKey_ShouldBeValid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "Bearer",
            AuthenticationProviderKeys = Array.Empty<string>(),
        };

        SetupAuthSchemes(new List<string> { "Bearer" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithSingleProviderKey_InArray_ShouldBeValid()
    {
        // Arrange
        var options = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = null,
            AuthenticationProviderKeys = new[] { "Bearer" },
        };

        SetupAuthSchemes(new List<string> { "Bearer", "Cookie" });

        // Act
        var result = await _validator.ValidateAsync(options);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    private void SetupAuthSchemes(List<string> schemeNames)
    {
        var schemes = schemeNames
            .Select(name => new AuthenticationScheme(name, name, typeof(TestAuthHandler)))
            .ToList();

        _authSchemeProvider
            .Setup(x => x.GetAllSchemesAsync())
            .ReturnsAsync(schemes);
    }

    // Dummy handler type for creating AuthenticationScheme instances
    private class TestAuthHandler : IAuthenticationHandler
    {
        public Task<AuthenticateResult> AuthenticateAsync() => throw new NotImplementedException();
        public Task ChallengeAsync(AuthenticationProperties properties) => throw new NotImplementedException();
        public Task ForbidAsync(AuthenticationProperties properties) => throw new NotImplementedException();
        public Task InitializeAsync(AuthenticationScheme scheme, Microsoft.AspNetCore.Http.HttpContext context) => throw new NotImplementedException();
    }
}
