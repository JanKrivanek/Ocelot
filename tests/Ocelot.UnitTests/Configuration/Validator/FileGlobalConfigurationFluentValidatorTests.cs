using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Ocelot.QualityOfService;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class FileGlobalConfigurationFluentValidatorTests
{
    [Fact]
    public async Task ValidateAsync_WithEmptyGlobalConfiguration_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var globalConfig = new FileGlobalConfiguration();

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithValidAuthenticationOptions_ShouldBeValid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer" };
        var validator = CreateValidator(withQosHandler: false, authSchemes: authSchemes);
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKey = "Bearer",
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidAuthenticationOptions_ShouldBeInvalid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer" };
        var validator = CreateValidator(withQosHandler: false, authSchemes: authSchemes);
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKey = "InvalidScheme",
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("unsupported authentication provider"));
    }

    [Fact]
    public async Task ValidateAsync_WithQosEnabled_AndNoHandler_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 5000,
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("QosDelegatingHandlerDelegate"));
    }

    [Fact]
    public async Task ValidateAsync_WithQosEnabled_AndHandlerRegistered_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: true, authSchemes: new List<string>());
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 5000,
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithBothAuthAndQos_Valid_ShouldBeValid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer" };
        var validator = CreateValidator(withQosHandler: true, authSchemes: authSchemes);
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKey = "Bearer",
            },
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 5000,
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidAuthAndValidQos_ShouldBeInvalid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer" };
        var validator = CreateValidator(withQosHandler: true, authSchemes: authSchemes);
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKey = "InvalidScheme",
            },
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 5000,
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithValidAuthAndInvalidQos_ShouldBeInvalid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer" };
        var validator = CreateValidator(withQosHandler: false, authSchemes: authSchemes);
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKey = "Bearer",
            },
            QoSOptions = new FileGlobalQoSOptions
            {
                Timeout = 5000, // This requires a QoS handler
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithNullQoSOptions_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var globalConfig = new FileGlobalConfiguration
        {
            QoSOptions = null,
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithNullAuthenticationOptions_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = null,
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithMultipleAuthenticationProviderKeys_AllValid_ShouldBeValid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer", "Cookie", "OAuth" };
        var validator = CreateValidator(withQosHandler: false, authSchemes: authSchemes);
        var globalConfig = new FileGlobalConfiguration
        {
            AuthenticationOptions = new FileGlobalAuthenticationOptions
            {
                AuthenticationProviderKeys = new[] { "Bearer", "Cookie" },
            },
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithOtherGlobalSettings_ShouldIgnoreThemDuringValidation()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var globalConfig = new FileGlobalConfiguration
        {
            BaseUrl = "http://localhost",
            DownstreamScheme = "https",
            DownstreamHttpVersion = "2.0",
            RequestIdKey = "X-Request-Id",
        };

        // Act
        var result = await validator.ValidateAsync(globalConfig);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    private static FileGlobalConfigurationFluentValidator CreateValidator(bool withQosHandler, List<string> authSchemes)
    {
        var services = new ServiceCollection();

        if (withQosHandler)
        {
            QosDelegatingHandlerDelegate handler = (route, accessor, factory) => null;
            services.AddSingleton(handler);
        }

        // Setup authentication scheme provider
        var authSchemeProvider = new Mock<IAuthenticationSchemeProvider>();
        var schemes = authSchemes
            .Select(name => new AuthenticationScheme(name, name, typeof(TestAuthHandler)))
            .ToList();
        authSchemeProvider.Setup(x => x.GetAllSchemesAsync()).ReturnsAsync(schemes);
        services.AddSingleton(authSchemeProvider.Object);

        var serviceProvider = services.BuildServiceProvider();

        var qosValidator = new FileQoSOptionsFluentValidator(serviceProvider);
        var authValidator = new FileAuthenticationOptionsValidator(authSchemeProvider.Object);

        return new FileGlobalConfigurationFluentValidator(qosValidator, authValidator);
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
