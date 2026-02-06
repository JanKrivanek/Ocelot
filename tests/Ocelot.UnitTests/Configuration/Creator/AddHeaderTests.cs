using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="AddHeader"/> class.
/// </summary>
public class AddHeaderTests
{
    [Fact]
    public void Constructor_ShouldSetKeyAndValue()
    {
        // Arrange & Act
        var addHeader = new AddHeader("X-Custom-Header", "CustomValue");

        // Assert
        addHeader.Key.Should().Be("X-Custom-Header");
        addHeader.Value.Should().Be("CustomValue");
    }

    [Fact]
    public void Constructor_WithNullKey_ShouldSetNullKey()
    {
        // Arrange & Act
        var addHeader = new AddHeader(null, "CustomValue");

        // Assert
        addHeader.Key.Should().BeNull();
        addHeader.Value.Should().Be("CustomValue");
    }

    [Fact]
    public void Constructor_WithNullValue_ShouldSetNullValue()
    {
        // Arrange & Act
        var addHeader = new AddHeader("X-Custom-Header", null);

        // Assert
        addHeader.Key.Should().Be("X-Custom-Header");
        addHeader.Value.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyStrings_ShouldSetEmptyStrings()
    {
        // Arrange & Act
        var addHeader = new AddHeader(string.Empty, string.Empty);

        // Assert
        addHeader.Key.Should().BeEmpty();
        addHeader.Value.Should().BeEmpty();
    }
}

/// <summary>
/// Tests for the <see cref="HeaderTransformations"/> class.
/// </summary>
public class HeaderTransformationsTests
{
    [Fact]
    public void Constructor_ShouldSetAllProperties()
    {
        // Arrange
        var upstream = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("X-Upstream", "find", "replace", 0),
        };
        var downstream = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("X-Downstream", "find", "replace", 0),
        };
        var addToDownstream = new List<AddHeader>
        {
            new AddHeader("X-Add-Downstream", "value"),
        };
        var addToUpstream = new List<AddHeader>
        {
            new AddHeader("X-Add-Upstream", "value"),
        };

        // Act
        var transformations = new HeaderTransformations(upstream, downstream, addToDownstream, addToUpstream);

        // Assert
        transformations.Upstream.Should().BeEquivalentTo(upstream);
        transformations.Downstream.Should().BeEquivalentTo(downstream);
        transformations.AddHeadersToDownstream.Should().BeEquivalentTo(addToDownstream);
        transformations.AddHeadersToUpstream.Should().BeEquivalentTo(addToUpstream);
    }

    [Fact]
    public void Constructor_WithEmptyLists_ShouldSetEmptyLists()
    {
        // Arrange
        var upstream = new List<HeaderFindAndReplace>();
        var downstream = new List<HeaderFindAndReplace>();
        var addToDownstream = new List<AddHeader>();
        var addToUpstream = new List<AddHeader>();

        // Act
        var transformations = new HeaderTransformations(upstream, downstream, addToDownstream, addToUpstream);

        // Assert
        transformations.Upstream.Should().BeEmpty();
        transformations.Downstream.Should().BeEmpty();
        transformations.AddHeadersToDownstream.Should().BeEmpty();
        transformations.AddHeadersToUpstream.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithNullLists_ShouldSetNull()
    {
        // Act
        var transformations = new HeaderTransformations(null, null, null, null);

        // Assert
        transformations.Upstream.Should().BeNull();
        transformations.Downstream.Should().BeNull();
        transformations.AddHeadersToDownstream.Should().BeNull();
        transformations.AddHeadersToUpstream.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithMultipleItems_ShouldSetAllItems()
    {
        // Arrange
        var upstream = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("X-Header1", "find1", "replace1", 0),
            new HeaderFindAndReplace("X-Header2", "find2", "replace2", 0),
        };
        var downstream = new List<HeaderFindAndReplace>
        {
            new HeaderFindAndReplace("X-Header3", "find3", "replace3", 0),
        };
        var addToDownstream = new List<AddHeader>
        {
            new AddHeader("X-Add1", "value1"),
            new AddHeader("X-Add2", "value2"),
        };
        var addToUpstream = new List<AddHeader>
        {
            new AddHeader("X-Add3", "value3"),
        };

        // Act
        var transformations = new HeaderTransformations(upstream, downstream, addToDownstream, addToUpstream);

        // Assert
        transformations.Upstream.Should().HaveCount(2);
        transformations.Downstream.Should().HaveCount(1);
        transformations.AddHeadersToDownstream.Should().HaveCount(2);
        transformations.AddHeadersToUpstream.Should().HaveCount(1);
    }
}
