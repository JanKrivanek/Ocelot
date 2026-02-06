using FluentAssertions;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.Provider.Consul.UnitTests;

public class UnableToSetConfigInConsulErrorTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithMessage_ShouldSetMessage()
    {
        // Arrange
        var message = "Test error message";

        // Act
        var error = new UnableToSetConfigInConsulError(message);

        // Assert
        error.Message.Should().Be(message);
    }

    [Fact]
    public void Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnableToSetConfigInConsulError("error");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnknownError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCodeToNotFound()
    {
        // Arrange & Act
        var error = new UnableToSetConfigInConsulError("error");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void Constructor_WithEmptyMessage_ShouldAllowEmptyMessage()
    {
        // Arrange & Act
        var error = new UnableToSetConfigInConsulError(string.Empty);

        // Assert
        error.Message.Should().BeEmpty();
    }

    [Fact]
    public void Error_ShouldInheritFromError()
    {
        // Arrange & Act
        var error = new UnableToSetConfigInConsulError("message");

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    #endregion
}
