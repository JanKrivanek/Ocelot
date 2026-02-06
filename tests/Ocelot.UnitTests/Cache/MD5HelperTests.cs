using FluentAssertions;
using Ocelot.Cache;
using System.Text;
using Xunit;

namespace Ocelot.UnitTests.Cache;

/// <summary>
/// Tests for <see cref="MD5Helper"/>.
/// </summary>
public class MD5HelperTests
{
    #region GenerateMd5(string) Tests

    [Fact]
    public void GenerateMd5_String_ShouldReturnValidMd5Hash()
    {
        // Arrange
        const string input = "test string";

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32); // MD5 hash is 32 hex characters
    }

    [Fact]
    public void GenerateMd5_String_SameInput_ShouldReturnSameHash()
    {
        // Arrange
        const string input = "test string";

        // Act
        var result1 = MD5Helper.GenerateMd5(input);
        var result2 = MD5Helper.GenerateMd5(input);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public void GenerateMd5_String_DifferentInput_ShouldReturnDifferentHash()
    {
        // Arrange
        const string input1 = "test string 1";
        const string input2 = "test string 2";

        // Act
        var result1 = MD5Helper.GenerateMd5(input1);
        var result2 = MD5Helper.GenerateMd5(input2);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public void GenerateMd5_String_EmptyString_ShouldReturnValidHash()
    {
        // Arrange
        var input = string.Empty;

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_String_WhitespaceString_ShouldReturnValidHash()
    {
        // Arrange
        const string input = "   ";

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_String_UnicodeString_ShouldReturnValidHash()
    {
        // Arrange
        const string input = "こんにちは世界 🌍 Привет мир";

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_String_LongString_ShouldReturnValidHash()
    {
        // Arrange
        var input = new string('a', 100000);

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_String_SpecialCharacters_ShouldReturnValidHash()
    {
        // Arrange
        const string input = "!@#$%^&*()_+-=[]{}|;':\",./<>?";

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_String_NewLines_ShouldReturnValidHash()
    {
        // Arrange
        const string input = "line1\nline2\r\nline3";

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_String_CaseSensitive_ShouldReturnDifferentHashes()
    {
        // Arrange
        const string lowerCase = "test";
        const string upperCase = "TEST";

        // Act
        var result1 = MD5Helper.GenerateMd5(lowerCase);
        var result2 = MD5Helper.GenerateMd5(upperCase);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public void GenerateMd5_String_ShouldReturnUpperCaseHexString()
    {
        // Arrange
        const string input = "test";

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().MatchRegex("^[0-9A-F]+$"); // Should be uppercase hex
    }

    #endregion

    #region GenerateMd5(byte[]) Tests

    [Fact]
    public void GenerateMd5_ByteArray_ShouldReturnValidMd5Hash()
    {
        // Arrange
        var input = Encoding.UTF8.GetBytes("test string");

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_ByteArray_SameInput_ShouldReturnSameHash()
    {
        // Arrange
        var input1 = new byte[] { 1, 2, 3, 4, 5 };
        var input2 = new byte[] { 1, 2, 3, 4, 5 };

        // Act
        var result1 = MD5Helper.GenerateMd5(input1);
        var result2 = MD5Helper.GenerateMd5(input2);

        // Assert
        result1.Should().Be(result2);
    }

    [Fact]
    public void GenerateMd5_ByteArray_DifferentInput_ShouldReturnDifferentHash()
    {
        // Arrange
        var input1 = new byte[] { 1, 2, 3 };
        var input2 = new byte[] { 4, 5, 6 };

        // Act
        var result1 = MD5Helper.GenerateMd5(input1);
        var result2 = MD5Helper.GenerateMd5(input2);

        // Assert
        result1.Should().NotBe(result2);
    }

    [Fact]
    public void GenerateMd5_ByteArray_EmptyArray_ShouldReturnValidHash()
    {
        // Arrange
        var input = Array.Empty<byte>();

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_ByteArray_SingleByte_ShouldReturnValidHash()
    {
        // Arrange
        var input = new byte[] { 0 };

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_ByteArray_LargeArray_ShouldReturnValidHash()
    {
        // Arrange
        var input = new byte[100000];
        new Random(42).NextBytes(input);

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_ByteArray_AllZeros_ShouldReturnValidHash()
    {
        // Arrange
        var input = new byte[100];

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_ByteArray_AllMaxValue_ShouldReturnValidHash()
    {
        // Arrange
        var input = new byte[100];
        Array.Fill(input, byte.MaxValue);

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().HaveLength(32);
    }

    [Fact]
    public void GenerateMd5_ByteArray_ShouldReturnUpperCaseHexString()
    {
        // Arrange
        var input = new byte[] { 1, 2, 3 };

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        result.Should().MatchRegex("^[0-9A-F]+$"); // Should be uppercase hex
    }

    #endregion

    #region Consistency Tests between String and Byte Array

    [Fact]
    public void GenerateMd5_StringAndByteArray_WithUnicodeEncoding_ShouldProduceSameResult()
    {
        // Arrange
        const string input = "test";
        var inputBytes = Encoding.Unicode.GetBytes(input);

        // Act
        var stringResult = MD5Helper.GenerateMd5(input);
        var byteResult = MD5Helper.GenerateMd5(inputBytes);

        // Assert
        // The string version uses Unicode encoding internally
        stringResult.Should().Be(byteResult);
    }

    [Fact]
    public void GenerateMd5_StringAndByteArray_WithUTF8Encoding_ShouldProduceDifferentResult()
    {
        // Arrange
        const string input = "test";
        var inputBytesUtf8 = Encoding.UTF8.GetBytes(input);

        // Act
        var stringResult = MD5Helper.GenerateMd5(input);
        var byteResultUtf8 = MD5Helper.GenerateMd5(inputBytesUtf8);

        // Assert
        // The string version uses Unicode encoding, so UTF8 bytes will produce a different hash
        stringResult.Should().NotBe(byteResultUtf8);
    }

    #endregion

    #region Known Value Tests

    [Fact]
    public void GenerateMd5_KnownEmptyByteArray_ShouldReturnKnownHash()
    {
        // Arrange
        var input = Array.Empty<byte>();

        // Act
        var result = MD5Helper.GenerateMd5(input);

        // Assert
        // MD5 hash of empty input is known: D41D8CD98F00B204E9800998ECF8427E
        result.Should().Be("D41D8CD98F00B204E9800998ECF8427E");
    }

    #endregion

    #region Determinism Tests

    [Fact]
    public void GenerateMd5_MultipleCalls_ShouldBeConsistent()
    {
        // Arrange
        const string input = "consistent input";

        // Act
        var results = Enumerable.Range(0, 100)
            .Select(_ => MD5Helper.GenerateMd5(input))
            .ToList();

        // Assert
        results.Should().OnlyContain(r => r == results[0]);
    }

    [Fact]
    public void GenerateMd5_ByteArray_MultipleCalls_ShouldBeConsistent()
    {
        // Arrange
        var input = new byte[] { 10, 20, 30, 40, 50 };

        // Act
        var results = Enumerable.Range(0, 100)
            .Select(_ => MD5Helper.GenerateMd5(input))
            .ToList();

        // Assert
        results.Should().OnlyContain(r => r == results[0]);
    }

    #endregion
}
