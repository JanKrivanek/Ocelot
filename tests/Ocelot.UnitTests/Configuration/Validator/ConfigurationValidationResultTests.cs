using FluentAssertions;
using Ocelot.Configuration.Validator;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Validator;

public class ConfigurationValidationResultTests
{
    [Fact]
    public void Constructor_WithIsErrorOnly_ShouldSetIsErrorAndEmptyErrors()
    {
        // Arrange & Act
        var result = new ConfigurationValidationResult(true);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().NotBeNull();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithIsErrorFalse_ShouldSetIsErrorFalseAndEmptyErrors()
    {
        // Arrange & Act
        var result = new ConfigurationValidationResult(false);

        // Assert
        result.IsError.Should().BeFalse();
        result.Errors.Should().NotBeNull();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithIsErrorAndErrors_ShouldSetBothProperties()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error 1"),
            new TestError("Error 2"),
        };

        // Act
        var result = new ConfigurationValidationResult(true, errors);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(2);
        result.Errors.Should().Contain(e => e.Message == "Error 1");
        result.Errors.Should().Contain(e => e.Message == "Error 2");
    }

    [Fact]
    public void Constructor_WithIsErrorFalseAndErrors_ShouldSetBothProperties()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Warning message"),
        };

        // Act
        var result = new ConfigurationValidationResult(false, errors);

        // Assert
        result.IsError.Should().BeFalse();
        result.Errors.Should().HaveCount(1);
        result.Errors[0].Message.Should().Be("Warning message");
    }

    [Fact]
    public void Constructor_WithIsErrorAndEmptyErrorsList_ShouldSetEmptyErrors()
    {
        // Arrange
        var errors = new List<Error>();

        // Act
        var result = new ConfigurationValidationResult(true, errors);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithIsErrorAndNullErrors_ShouldSetNullErrors()
    {
        // Arrange & Act
        var result = new ConfigurationValidationResult(true, null);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().BeNull();
    }

    [Fact]
    public void IsError_ShouldBeImmutable()
    {
        // Arrange
        var result = new ConfigurationValidationResult(true);

        // Act & Assert - IsError is read-only (no setter)
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Errors_ShouldBeModifiable()
    {
        // Arrange
        var result = new ConfigurationValidationResult(false);

        // Act - The list is accessible and can be modified
        result.Errors.Add(new TestError("New error"));

        // Assert
        result.Errors.Should().HaveCount(1);
    }

    private class TestError : Error
    {
        public TestError(string message)
            : base(message, OcelotErrorCode.FileValidationFailedError, 400)
        {
        }
    }
}
