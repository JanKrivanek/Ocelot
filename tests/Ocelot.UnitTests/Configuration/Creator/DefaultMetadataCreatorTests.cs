using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using System.Globalization;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="DefaultMetadataCreator"/> class.
/// </summary>
public class DefaultMetadataCreatorTests
{
    private readonly DefaultMetadataCreator _creator;

    public DefaultMetadataCreatorTests()
    {
        _creator = new DefaultMetadataCreator();
    }

    [Fact]
    public void Create_WithRouteMetadata_ShouldReturnMergedMetadata()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>
        {
            { "routeKey", "routeValue" },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>
            {
                { "globalKey", "globalValue" },
            },
            MetadataOptions = new FileMetadataOptions(),
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.Should().NotBeNull();
        result.Metadata.Should().ContainKey("routeKey");
        result.Metadata.Should().ContainKey("globalKey");
        result.Metadata["routeKey"].Should().Be("routeValue");
        result.Metadata["globalKey"].Should().Be("globalValue");
    }

    [Fact]
    public void Create_WithOverlappingKeys_RouteMetadataShouldWin()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>
        {
            { "sharedKey", "routeValue" },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>
            {
                { "sharedKey", "globalValue" },
            },
            MetadataOptions = new FileMetadataOptions(),
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.Metadata["sharedKey"].Should().Be("routeValue");
    }

    [Fact]
    public void Create_WithNullRouteMetadata_ShouldUseGlobalMetadataOnly()
    {
        // Arrange
        Dictionary<string, string> routeMetadata = null;
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>
            {
                { "globalKey", "globalValue" },
            },
            MetadataOptions = new FileMetadataOptions(),
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.Metadata.Should().ContainKey("globalKey");
        result.Metadata["globalKey"].Should().Be("globalValue");
    }

    [Fact]
    public void Create_WithNullGlobalMetadata_ShouldUseRouteMetadataOnly()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>
        {
            { "routeKey", "routeValue" },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = null,
            MetadataOptions = new FileMetadataOptions(),
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.Metadata.Should().ContainKey("routeKey");
    }

    [Fact]
    public void Create_WithBothNullMetadata_ShouldReturnEmptyMetadata()
    {
        // Arrange
        Dictionary<string, string> routeMetadata = null;
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = null,
            MetadataOptions = new FileMetadataOptions(),
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.Metadata.Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldUseSeparatorsFromOptions()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>();
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>(),
            MetadataOptions = new FileMetadataOptions
            {
                Separators = new[] { ",", ";" },
            },
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.Separators.Should().Contain(",");
        result.Separators.Should().Contain(";");
    }

    [Fact]
    public void Create_ShouldUseTrimCharsFromOptions()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>();
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>(),
            MetadataOptions = new FileMetadataOptions
            {
                TrimChars = new[] { ' ', '\t' },
            },
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.TrimChars.Should().Contain(' ');
        result.TrimChars.Should().Contain('\t');
    }

    [Fact]
    public void Create_ShouldUseStringSplitOptionFromOptions()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>();
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>(),
            MetadataOptions = new FileMetadataOptions
            {
                StringSplitOption = nameof(StringSplitOptions.RemoveEmptyEntries),
            },
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.StringSplitOption.Should().Be(StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public void Create_ShouldUseNumberStyleFromOptions()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>();
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>(),
            MetadataOptions = new FileMetadataOptions
            {
                NumberStyle = nameof(NumberStyles.HexNumber),
            },
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.NumberStyle.Should().Be(NumberStyles.HexNumber);
    }

    [Fact]
    public void Create_WithMultipleRouteMetadataEntries_ShouldReturnAllEntries()
    {
        // Arrange
        var routeMetadata = new Dictionary<string, string>
        {
            { "key1", "value1" },
            { "key2", "value2" },
            { "key3", "value3" },
        };
        var globalConfig = new FileGlobalConfiguration
        {
            Metadata = new Dictionary<string, string>(),
            MetadataOptions = new FileMetadataOptions(),
        };

        // Act
        var result = _creator.Create(routeMetadata, globalConfig);

        // Assert
        result.Metadata.Should().HaveCount(3);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IMetadataCreator>();
    }
}
