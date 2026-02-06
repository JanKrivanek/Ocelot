using FluentAssertions;
using FluentValidation;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class HostAndPortValidatorTests
{
    private readonly HostAndPortValidator _validator;

    public HostAndPortValidatorTests()
    {
        _validator = new HostAndPortValidator();
    }

    [Fact]
    public void Validate_WithValidHostAndPort_ShouldBeValid()
    {
        // Arrange
        var hostAndPort = new FileHostAndPort
        {
            Host = "localhost",
            Port = 8080,
        };

        // Act
        var result = _validator.Validate(hostAndPort);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_WithEmptyHost_ShouldBeInvalid()
    {
        // Arrange
        var hostAndPort = new FileHostAndPort
        {
            Host = string.Empty,
            Port = 8080,
        };

        // Act
        var result = _validator.Validate(hostAndPort);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].ErrorMessage.Should().Contain("When not using service discovery Host must be set");
    }

    [Fact]
    public void Validate_WithNullHost_ShouldBeInvalid()
    {
        // Arrange
        var hostAndPort = new FileHostAndPort
        {
            Host = null,
            Port = 80,
        };

        // Act
        var result = _validator.Validate(hostAndPort);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].ErrorMessage.Should().Contain("When not using service discovery Host must be set");
    }

    [Fact]
    public void Validate_WithWhitespaceOnlyHost_ShouldBeInvalid()
    {
        // Arrange
        var hostAndPort = new FileHostAndPort
        {
            Host = "   ",
            Port = 443,
        };

        // Act
        var result = _validator.Validate(hostAndPort);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("192.168.1.1")]
    [InlineData("example.com")]
    [InlineData("api.example.com")]
    [InlineData("my-service")]
    [InlineData("10.0.0.1")]
    public void Validate_WithVariousValidHosts_ShouldBeValid(string host)
    {
        // Arrange
        var hostAndPort = new FileHostAndPort
        {
            Host = host,
            Port = 80,
        };

        // Act
        var result = _validator.Validate(hostAndPort);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(80)]
    [InlineData(443)]
    [InlineData(8080)]
    [InlineData(65535)]
    public void Validate_WithValidHost_AndVariousPorts_ShouldBeValid(int port)
    {
        // Arrange
        var hostAndPort = new FileHostAndPort
        {
            Host = "localhost",
            Port = port,
        };

        // Act
        var result = _validator.Validate(hostAndPort);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ErrorMessage_ShouldMentionDownstreamHostAndPorts()
    {
        // Arrange
        var hostAndPort = new FileHostAndPort
        {
            Host = string.Empty,
            Port = 80,
        };

        // Act
        var result = _validator.Validate(hostAndPort);

        // Assert
        result.Errors[0].ErrorMessage.Should().Contain("DownstreamHostAndPorts");
    }
}
