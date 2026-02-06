using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Errors;
using Ocelot.Infrastructure;
using Ocelot.Logging;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="HeaderFindAndReplaceCreator"/> class.
/// </summary>
public class HeaderFindAndReplaceCreatorTests
{
    private readonly Mock<IPlaceholders> _mockPlaceholders;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private readonly Mock<IOptions<FileGlobalConfiguration>> _mockGlobalOptions;
    private HeaderFindAndReplaceCreator _creator;

    public HeaderFindAndReplaceCreatorTests()
    {
        _mockPlaceholders = new Mock<IPlaceholders>();
        _mockLoggerFactory = new Mock<IOcelotLoggerFactory>();
        _mockLogger = new Mock<IOcelotLogger>();
        _mockGlobalOptions = new Mock<IOptions<FileGlobalConfiguration>>();

        _mockLoggerFactory.Setup(x => x.CreateLogger<HeaderFindAndReplaceCreator>())
            .Returns(_mockLogger.Object);

        _mockGlobalOptions.Setup(x => x.Value).Returns(new FileGlobalConfiguration());

        _creator = new HeaderFindAndReplaceCreator(_mockPlaceholders.Object, _mockLoggerFactory.Object, _mockGlobalOptions.Object);
    }

    [Fact]
    public void Create_WithAddHeader_ShouldReturnAddHeaderInTransformations()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "X-Custom-Header", "CustomValue" },
            },
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().NotBeNull();
        result.AddHeadersToUpstream.Should().HaveCount(1);
        result.AddHeadersToUpstream[0].Key.Should().Be("X-Custom-Header");
        result.AddHeadersToUpstream[0].Value.Should().Be("CustomValue");
    }

    [Fact]
    public void Create_WithFindAndReplace_ShouldReturnFindAndReplaceInTransformations()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "X-Custom-Header", "find, replace" }, // Contains comma - find and replace
            },
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Should().NotBeNull();
        result.Upstream.Should().HaveCount(1);
        result.Upstream[0].Key.Should().Be("X-Custom-Header");
        result.Upstream[0].Find.Should().Be("find");
        result.Upstream[0].Replace.Should().Be("replace");
    }

    [Fact]
    public void Create_WithBothUpstreamAndDownstream_ShouldReturnBothTransformations()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "X-Upstream-Header", "UpstreamValue" },
            },
            DownstreamHeaderTransform = new Dictionary<string, string>
            {
                { "X-Downstream-Header", "DownstreamValue" },
            },
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.AddHeadersToUpstream.Should().HaveCount(1);
        result.AddHeadersToUpstream[0].Key.Should().Be("X-Upstream-Header");
        result.AddHeadersToDownstream.Should().HaveCount(1);
        result.AddHeadersToDownstream[0].Key.Should().Be("X-Downstream-Header");
    }

    [Fact]
    public void Create_WithPlaceholder_ShouldResolvePlaceholder()
    {
        // Arrange
        _mockPlaceholders.Setup(x => x.Get("{BaseUrl}"))
            .Returns(new OkResponse<string>("https://example.com"));

        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "X-Custom-Header", "old, {BaseUrl}" },
            },
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Upstream.Should().HaveCount(1);
        result.Upstream[0].Replace.Should().Be("https://example.com");
    }

    [Fact]
    public void Create_WithInvalidPlaceholder_ShouldLogWarningAndReturnNull()
    {
        // Arrange
        _mockPlaceholders.Setup(x => x.Get("{InvalidPlaceholder}"))
            .Returns(new ErrorResponse<string>(new FakeError()));

        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "X-Custom-Header", "old, {InvalidPlaceholder}" },
            },
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Upstream.Should().BeEmpty();
        _mockLogger.Verify(x => x.LogWarning(It.IsAny<Func<string>>()), Times.AtLeastOnce);
    }

    [Fact]
    public void Create_WithEmptyTransforms_ShouldReturnEmptyTransformations()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>(),
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Upstream.Should().BeEmpty();
        result.Downstream.Should().BeEmpty();
        result.AddHeadersToUpstream.Should().BeEmpty();
        result.AddHeadersToDownstream.Should().BeEmpty();
    }

    [Fact]
    public void Merge_ShouldMergeLocalAndGlobalTransforms()
    {
        // Arrange
        var local = new Dictionary<string, string>
        {
            { "LocalHeader", "LocalValue" },
        };
        var global = new Dictionary<string, string>
        {
            { "GlobalHeader", "GlobalValue" },
        };

        // Act
        var result = HeaderFindAndReplaceCreator.Merge(local, global).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(x => x.Key == "LocalHeader");
        result.Should().Contain(x => x.Key == "GlobalHeader");
    }

    [Fact]
    public void Merge_WhenLocalOverridesGlobal_ShouldUseLocalValue()
    {
        // Arrange
        var local = new Dictionary<string, string>
        {
            { "SharedHeader", "LocalValue" },
        };
        var global = new Dictionary<string, string>
        {
            { "SharedHeader", "GlobalValue" },
        };

        // Act
        var result = HeaderFindAndReplaceCreator.Merge(local, global).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Key.Should().Be("SharedHeader");
        result[0].Value.Should().Be("LocalValue"); // Local wins
    }

    [Fact]
    public void Merge_WithNullLocal_ShouldReturnGlobal()
    {
        // Arrange
        Dictionary<string, string> local = null;
        var global = new Dictionary<string, string>
        {
            { "GlobalHeader", "GlobalValue" },
        };

        // Act
        var result = HeaderFindAndReplaceCreator.Merge(local, global).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Key.Should().Be("GlobalHeader");
    }

    [Fact]
    public void Merge_WithNullGlobal_ShouldReturnLocal()
    {
        // Arrange
        var local = new Dictionary<string, string>
        {
            { "LocalHeader", "LocalValue" },
        };
        Dictionary<string, string> global = null;

        // Act
        var result = HeaderFindAndReplaceCreator.Merge(local, global).ToList();

        // Assert
        result.Should().HaveCount(1);
        result[0].Key.Should().Be("LocalHeader");
    }

    [Fact]
    public void Merge_WithBothNull_ShouldReturnEmpty()
    {
        // Arrange
        Dictionary<string, string> local = null;
        Dictionary<string, string> global = null;

        // Act
        var result = HeaderFindAndReplaceCreator.Merge(local, global).ToList();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_WithGlobalConfiguration_ShouldMergeGlobalTransforms()
    {
        // Arrange
        var globalConfig = new FileGlobalConfiguration
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "GlobalHeader", "GlobalValue" },
            },
        };
        _mockGlobalOptions.Setup(x => x.Value).Returns(globalConfig);
        _creator = new HeaderFindAndReplaceCreator(_mockPlaceholders.Object, _mockLoggerFactory.Object, _mockGlobalOptions.Object);

        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "LocalHeader", "LocalValue" },
            },
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.AddHeadersToUpstream.Should().HaveCount(2);
        result.AddHeadersToUpstream.Should().Contain(x => x.Key == "LocalHeader");
        result.AddHeadersToUpstream.Should().Contain(x => x.Key == "GlobalHeader");
    }

    [Fact]
    public void Create_WithMultipleFindAndReplaceHeaders_ShouldReturnAll()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "Header1", "find1, replace1" },
                { "Header2", "find2, replace2" },
            },
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.Upstream.Should().HaveCount(2);
    }

    [Fact]
    public void Create_WithMixedTransforms_ShouldSeparateCorrectly()
    {
        // Arrange
        var route = new FileRoute
        {
            UpstreamHeaderTransform = new Dictionary<string, string>
            {
                { "AddHeader", "Value" },
                { "FindAndReplaceHeader", "find, replace" },
            },
            DownstreamHeaderTransform = new Dictionary<string, string>(),
        };

        // Act
        var result = _creator.Create(route);

        // Assert
        result.AddHeadersToUpstream.Should().HaveCount(1);
        result.AddHeadersToUpstream[0].Key.Should().Be("AddHeader");
        result.Upstream.Should().HaveCount(1);
        result.Upstream[0].Key.Should().Be("FindAndReplaceHeader");
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IHeaderFindAndReplaceCreator>();
    }

    private class FakeError : Error
    {
        public FakeError() : base("Fake error", OcelotErrorCode.CannotAddDataError, 500)
        {
        }
    }
}
