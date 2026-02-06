using FluentAssertions;
using Moq;
using Ocelot.Cache;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="UpstreamTemplatePatternCreator"/> class.
/// </summary>
public class UpstreamTemplatePatternCreatorTests
{
    private readonly Mock<IOcelotCache<Regex>> _mockCache;
    private readonly UpstreamTemplatePatternCreator _creator;

    public UpstreamTemplatePatternCreatorTests()
    {
        _mockCache = new Mock<IOcelotCache<Regex>>();
        _creator = new UpstreamTemplatePatternCreator(_mockCache.Object);
    }

    [Fact]
    public void Create_WithSimplePath_ShouldReturnCorrectPattern()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().NotBeNull();
        result.Template.Should().Contain("/api/values");
        result.OriginalValue.Should().Be("/api/values");
        result.Priority.Should().Be(1);
    }

    [Fact]
    public void Create_WithPlaceholder_ShouldReplacePlaceholderWithRegex()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values/{id}",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        // The placeholder {id} should be replaced with a regex pattern
        // Either "[^/]+" for in-path placeholders or ".*" for end-of-path placeholders
        result.Template.Should().MatchRegex(@"\[\^/\]\+|\.?\*");
    }

    [Fact]
    public void Create_WithPlaceholderAtEnd_ShouldReplacePlaceholderWithDotStar()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/{anything}",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.Should().Contain(".*"); // Zero or more of everything
    }

    [Fact]
    public void Create_WithQueryString_ShouldHandleQueryString()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values?id={id}",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.ContainsQueryString.Should().BeTrue();
    }

    [Fact]
    public void Create_WithoutQueryString_ShouldNotSetContainsQueryString()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.ContainsQueryString.Should().BeFalse();
    }

    [Fact]
    public void Create_WithCaseSensitiveRoute_ShouldNotAddIgnoreCaseFlag()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values",
            Priority = 1,
            RouteIsCaseSensitive = true,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.Should().NotContain("(?i)");
    }

    [Fact]
    public void Create_WithCaseInsensitiveRoute_ShouldAddIgnoreCaseFlag()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.Should().Contain("(?i)");
    }

    [Fact]
    public void Create_WithRootPath_ShouldReturnRootPattern()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.Should().Be("^/$");
    }

    [Fact]
    public void Create_WithForwardSlashAndOnePlaceholder_ShouldReturnSpecialPattern()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/{url}",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.Should().Be("^/.*");
    }

    [Fact]
    public void Create_WithTrailingSlash_ShouldHandleOptionalTrailingSlash()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values/",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.Should().Contain("(/|)"); // Optional trailing slash
    }

    [Fact]
    public void Create_WithMultiplePlaceholders_ShouldReplaceAll()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/{version}/values/{id}",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        var placeholderCount = System.Text.RegularExpressions.Regex.Matches(result.Template, @"\[\^/\]\+").Count;
        placeholderCount.Should().BeGreaterOrEqualTo(1);
    }

    [Fact]
    public void Create_WithExtensionInPath_ShouldHandleCorrectly()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/files/{id}.json",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Template.Should().Contain(".json");
    }

    [Fact]
    public void Create_ShouldSetCorrectPriority()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values",
            Priority = 5,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Priority.Should().Be(5);
    }

    [Fact]
    public void Create_ShouldSetOriginalValue()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values/{id}",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.OriginalValue.Should().Be("/api/values/{id}");
    }

    [Fact]
    public void Create_ShouldCacheRegex()
    {
        // Arrange
        Regex cachedRegex = null;
        _mockCache.Setup(x => x.TryGetValue(It.IsAny<string>(), It.IsAny<string>(), out cachedRegex))
            .Returns(false);
        _mockCache.Setup(x => x.Add(It.IsAny<string>(), It.IsAny<Regex>(), It.IsAny<string>(), It.IsAny<TimeSpan>()));

        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        _mockCache.Verify(x => x.Add(It.IsAny<string>(), It.IsAny<Regex>(), It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.AtLeastOnce);
    }

    [Fact]
    public void Create_ShouldUseCachedRegex()
    {
        // Arrange
        var cachedRegex = new Regex("^/api/values$");
        _mockCache.Setup(x => x.TryGetValue(It.IsAny<string>(), It.IsAny<string>(), out cachedRegex))
            .Returns(true);

        var route = new FileRoute
        {
            UpstreamPathTemplate = "/api/values",
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Pattern.Should().BeSameAs(cachedRegex);
    }

    [Theory]
    [InlineData("/api/{id}", false)]
    [InlineData("/api/values?param={value}", true)]
    [InlineData("/api/{id}?query=1", true)]
    public void Create_ContainsQueryString_ShouldBeCorrect(string template, bool expectedContainsQueryString)
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamPathTemplate = template,
            Priority = 1,
            RouteIsCaseSensitive = false,
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.ContainsQueryString.Should().Be(expectedContainsQueryString);
    }

    [Fact]
    public void RegexCachingTTL_ShouldBeOneMinuteByDefault()
    {
        // Assert
        UpstreamTemplatePatternCreator.RegexCachingTTL.Should().Be(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IUpstreamTemplatePatternCreator>();
    }
}
