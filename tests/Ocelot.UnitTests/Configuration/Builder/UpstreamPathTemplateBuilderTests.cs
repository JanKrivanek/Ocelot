using FluentAssertions;
using Ocelot.Configuration.Builder;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Builder;

/// <summary>
/// Tests for <see cref="UpstreamPathTemplateBuilder"/>.
/// </summary>
public class UpstreamPathTemplateBuilderTests
{
    [Fact]
    public void Build_WithAllProperties_ReturnsCorrectUpstreamPathTemplate()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithTemplate("/api/products/{id}")
            .WithPriority(1)
            .WithContainsQueryString(true)
            .WithOriginalValue("/api/products/{id}?query=value")
            .Build();

        // Assert
        result.Template.Should().Be("/api/products/{id}");
        result.Priority.Should().Be(1);
        result.ContainsQueryString.Should().BeTrue();
        result.OriginalValue.Should().Be("/api/products/{id}?query=value");
    }

    [Fact]
    public void Build_WithDefaultValues_ReturnsDefaultUpstreamPathTemplate()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder.Build();

        // Assert
        result.Template.Should().BeNull();
        result.Priority.Should().Be(0);
        result.ContainsQueryString.Should().BeFalse();
        result.OriginalValue.Should().BeNull();
    }

    [Fact]
    public void WithTemplate_SetsTemplate()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithTemplate("/api/test")
            .Build();

        // Assert
        result.Template.Should().Be("/api/test");
    }

    [Fact]
    public void WithTemplate_WithNull_SetsNullTemplate()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithTemplate(null)
            .Build();

        // Assert
        result.Template.Should().BeNull();
    }

    [Fact]
    public void WithTemplate_WithEmpty_SetsEmptyTemplate()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithTemplate(string.Empty)
            .Build();

        // Assert
        result.Template.Should().BeEmpty();
    }

    [Fact]
    public void WithPriority_SetsPriority()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithPriority(5)
            .Build();

        // Assert
        result.Priority.Should().Be(5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void WithPriority_WithVariousValues_SetsPriorityCorrectly(int priority)
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithPriority(priority)
            .Build();

        // Assert
        result.Priority.Should().Be(priority);
    }

    [Fact]
    public void WithContainsQueryString_True_SetsContainsQueryStringTrue()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithContainsQueryString(true)
            .Build();

        // Assert
        result.ContainsQueryString.Should().BeTrue();
    }

    [Fact]
    public void WithContainsQueryString_False_SetsContainsQueryStringFalse()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithContainsQueryString(false)
            .Build();

        // Assert
        result.ContainsQueryString.Should().BeFalse();
    }

    [Fact]
    public void WithOriginalValue_SetsOriginalValue()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithOriginalValue("/api/products")
            .Build();

        // Assert
        result.OriginalValue.Should().Be("/api/products");
    }

    [Fact]
    public void WithOriginalValue_WithNull_SetsNullOriginalValue()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result = builder
            .WithOriginalValue(null)
            .Build();

        // Assert
        result.OriginalValue.Should().BeNull();
    }

    [Fact]
    public void Builder_ReturnsItself_ForFluentChaining()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act & Assert - verify builder returns itself for each method
        builder.WithTemplate("/api/test").Should().BeSameAs(builder);
        builder.WithPriority(1).Should().BeSameAs(builder);
        builder.WithContainsQueryString(true).Should().BeSameAs(builder);
        builder.WithOriginalValue("/api/test").Should().BeSameAs(builder);
    }

    [Fact]
    public void Build_CalledMultipleTimes_ReturnsNewInstancesEachTime()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder()
            .WithTemplate("/api/test")
            .WithPriority(1);

        // Act
        var result1 = builder.Build();
        var result2 = builder.Build();

        // Assert
        result1.Should().NotBeSameAs(result2);
        result1.Template.Should().Be(result2.Template);
        result1.Priority.Should().Be(result2.Priority);
    }

    [Fact]
    public void Builder_CanBeReuseForDifferentConfigurations()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();

        // Act
        var result1 = builder
            .WithTemplate("/api/v1")
            .WithPriority(1)
            .Build();

        var result2 = builder
            .WithTemplate("/api/v2")
            .WithPriority(2)
            .Build();

        // Assert
        // Note: Builder reuse means the same instance, so result2 has the new values
        result2.Template.Should().Be("/api/v2");
        result2.Priority.Should().Be(2);
    }

    [Fact]
    public void Build_WithComplexTemplate_SetsTemplateCorrectly()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();
        var complexTemplate = "/api/{version}/products/{productId}/reviews/{reviewId}";

        // Act
        var result = builder
            .WithTemplate(complexTemplate)
            .Build();

        // Assert
        result.Template.Should().Be(complexTemplate);
    }

    [Fact]
    public void Build_WithCatchAllTemplate_SetsTemplateCorrectly()
    {
        // Arrange
        var builder = new UpstreamPathTemplateBuilder();
        var catchAllTemplate = "/api/{everything}";

        // Act
        var result = builder
            .WithTemplate(catchAllTemplate)
            .Build();

        // Assert
        result.Template.Should().Be(catchAllTemplate);
    }
}
