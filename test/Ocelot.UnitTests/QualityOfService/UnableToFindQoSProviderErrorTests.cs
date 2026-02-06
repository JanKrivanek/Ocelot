using FluentAssertions;
using Ocelot.QualityOfService;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.QualityOfService;

public class UnableToFindQoSProviderErrorTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithMessage_ShouldSetMessageProperty()
    {
        // Arrange
        var message = "could not find qosProvider for httplocalhost:5000/api/test";

        // Act
        var error = new UnableToFindQoSProviderError(message);

        // Assert
        error.Message.Should().Be(message);
    }

    [Fact]
    public void Constructor_ShouldSetCorrectErrorCode()
    {
        // Arrange & Act
        var error = new UnableToFindQoSProviderError("test message");

        // Assert
        error.Code.Should().Be(OcelotErrorCode.UnableToFindQoSProviderError);
    }

    [Fact]
    public void Constructor_ShouldSetHttpStatusCodeTo404()
    {
        // Arrange & Act
        var error = new UnableToFindQoSProviderError("test message");

        // Assert
        error.HttpStatusCode.Should().Be(404);
    }

    [Fact]
    public void Constructor_WithEmptyMessage_ShouldSetEmptyMessage()
    {
        // Arrange & Act
        var error = new UnableToFindQoSProviderError(string.Empty);

        // Assert
        error.Message.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithNullMessage_ShouldSetNullMessage()
    {
        // Arrange & Act
        var error = new UnableToFindQoSProviderError(null);

        // Assert
        error.Message.Should().BeNull();
    }

    #endregion

    #region Inheritance Tests

    [Fact]
    public void UnableToFindQoSProviderError_ShouldInheritFromError()
    {
        // Arrange & Act
        var error = new UnableToFindQoSProviderError("test");

        // Assert
        error.Should().BeAssignableTo<Error>();
    }

    #endregion

    #region Message Content Tests

    [Fact]
    public void Constructor_WithRouteDetails_ShouldContainRouteInMessage()
    {
        // Arrange
        var message = "could not find qosProvider for https://api.example.com/products/123";

        // Act
        var error = new UnableToFindQoSProviderError(message);

        // Assert
        error.Message.Should().Contain("https://api.example.com/products/123");
    }

    [Theory]
    [InlineData("http")]
    [InlineData("https")]
    [InlineData("ws")]
    [InlineData("wss")]
    public void Constructor_WithVariousSchemes_ShouldContainSchemeInMessage(string scheme)
    {
        // Arrange
        var message = $"could not find qosProvider for {scheme}://localhost/api";

        // Act
        var error = new UnableToFindQoSProviderError(message);

        // Assert
        error.Message.Should().Contain(scheme);
    }

    [Theory]
    [InlineData("/api/v1/users")]
    [InlineData("/products/{id}")]
    [InlineData("/orders")]
    public void Constructor_WithVariousPaths_ShouldContainPathInMessage(string path)
    {
        // Arrange
        var message = $"could not find qosProvider for http://localhost{path}";

        // Act
        var error = new UnableToFindQoSProviderError(message);

        // Assert
        error.Message.Should().Contain(path);
    }

    #endregion
}
