using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Ocelot.QualityOfService;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class FileQoSOptionsFluentValidatorTests
{
    [Fact]
    public void Validate_WithNoQosSettings_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = null,
            MinimumThroughput = null,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithQosEnabledViaTimeout_AndNoHandlerRegistered_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = 5000,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("QosDelegatingHandlerDelegate"));
    }

    [Fact]
    public void Validate_WithQosEnabledViaMinimumThroughput_AndNoHandlerRegistered_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            MinimumThroughput = 5,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage.Contains("Ocelot.Provider.Polly"));
    }

    [Fact]
    public void Validate_WithQosEnabledViaTimeout_AndHandlerRegistered_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: true);
        var qosOptions = new FileQoSOptions
        {
            Timeout = 5000,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithQosEnabledViaMinimumThroughput_AndHandlerRegistered_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: true);
        var qosOptions = new FileQoSOptions
        {
            MinimumThroughput = 5,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithBothQosSettings_AndHandlerRegistered_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: true);
        var qosOptions = new FileQoSOptions
        {
            Timeout = 5000,
            MinimumThroughput = 5,
            BreakDuration = 10000,
            FailureRatio = 0.5,
            SamplingDuration = 60000,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithZeroTimeout_ShouldNotTriggerQos()
    {
        // Arrange - Zero timeout should not enable QoS
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = 0,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithZeroMinimumThroughput_ShouldNotTriggerQos()
    {
        // Arrange - Zero MinimumThroughput should not enable QoS
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            MinimumThroughput = 0,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithNegativeTimeout_ShouldNotTriggerQos()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = -1,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ErrorMessage_ShouldMentionMissingPackage()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = 5000,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.Errors[0].ErrorMessage.Should().Contain("services.AddPolly()");
    }

    [Fact]
    public void Validate_ErrorMessage_ShouldMentionRoute()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = 5000,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.Errors[0].ErrorMessage.Should().Contain("Route");
    }

    [Fact]
    public void Validate_ErrorMessage_ShouldMentionGlobalConfiguration()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = 5000,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.Errors[0].ErrorMessage.Should().Contain(nameof(FileConfiguration.GlobalConfiguration));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(5000)]
    [InlineData(30000)]
    public void Validate_WithPositiveTimeout_AndNoHandler_ShouldBeInvalid(int timeout)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            Timeout = timeout,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(100)]
    public void Validate_WithPositiveMinimumThroughput_AndNoHandler_ShouldBeInvalid(int throughput)
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            MinimumThroughput = throughput,
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithLegacyDurationOfBreak_ButNoActiveQos_ShouldBeValid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            DurationOfBreak = 10000, // Legacy property, but QoS not active
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithLegacyExceptionsAllowedBeforeBreaking_AndNoHandler_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            ExceptionsAllowedBeforeBreaking = 5, // Legacy property that enables QoS
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithLegacyTimeoutValue_AndNoHandler_ShouldBeInvalid()
    {
        // Arrange
        var validator = CreateValidator(withQosHandler: false);
        var qosOptions = new FileQoSOptions
        {
            TimeoutValue = 5000, // Legacy property that enables QoS
        };

        // Act
        var result = validator.Validate(qosOptions);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    private static FileQoSOptionsFluentValidator CreateValidator(bool withQosHandler)
    {
        var services = new ServiceCollection();

        if (withQosHandler)
        {
            QosDelegatingHandlerDelegate handler = (route, accessor, factory) => null;
            services.AddSingleton(handler);
        }

        var serviceProvider = services.BuildServiceProvider();
        return new FileQoSOptionsFluentValidator(serviceProvider);
    }
}
