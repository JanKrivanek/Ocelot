using FluentAssertions;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Values;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="UpstreamHeaderTemplatePatternCreator"/> class.
/// </summary>
public class UpstreamHeaderTemplatePatternCreatorTests
{
    private readonly UpstreamHeaderTemplatePatternCreator _creator;

    public UpstreamHeaderTemplatePatternCreatorTests()
    {
        _creator = new UpstreamHeaderTemplatePatternCreator();
    }

    [Fact]
    public void Create_WithSimpleHeaderTemplate_ShouldReturnCorrectPattern()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "CustomValue" },
        };

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result.Should().HaveCount(1);
        result.Should().ContainKey("X-Custom-Header");
        result["X-Custom-Header"].Template.Should().Contain("CustomValue");
        result["X-Custom-Header"].OriginalValue.Should().Be("CustomValue");
    }

    [Fact]
    public void Create_WithPlaceholder_ShouldReplacePlaceholderWithNamedGroup()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "Value-{header:id}" },
        };

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result.Should().HaveCount(1);
        result["X-Custom-Header"].Template.Should().Contain("(?<id>.+)");
    }

    [Fact]
    public void Create_WithMultiplePlaceholders_ShouldReplaceAllPlaceholders()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "{header:tenant}-{header:version}" },
        };

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result.Should().HaveCount(1);
        result["X-Custom-Header"].Template.Should().Contain("(?<tenant>.+)");
        result["X-Custom-Header"].Template.Should().Contain("(?<version>.+)");
    }

    [Fact]
    public void Create_WithCaseSensitiveRoute_ShouldNotAddIgnoreCaseFlag()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "CustomValue" },
        };

        // Act
        var result = _creator.Create(headerTemplates, true);

        // Assert
        result["X-Custom-Header"].Template.Should().NotContain("(?i)");
    }

    [Fact]
    public void Create_WithCaseInsensitiveRoute_ShouldAddIgnoreCaseFlag()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "CustomValue" },
        };

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result["X-Custom-Header"].Template.Should().Contain("(?i)");
    }

    [Fact]
    public void Create_WithEmptyDictionary_ShouldReturnEmptyDictionary()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>();

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithMultipleHeaders_ShouldReturnAllHeaders()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Header-1", "Value1" },
            { "X-Header-2", "Value2" },
            { "X-Header-3", "Value3" },
        };

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result.Should().HaveCount(3);
        result.Should().ContainKey("X-Header-1");
        result.Should().ContainKey("X-Header-2");
        result.Should().ContainKey("X-Header-3");
    }

    [Fact]
    public void Create_PatternShouldStartWithCaretAndEndWithDollar()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "CustomValue" },
        };

        // Act
        var result = _creator.Create(headerTemplates, true); // Case sensitive for simpler pattern

        // Assert
        result["X-Custom-Header"].Template.Should().StartWith("^");
        result["X-Custom-Header"].Template.Should().EndWith("$");
    }

    [Fact]
    public void Create_FromRouteUpstream_ShouldUseRouteProperties()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHeaderTemplates = new Dictionary<string, string>
            {
                { "X-Custom-Header", "CustomValue" },
            },
            RouteIsCaseSensitive = true,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().HaveCount(1);
        result["X-Custom-Header"].Template.Should().NotContain("(?i)"); // Case sensitive
    }

    [Fact]
    public void Create_ShouldPreserveOriginalValue()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "Original-{header:id}" },
        };

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result["X-Custom-Header"].OriginalValue.Should().Be("Original-{header:id}");
    }

    [Fact]
    public void Create_WithSpecialCharacters_ShouldHandleCorrectly()
    {
        // Arrange
        var headerTemplates = new Dictionary<string, string>
        {
            { "X-Custom-Header", "Value.With.Dots" },
        };

        // Act
        var result = _creator.Create(headerTemplates, false);

        // Assert
        result.Should().HaveCount(1);
        result["X-Custom-Header"].OriginalValue.Should().Be("Value.With.Dots");
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IUpstreamHeaderTemplatePatternCreator>();
    }
}
