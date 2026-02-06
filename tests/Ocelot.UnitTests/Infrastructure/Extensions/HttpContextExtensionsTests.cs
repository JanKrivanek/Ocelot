using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Ocelot.Infrastructure.Extensions;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.Extensions;

/// <summary>
/// Tests for the HttpContextExtensions class.
/// </summary>
public class HttpContextExtensionsTests
{
    #region IsOptionsMethod Tests

    [Fact]
    public void IsOptionsMethod_WhenRequestIsOptions_ShouldReturnTrue()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Options.Method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsOptionsLowercase_ShouldReturnTrue()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = "options";

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsOptionsMixedCase_ShouldReturnTrue()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = "OpTiOnS";

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsGet_ShouldReturnFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Get.Method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsPost_ShouldReturnFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Post.Method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsPut_ShouldReturnFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Put.Method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsDelete_ShouldReturnFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Delete.Method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsPatch_ShouldReturnFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Patch.Method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsOptionsMethod_WhenRequestIsHead_ShouldReturnFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethod.Head.Method;

        // Act
        var result = context.IsOptionsMethod();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsOptionsMethod_DelegatesCorrectlyToHttpRequestExtension()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Method = "OPTIONS";

        // Act - Both extensions should agree
        var contextResult = context.IsOptionsMethod();
        var requestResult = context.Request.IsOptionsMethod();

        // Assert
        contextResult.Should().Be(requestResult);
    }

    #endregion
}
