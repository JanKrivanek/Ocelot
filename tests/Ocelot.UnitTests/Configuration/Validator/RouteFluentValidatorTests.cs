using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Ocelot.QualityOfService;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class RouteFluentValidatorTests
{
    #region DownstreamPathTemplate Tests

    [Fact]
    public async Task ValidateAsync_WithValidRoute_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithEmptyDownstreamPathTemplate_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamPathTemplate = string.Empty;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Downstream Path Template"));
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("cannot be empty"));
    }

    [Fact]
    public async Task ValidateAsync_WithDownstreamPathNotStartingWithSlash_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamPathTemplate = "api/values";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("doesnt start with forward slash"));
    }

    [Fact]
    public async Task ValidateAsync_WithDownstreamPathContainingDoubleSlash_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamPathTemplate = "/api//values";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("double forward slash"));
    }

    [Fact]
    public async Task ValidateAsync_WithDownstreamPathContainingHttpScheme_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamPathTemplate = "/http://localhost/api";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("contains scheme"));
    }

    [Fact]
    public async Task ValidateAsync_WithDownstreamPathContainingHttpsScheme_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamPathTemplate = "/https://localhost/api";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("contains scheme"));
    }

    #endregion

    #region UpstreamPathTemplate Tests

    [Fact]
    public async Task ValidateAsync_WithEmptyUpstreamPathTemplate_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.UpstreamPathTemplate = string.Empty;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Upstream Path Template"));
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("cannot be empty"));
    }

    [Fact]
    public async Task ValidateAsync_WithUpstreamPathNotStartingWithSlash_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.UpstreamPathTemplate = "api/values";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("doesnt start with forward slash"));
    }

    [Fact]
    public async Task ValidateAsync_WithUpstreamPathContainingDoubleSlash_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.UpstreamPathTemplate = "/api//values";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("double forward slash"));
    }

    [Fact]
    public async Task ValidateAsync_WithUpstreamPathContainingHttpScheme_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.UpstreamPathTemplate = "/http://localhost/api";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("contains scheme"));
    }

    #endregion

    #region RateLimitOptions Tests

    [Fact]
    public async Task ValidateAsync_WithRateLimitingEnabled_AndValidOptions_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 100,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithRateLimitingEnabled_AndZeroLimit_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = "1s",
            Limit = 0,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("RateLimitOptions.Limit"));
    }

    [Fact]
    public async Task ValidateAsync_WithRateLimitingEnabled_AndNegativeLimit_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = "1s",
            Limit = -1,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("negative or zero"));
    }

    [Fact]
    public async Task ValidateAsync_WithRateLimitingEnabled_AndEmptyPeriod_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = string.Empty,
            Limit = 100,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("RateLimitOptions.Period is empty"));
    }

    [Theory]
    [InlineData("1ms")]
    [InlineData("100ms")]
    [InlineData("1s")]
    [InlineData("30s")]
    [InlineData("1m")]
    [InlineData("5m")]
    [InlineData("1h")]
    [InlineData("24h")]
    [InlineData("1d")]
    [InlineData("7d")]
    public async Task ValidateAsync_WithRateLimitingEnabled_AndValidPeriod_ShouldBeValid(string period)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = period,
            Limit = 100,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("1x")]
    [InlineData("abc")]
    [InlineData("")]
    public async Task ValidateAsync_WithRateLimitingEnabled_AndInvalidPeriod_ShouldBeInvalid(string period)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = period,
            Limit = 100,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithRateLimitingDisabled_AndInvalidOptions_ShouldBeValid()
    {
        // Arrange - Invalid options but rate limiting is disabled
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = false,
            Period = "invalid",
            Limit = -1,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithNullLimit_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.RateLimitOptions = new FileRateLimitByHeaderRule
        {
            EnableRateLimiting = true,
            Period = "1s",
            Limit = null,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    #endregion

    #region DownstreamHostAndPorts Tests

    [Fact]
    public async Task ValidateAsync_WithEmptyDownstreamHostAndPorts_AndNoServiceName_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHostAndPorts = new List<FileHostAndPort>();
        route.ServiceName = null;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("DownstreamHostAndPorts"));
    }

    [Fact]
    public async Task ValidateAsync_WithEmptyDownstreamHostAndPorts_AndServiceName_ShouldBeValid()
    {
        // Arrange - Service discovery mode
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHostAndPorts = new List<FileHostAndPort>();
        route.ServiceName = "my-service";

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithEmptyHostInDownstreamHostAndPorts_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHostAndPorts = new List<FileHostAndPort>
        {
            new FileHostAndPort { Host = string.Empty, Port = 80 },
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Host must be set"));
    }

    [Fact]
    public async Task ValidateAsync_WithMultipleDownstreamHostAndPorts_AllValid_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHostAndPorts = new List<FileHostAndPort>
        {
            new FileHostAndPort { Host = "localhost", Port = 80 },
            new FileHostAndPort { Host = "localhost", Port = 8080 },
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithOneInvalidHostInMultiple_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHostAndPorts = new List<FileHostAndPort>
        {
            new FileHostAndPort { Host = "localhost", Port = 80 },
            new FileHostAndPort { Host = string.Empty, Port = 8080 },
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    #endregion

    #region DownstreamHttpVersion Tests

    [Theory]
    [InlineData("1.0")]
    [InlineData("1.1")]
    [InlineData("2.0")]
    [InlineData("2")]
    [InlineData("3.0")]
    public async Task ValidateAsync_WithValidDownstreamHttpVersion_ShouldBeValid(string version)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHttpVersion = version;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("v1.0")]
    [InlineData("1.0.1")]
    [InlineData("1..0")]
    public async Task ValidateAsync_WithInvalidDownstreamHttpVersion_ShouldBeInvalid(string version)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHttpVersion = version;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithEmptyDownstreamHttpVersion_ShouldBeValid()
    {
        // Arrange - Empty version skips validation
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHttpVersion = string.Empty;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    #endregion

    #region DownstreamHttpVersionPolicy Tests

    [Theory]
    [InlineData("RequestVersionExact")]
    [InlineData("RequestVersionOrHigher")]
    [InlineData("RequestVersionOrLower")]
    public async Task ValidateAsync_WithValidDownstreamHttpVersionPolicy_ShouldBeValid(string policy)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHttpVersionPolicy = policy;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("Exact")]
    [InlineData("REQUESTVERSIONEXACT")]
    public async Task ValidateAsync_WithInvalidDownstreamHttpVersionPolicy_ShouldBeInvalid(string policy)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHttpVersionPolicy = policy;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithEmptyDownstreamHttpVersionPolicy_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.DownstreamHttpVersionPolicy = string.Empty;

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    #endregion

    #region QoS Options Tests

    [Fact]
    public async Task ValidateAsync_WithQosEnabled_AndNoHandler_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.QoSOptions = new FileQoSOptions
        {
            Timeout = 5000,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("QosDelegatingHandlerDelegate"));
    }

    [Fact]
    public async Task ValidateAsync_WithQosEnabled_AndHandler_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: true, authSchemes: new List<string>());
        var route = CreateValidRoute();
        route.QoSOptions = new FileQoSOptions
        {
            Timeout = 5000,
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    #endregion

    #region Authentication Options Tests

    [Fact]
    public async Task ValidateAsync_WithValidAuthenticationOptions_ShouldBeValid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer" };
        var validator = CreateValidator(withQosHandler: false, authSchemes: authSchemes);
        var route = CreateValidRoute();
        route.AuthenticationOptions = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "Bearer",
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidAuthenticationOptions_ShouldBeInvalid()
    {
        // Arrange
        var authSchemes = new List<string> { "Bearer" };
        var validator = CreateValidator(withQosHandler: false, authSchemes: authSchemes);
        var route = CreateValidRoute();
        route.AuthenticationOptions = new FileAuthenticationOptions
        {
            AuthenticationProviderKey = "InvalidScheme",
        };

        // Act
        var result = await validator.ValidateAsync(route);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    #endregion

    #region Helper Methods

    private static FileRoute CreateValidRoute()
    {
        return new FileRoute
        {
            DownstreamPathTemplate = "/api/values",
            UpstreamPathTemplate = "/api/values",
            DownstreamHostAndPorts = new List<FileHostAndPort>
            {
                new FileHostAndPort { Host = "localhost", Port = 80 },
            },
        };
    }

    private static RouteFluentValidator CreateValidator(bool withQosHandler, List<string> authSchemes)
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

        var serviceProvider = services.BuildServiceProvider();

        var hostAndPortValidator = new HostAndPortValidator();
        var qosValidator = new FileQoSOptionsFluentValidator(serviceProvider);
        var authValidator = new FileAuthenticationOptionsValidator(authSchemeProvider.Object);

        return new RouteFluentValidator(hostAndPortValidator, qosValidator, authValidator);
    }

    // Dummy handler type for creating AuthenticationScheme instances
    private class TestAuthHandler : IAuthenticationHandler
    {
        public Task<AuthenticateResult> AuthenticateAsync() => throw new NotImplementedException();
        public Task ChallengeAsync(AuthenticationProperties properties) => throw new NotImplementedException();
        public Task ForbidAsync(AuthenticationProperties properties) => throw new NotImplementedException();
        public Task InitializeAsync(AuthenticationScheme scheme, Microsoft.AspNetCore.Http.HttpContext context) => throw new NotImplementedException();
    }

    #endregion
}
