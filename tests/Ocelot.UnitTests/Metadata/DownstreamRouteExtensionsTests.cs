using FluentAssertions;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Metadata;
using Ocelot.Values;
using System.Globalization;
using System.Text.Json;
using Xunit;

namespace Ocelot.UnitTests.Metadata;

/// <summary>
/// Tests for <see cref="DownstreamRouteExtensions"/>.
/// </summary>
public class DownstreamRouteExtensionsTests
{
    #region GetMetadata - Basic String Tests

    [Fact]
    public void GetMetadata_WithStringValue_ShouldReturnString()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "testKey", "testValue" }
        });

        // Act
        var result = route.GetMetadata<string>("testKey");

        // Assert
        result.Should().Be("testValue");
    }

    [Fact]
    public void GetMetadata_WithMissingKey_ShouldReturnDefault()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>());

        // Act
        var result = route.GetMetadata<string>("nonExistentKey", "defaultValue");

        // Assert
        result.Should().Be("defaultValue");
    }

    [Fact]
    public void GetMetadata_WithNullValue_ShouldReturnDefault()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "testKey", null }
        });

        // Act
        var result = route.GetMetadata<string>("testKey", "defaultValue");

        // Assert
        result.Should().Be("defaultValue");
    }

    [Fact]
    public void GetMetadata_WithNullRoute_ShouldReturnDefault()
    {
        // Arrange
        DownstreamRoute route = null;

        // Act
        var result = route.GetMetadata<string>("testKey", "defaultValue");

        // Assert
        result.Should().Be("defaultValue");
    }

    [Fact]
    public void GetMetadata_WithEmptyMetadata_ShouldReturnDefault()
    {
        // Arrange
        var route = CreateRouteWithMetadata(null);

        // Act
        var result = route.GetMetadata<string>("testKey", "defaultValue");

        // Assert
        result.Should().Be("defaultValue");
    }

    #endregion

    #region GetMetadata - Boolean Tests

    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("TRUE", true)]
    [InlineData("yes", true)]
    [InlineData("Yes", true)]
    [InlineData("YES", true)]
    [InlineData("on", true)]
    [InlineData("ON", true)]
    [InlineData("ok", true)]
    [InlineData("OK", true)]
    [InlineData("enable", true)]
    [InlineData("Enable", true)]
    [InlineData("ENABLE", true)]
    [InlineData("enabled", true)]
    [InlineData("Enabled", true)]
    [InlineData("ENABLED", true)]
    [InlineData("1", true)]
    public void GetMetadata_WithTruthyValues_ShouldReturnTrue(string value, bool expected)
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "boolKey", value }
        });

        // Act
        var result = route.GetMetadata<bool>("boolKey");

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("false")]
    [InlineData("False")]
    [InlineData("FALSE")]
    [InlineData("no")]
    [InlineData("No")]
    [InlineData("NO")]
    [InlineData("off")]
    [InlineData("OFF")]
    [InlineData("disable")]
    [InlineData("Disable")]
    [InlineData("DISABLE")]
    [InlineData("disabled")]
    [InlineData("Disabled")]
    [InlineData("DISABLED")]
    [InlineData("0")]
    [InlineData("invalid")]
    [InlineData("maybe")]
    [InlineData("")]
    public void GetMetadata_WithFalsyOrInvalidValues_ShouldReturnFalse(string value)
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "boolKey", value }
        });

        // Act
        var result = route.GetMetadata<bool>("boolKey");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void GetMetadata_BoolWithWhitespace_ShouldTrim()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "boolKey", "  true  " }
        });

        // Act
        var result = route.GetMetadata<bool>("boolKey");

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region GetMetadata - Nullable Boolean Tests

    [Theory]
    [InlineData("true", true)]
    [InlineData("yes", true)]
    [InlineData("1", true)]
    [InlineData("enabled", true)]
    public void GetMetadata_NullableBool_WithTruthyValues_ShouldReturnTrue(string value, bool expected)
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "boolKey", value }
        });

        // Act
        var result = route.GetMetadata<bool?>("boolKey");

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("false", false)]
    [InlineData("no", false)]
    [InlineData("0", false)]
    [InlineData("disabled", false)]
    public void GetMetadata_NullableBool_WithFalsyValues_ShouldReturnFalse(string value, bool expected)
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "boolKey", value }
        });

        // Act
        var result = route.GetMetadata<bool?>("boolKey");

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("maybe")]
    [InlineData("unknown")]
    public void GetMetadata_NullableBool_WithUnknownValues_ShouldReturnNull(string value)
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "boolKey", value }
        });

        // Act
        var result = route.GetMetadata<bool?>("boolKey");

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetMetadata - Numeric Type Tests

    [Fact]
    public void GetMetadata_WithIntValue_ShouldReturnInt()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "intKey", "42" }
        });

        // Act
        var result = route.GetMetadata<int>("intKey");

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void GetMetadata_WithLongValue_ShouldReturnLong()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "longKey", "9223372036854775807" }
        });

        // Act
        var result = route.GetMetadata<long>("longKey");

        // Assert
        result.Should().Be(long.MaxValue);
    }

    [Fact]
    public void GetMetadata_WithDoubleValue_ShouldReturnDouble()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "doubleKey", "3.14159" }
        });

        // Act
        var result = route.GetMetadata<double>("doubleKey");

        // Assert
        result.Should().BeApproximately(3.14159, 0.00001);
    }

    [Fact]
    public void GetMetadata_WithDecimalValue_ShouldReturnDecimal()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "decimalKey", "123.456" }
        });

        // Act
        var result = route.GetMetadata<decimal>("decimalKey");

        // Assert
        result.Should().Be(123.456m);
    }

    [Fact]
    public void GetMetadata_WithFloatValue_ShouldReturnFloat()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "floatKey", "1.5" }
        });

        // Act
        var result = route.GetMetadata<float>("floatKey");

        // Assert
        result.Should().BeApproximately(1.5f, 0.001f);
    }

    [Fact]
    public void GetMetadata_WithByteValue_ShouldReturnByte()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "byteKey", "255" }
        });

        // Act
        var result = route.GetMetadata<byte>("byteKey");

        // Assert
        result.Should().Be(255);
    }

    [Fact]
    public void GetMetadata_WithShortValue_ShouldReturnShort()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "shortKey", "32767" }
        });

        // Act
        var result = route.GetMetadata<short>("shortKey");

        // Assert
        result.Should().Be(short.MaxValue);
    }

    [Fact]
    public void GetMetadata_WithUIntValue_ShouldReturnUInt()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "uintKey", "4294967295" }
        });

        // Act
        var result = route.GetMetadata<uint>("uintKey");

        // Assert
        result.Should().Be(uint.MaxValue);
    }

    [Fact]
    public void GetMetadata_WithULongValue_ShouldReturnULong()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "ulongKey", "18446744073709551615" }
        });

        // Act
        var result = route.GetMetadata<ulong>("ulongKey");

        // Assert
        result.Should().Be(ulong.MaxValue);
    }

    [Fact]
    public void GetMetadata_WithSByteValue_ShouldReturnSByte()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "sbyteKey", "-128" }
        });

        // Act
        var result = route.GetMetadata<sbyte>("sbyteKey");

        // Assert
        result.Should().Be(sbyte.MinValue);
    }

    [Fact]
    public void GetMetadata_WithUShortValue_ShouldReturnUShort()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "ushortKey", "65535" }
        });

        // Act
        var result = route.GetMetadata<ushort>("ushortKey");

        // Assert
        result.Should().Be(ushort.MaxValue);
    }

    [Fact]
    public void GetMetadata_WithNegativeInt_ShouldReturnNegativeValue()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "intKey", "-100" }
        });

        // Act
        var result = route.GetMetadata<int>("intKey");

        // Assert
        result.Should().Be(-100);
    }

    #endregion

    #region GetMetadata - String Array Tests

    [Fact]
    public void GetMetadata_WithStringArray_ShouldSplitAndTrim()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "arrayKey", "value1, value2, value3" }
        });

        // Act
        var result = route.GetMetadata<string[]>("arrayKey");

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(3);
        result.Should().BeEquivalentTo(new[] { "value1", "value2", "value3" });
    }

    [Fact]
    public void GetMetadata_WithStringArray_ShouldRemoveEmptyEntries()
    {
        // Arrange
        var metadataOptions = new MetadataOptions(
            separators: new[] { "," },
            trimChars: new[] { ' ' },
            stringSplitOption: StringSplitOptions.RemoveEmptyEntries,
            numberStyle: NumberStyles.Any,
            currentCulture: CultureInfo.InvariantCulture,
            metadata: new Dictionary<string, string>
            {
                { "arrayKey", "value1,,value2,  ,value3" }
            });

        var route = CreateRouteWithOptions(metadataOptions);

        // Act
        var result = route.GetMetadata<string[]>("arrayKey");

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(3);
        result.Should().BeEquivalentTo(new[] { "value1", "value2", "value3" });
    }

    [Fact]
    public void GetMetadata_WithNullStringArray_ShouldReturnEmptyArray()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "arrayKey", null }
        });

        // Act
        var result = route.GetMetadata<string[]>("arrayKey", Array.Empty<string>());

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetMetadata_WithSingleValueArray_ShouldReturnSingleElementArray()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "arrayKey", "singleValue" }
        });

        // Act
        var result = route.GetMetadata<string[]>("arrayKey");

        // Assert
        result.Should().NotBeNull();
        result.Should().ContainSingle().Which.Should().Be("singleValue");
    }

    #endregion

    #region GetMetadata - JSON Deserialization Tests

    [Fact]
    public void GetMetadata_WithJsonObject_ShouldDeserialize()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "objectKey", "{\"name\":\"test\",\"value\":42}" }
        });

        // Act
        var result = route.GetMetadata<TestObject>("objectKey");

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("test");
        result.Value.Should().Be(42);
    }

    [Fact]
    public void GetMetadata_WithJsonArray_ShouldDeserialize()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "listKey", "[1, 2, 3]" }
        });

        // Act
        var result = route.GetMetadata<int[]>("listKey");

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(new[] { 1, 2, 3 });
    }

    [Fact]
    public void GetMetadata_WithCustomJsonOptions_ShouldUseProvidedOptions()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>
        {
            { "objectKey", "{\"Name\":\"TEST\"}" }
        });
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        // Act
        var result = route.GetMetadata<TestObject>("objectKey", null, options);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("TEST");
    }

    #endregion

    #region GetMetadata - Default Value Tests

    [Fact]
    public void GetMetadata_WithMissingKey_ShouldReturnProvidedDefault()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>());
        var defaultValue = new TestObject { Name = "default", Value = 999 };

        // Act
        var result = route.GetMetadata("missingKey", defaultValue);

        // Assert
        result.Should().BeSameAs(defaultValue);
    }

    [Fact]
    public void GetMetadata_ForInt_WithMissingKey_ShouldReturnDefault()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>());

        // Act
        var result = route.GetMetadata<int>("missingKey", 100);

        // Assert
        result.Should().Be(100);
    }

    [Fact]
    public void GetMetadata_ForBool_WithMissingKey_ShouldReturnDefault()
    {
        // Arrange
        var route = CreateRouteWithMetadata(new Dictionary<string, string>());

        // Act
        var result = route.GetMetadata<bool>("missingKey", true);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region Helper Methods

    private static DownstreamRoute CreateRouteWithMetadata(IDictionary<string, string> metadata)
    {
        var metadataOptions = new MetadataOptions();
        if (metadata != null)
        {
            metadataOptions.Metadata = metadata;
        }
        return CreateRouteWithOptions(metadataOptions);
    }

    private static DownstreamRoute CreateRouteWithOptions(MetadataOptions metadataOptions)
    {
        return new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/{everything}")
            .WithUpstreamPathTemplate(new UpstreamPathTemplate("/{everything}", 1, false, "/"))
            .WithDownstreamScheme("http")
            .WithMetadata(metadataOptions)
            .Build();
    }

    #endregion

    #region Test Classes

    private class TestObject
    {
        public string Name { get; set; }
        public int Value { get; set; }
    }

    #endregion
}

