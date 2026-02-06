using FluentAssertions;
using Ocelot.Configuration.File;
using Xunit;

namespace Ocelot.UnitTests.Configuration.File;

public class FileAuthenticationOptionsTests
{
    [Fact]
    public void DefaultConstructor_ShouldCreateInstance()
    {
        // Act
        var sut = new FileAuthenticationOptions();

        // Assert
        sut.Should().NotBeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldNotInitializeAllowedScopes()
    {
        // Act
        var sut = new FileAuthenticationOptions();

        // Assert
        sut.AllowedScopes.Should().BeNull();
    }

    [Fact]
    public void DefaultConstructor_ShouldNotInitializeAuthenticationProviderKeys()
    {
        // Act
        var sut = new FileAuthenticationOptions();

        // Assert
        sut.AuthenticationProviderKeys.Should().BeNull();
    }

    [Fact]
    public void AuthSchemeConstructor_ShouldSetAuthenticationProviderKeys()
    {
        // Act
        var sut = new FileAuthenticationOptions("Bearer");

        // Assert
        sut.AuthenticationProviderKeys.Should().NotBeNull();
        sut.AuthenticationProviderKeys.Should().HaveCount(1);
        sut.AuthenticationProviderKeys.Should().Contain("Bearer");
    }

    [Fact]
    public void CopyConstructor_ShouldCopyAllProperties()
    {
        // Arrange
        var original = new FileAuthenticationOptions
        {
            AllowAnonymous = true,
            AllowedScopes = new List<string> { "scope1", "scope2" },
            AuthenticationProviderKey = "legacy-key",
            AuthenticationProviderKeys = new[] { "key1", "key2" }
        };

        // Act
        var copy = new FileAuthenticationOptions(original);

        // Assert
        copy.AllowAnonymous.Should().Be(original.AllowAnonymous);
        copy.AllowedScopes.Should().BeEquivalentTo(original.AllowedScopes);
        copy.AuthenticationProviderKey.Should().Be(original.AuthenticationProviderKey);
        copy.AuthenticationProviderKeys.Should().BeEquivalentTo(original.AuthenticationProviderKeys);
    }

    [Fact]
    public void CopyConstructor_ShouldCreateDeepCopyOfAllowedScopes()
    {
        // Arrange
        var original = new FileAuthenticationOptions
        {
            AllowedScopes = new List<string> { "scope1", "scope2" },
            AuthenticationProviderKeys = new[] { "key1" } // Required to avoid null reference
        };

        // Act
        var copy = new FileAuthenticationOptions(original);
        original.AllowedScopes.Add("scope3");

        // Assert
        copy.AllowedScopes.Should().HaveCount(2);
        copy.AllowedScopes.Should().NotBeSameAs(original.AllowedScopes);
    }

    [Fact]
    public void CopyConstructor_ShouldCreateDeepCopyOfAuthenticationProviderKeys()
    {
        // Arrange
        var original = new FileAuthenticationOptions
        {
            AuthenticationProviderKeys = new[] { "key1", "key2" }
        };

        // Act
        var copy = new FileAuthenticationOptions(original);

        // Assert
        copy.AuthenticationProviderKeys.Should().NotBeSameAs(original.AuthenticationProviderKeys);
        copy.AuthenticationProviderKeys.Should().BeEquivalentTo(original.AuthenticationProviderKeys);
    }

    [Fact]
    public void CopyConstructor_ShouldHandleNullAllowedScopes()
    {
        // Arrange
        var original = new FileAuthenticationOptions
        {
            AllowedScopes = null,
            AuthenticationProviderKeys = new[] { "key1" }
        };

        // Act
        var copy = new FileAuthenticationOptions(original);

        // Assert
        copy.AllowedScopes.Should().BeNull();
    }

    [Fact]
    public void CopyConstructor_ShouldThrowOnNull()
    {
        // Arrange
        FileAuthenticationOptions original = null;

        // Act
        Action act = () => new FileAuthenticationOptions(original);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AllowAnonymous_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileAuthenticationOptions();

        // Act
        sut.AllowAnonymous = true;

        // Assert
        sut.AllowAnonymous.Should().BeTrue();
    }

    [Fact]
    public void AllowAnonymous_ShouldSupportNull()
    {
        // Arrange
        var sut = new FileAuthenticationOptions { AllowAnonymous = true };

        // Act
        sut.AllowAnonymous = null;

        // Assert
        sut.AllowAnonymous.Should().BeNull();
    }

    [Fact]
    public void AllowedScopes_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileAuthenticationOptions();
        var scopes = new List<string> { "read", "write" };

        // Act
        sut.AllowedScopes = scopes;

        // Assert
        sut.AllowedScopes.Should().HaveCount(2);
        sut.AllowedScopes.Should().Contain("read");
        sut.AllowedScopes.Should().Contain("write");
    }

    [Fact]
    public void AuthenticationProviderKey_ShouldStoreAndRetrieveValue()
    {
        // Arrange
        var sut = new FileAuthenticationOptions();

        // Act
#pragma warning disable CS0618 // AuthenticationProviderKey is obsolete
        sut.AuthenticationProviderKey = "legacy-key";

        // Assert
        sut.AuthenticationProviderKey.Should().Be("legacy-key");
#pragma warning restore CS0618
    }

    [Fact]
    public void AuthenticationProviderKeys_ShouldStoreAndRetrieveValues()
    {
        // Arrange
        var sut = new FileAuthenticationOptions();

        // Act
        sut.AuthenticationProviderKeys = new[] { "Bearer", "OAuth" };

        // Assert
        sut.AuthenticationProviderKeys.Should().HaveCount(2);
        sut.AuthenticationProviderKeys.Should().Contain("Bearer");
        sut.AuthenticationProviderKeys.Should().Contain("OAuth");
    }

    [Fact]
    public void HasScheme_ShouldReturnTrue_WhenAuthenticationProviderKeysHasValues()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AuthenticationProviderKeys = new[] { "Bearer" }
        };

        // Assert
        sut.HasScheme.Should().BeTrue();
    }

    [Fact]
    public void HasScheme_ShouldReturnTrue_WhenAuthenticationProviderKeyHasValue()
    {
        // Arrange
#pragma warning disable CS0618 // AuthenticationProviderKey is obsolete
        var sut = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "legacy-key"
        };

        // Assert
        sut.HasScheme.Should().BeTrue();
#pragma warning restore CS0618
    }

    [Fact]
    public void HasScheme_ShouldReturnFalse_WhenNoSchemeSet()
    {
        // Arrange
        var sut = new FileAuthenticationOptions();

        // Assert
        sut.HasScheme.Should().BeFalse();
    }

    [Fact]
    public void HasScheme_ShouldReturnFalse_WhenKeysAreEmpty()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AuthenticationProviderKeys = new string[] { }
        };

        // Assert
        sut.HasScheme.Should().BeFalse();
    }

    [Fact]
    public void HasScheme_ShouldReturnFalse_WhenKeysContainOnlyEmptyStrings()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AuthenticationProviderKeys = new[] { "", " ", null }
        };

        // Assert
        sut.HasScheme.Should().BeFalse();
    }

    [Fact]
    public void HasScope_ShouldReturnTrue_WhenAllowedScopesHasValues()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AllowedScopes = new List<string> { "read" }
        };

        // Assert
        sut.HasScope.Should().BeTrue();
    }

    [Fact]
    public void HasScope_ShouldReturnFalse_WhenAllowedScopesIsNull()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AllowedScopes = null
        };

        // Assert
        sut.HasScope.Should().BeFalse();
    }

    [Fact]
    public void HasScope_ShouldReturnFalse_WhenAllowedScopesIsEmpty()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AllowedScopes = new List<string>()
        };

        // Assert
        sut.HasScope.Should().BeFalse();
    }

    [Fact]
    public void HasScope_ShouldReturnFalse_WhenAllowedScopesContainOnlyEmptyStrings()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AllowedScopes = new List<string> { "", " ", null }
        };

        // Assert
        sut.HasScope.Should().BeFalse();
    }

    [Fact]
    public void ToString_ShouldReturnFormattedString()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AllowAnonymous = true,
            AllowedScopes = new List<string> { "read", "write" },
            AuthenticationProviderKey = "legacy",
            AuthenticationProviderKeys = new[] { "Bearer", "OAuth" }
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().Contain("AllowAnonymous:True");
        result.Should().Contain("'read'");
        result.Should().Contain("'write'");
        result.Should().Contain("'legacy'");
        result.Should().Contain("'Bearer'");
        result.Should().Contain("'OAuth'");
    }

    [Fact]
    public void ToString_ShouldHandleNullValues()
    {
        // Arrange
        var sut = new FileAuthenticationOptions();

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().NotBeNull();
        result.Should().Contain("AllowAnonymous:False");
    }

    [Fact]
    public void ToString_ShouldHandleEmptyCollections()
    {
        // Arrange
        var sut = new FileAuthenticationOptions
        {
            AllowedScopes = new List<string>(),
            AuthenticationProviderKeys = new string[] { }
        };

        // Act
        var result = sut.ToString();

        // Assert
        result.Should().NotBeNull();
    }
}
