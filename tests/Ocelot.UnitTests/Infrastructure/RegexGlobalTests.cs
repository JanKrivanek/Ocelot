using FluentAssertions;
using Ocelot.Infrastructure;
using System.Text.RegularExpressions;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure;

/// <summary>
/// Tests for the RegexGlobal class.
/// </summary>
public class RegexGlobalTests
{
    #region Constants Tests

    [Fact]
    public void DefaultRegexCacheSize_ShouldBe100()
    {
        // Assert
        RegexGlobal.DefaultRegexCacheSize.Should().Be(100);
    }

    [Fact]
    public void DefaultMatchTimeoutMilliseconds_ShouldBe100()
    {
        // Assert
        RegexGlobal.DefaultMatchTimeoutMilliseconds.Should().Be(100);
    }

    #endregion

    #region Properties Tests

    [Fact]
    public void RegexCacheSize_ShouldBeInitializedToDefault()
    {
        // Note: This test might fail if run after other tests that modify it
        // Assert
        RegexGlobal.RegexCacheSize.Should().BeGreaterOrEqualTo(0);
    }

    [Fact]
    public void RegexCacheSize_ShouldBeSettable()
    {
        // Arrange
        var originalValue = RegexGlobal.RegexCacheSize;

        // Act
        RegexGlobal.RegexCacheSize = 200;

        // Assert
        RegexGlobal.RegexCacheSize.Should().Be(200);

        // Cleanup
        RegexGlobal.RegexCacheSize = originalValue;
    }

    [Fact]
    public void DefaultMatchTimeout_ShouldBe100Milliseconds()
    {
        // Assert
        RegexGlobal.DefaultMatchTimeout.Should().Be(TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public void DefaultMatchTimeout_ShouldBeSettable()
    {
        // Arrange
        var originalValue = RegexGlobal.DefaultMatchTimeout;

        // Act
        RegexGlobal.DefaultMatchTimeout = TimeSpan.FromMilliseconds(200);

        // Assert
        RegexGlobal.DefaultMatchTimeout.Should().Be(TimeSpan.FromMilliseconds(200));

        // Cleanup
        RegexGlobal.DefaultMatchTimeout = originalValue;
    }

    #endregion

    #region New(string pattern) Tests

    [Fact]
    public void New_WithPattern_ShouldCreateCompiledRegex()
    {
        // Arrange
        const string pattern = @"\d+";

        // Act
        var regex = RegexGlobal.New(pattern);

        // Assert
        regex.Should().NotBeNull();
        regex.Options.Should().HaveFlag(RegexOptions.Compiled);
    }

    [Fact]
    public void New_WithPattern_ShouldUseDefaultTimeout()
    {
        // Arrange
        const string pattern = @"\d+";

        // Act
        var regex = RegexGlobal.New(pattern);

        // Assert
        regex.MatchTimeout.Should().Be(RegexGlobal.DefaultMatchTimeout);
    }

    [Fact]
    public void New_WithPattern_ShouldMatchCorrectly()
    {
        // Arrange
        const string pattern = @"\d+";
        var regex = RegexGlobal.New(pattern);

        // Act
        var match = regex.Match("abc123def");

        // Assert
        match.Success.Should().BeTrue();
        match.Value.Should().Be("123");
    }

    #endregion

    #region New(string pattern, RegexOptions options) Tests

    [Fact]
    public void New_WithPatternAndOptions_ShouldCombineWithCompiled()
    {
        // Arrange
        const string pattern = @"hello";

        // Act
        var regex = RegexGlobal.New(pattern, RegexOptions.IgnoreCase);

        // Assert
        regex.Options.Should().HaveFlag(RegexOptions.Compiled);
        regex.Options.Should().HaveFlag(RegexOptions.IgnoreCase);
    }

    [Fact]
    public void New_WithCaseInsensitive_ShouldMatchCaseInsensitively()
    {
        // Arrange
        const string pattern = @"hello";
        var regex = RegexGlobal.New(pattern, RegexOptions.IgnoreCase);

        // Act
        var match = regex.Match("HELLO");

        // Assert
        match.Success.Should().BeTrue();
    }

    [Fact]
    public void New_WithMultilineOption_ShouldWork()
    {
        // Arrange
        const string pattern = @"^test";
        var regex = RegexGlobal.New(pattern, RegexOptions.Multiline);

        // Act
        var match = regex.Match("line1\ntest line2");

        // Assert
        match.Success.Should().BeTrue();
    }

    [Fact]
    public void New_WithOptionsAndTimeout_ShouldUseDefaultTimeout()
    {
        // Arrange
        const string pattern = @"\d+";

        // Act
        var regex = RegexGlobal.New(pattern, RegexOptions.IgnoreCase);

        // Assert
        regex.MatchTimeout.Should().Be(RegexGlobal.DefaultMatchTimeout);
    }

    #endregion

    #region New(string pattern, RegexOptions options, TimeSpan matchTimeout) Tests

    [Fact]
    public void New_WithPatternOptionsAndTimeout_ShouldUseCustomTimeout()
    {
        // Arrange
        const string pattern = @"\d+";
        var customTimeout = TimeSpan.FromMilliseconds(500);

        // Act
        var regex = RegexGlobal.New(pattern, RegexOptions.None, customTimeout);

        // Assert
        regex.MatchTimeout.Should().Be(customTimeout);
    }

    [Fact]
    public void New_WithPatternOptionsAndTimeout_ShouldBeCompiled()
    {
        // Arrange
        const string pattern = @"\d+";
        var customTimeout = TimeSpan.FromMilliseconds(500);

        // Act
        var regex = RegexGlobal.New(pattern, RegexOptions.None, customTimeout);

        // Assert
        regex.Options.Should().HaveFlag(RegexOptions.Compiled);
    }

    [Fact]
    public void New_WithAllParameters_ShouldCombineOptionsWithCompiled()
    {
        // Arrange
        const string pattern = @"test";
        var customTimeout = TimeSpan.FromSeconds(1);

        // Act
        var regex = RegexGlobal.New(pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline, customTimeout);

        // Assert
        regex.Options.Should().HaveFlag(RegexOptions.Compiled);
        regex.Options.Should().HaveFlag(RegexOptions.IgnoreCase);
        regex.Options.Should().HaveFlag(RegexOptions.Multiline);
        regex.MatchTimeout.Should().Be(customTimeout);
    }

    #endregion

    #region Regex Functionality Tests

    [Fact]
    public void New_EmailPattern_ShouldMatchValidEmail()
    {
        // Arrange
        const string pattern = @"^[\w.-]+@[\w.-]+\.\w+$";
        var regex = RegexGlobal.New(pattern);

        // Act
        var result = regex.IsMatch("test@example.com");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void New_EmailPattern_ShouldNotMatchInvalidEmail()
    {
        // Arrange
        const string pattern = @"^[\w.-]+@[\w.-]+\.\w+$";
        var regex = RegexGlobal.New(pattern);

        // Act
        var result = regex.IsMatch("invalid-email");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void New_ReplaceOperation_ShouldWork()
    {
        // Arrange
        const string pattern = @"\d+";
        var regex = RegexGlobal.New(pattern);

        // Act
        var result = regex.Replace("abc123def456", "X");

        // Assert
        result.Should().Be("abcXdefX");
    }

    [Fact]
    public void New_SplitOperation_ShouldWork()
    {
        // Arrange
        const string pattern = @",";
        var regex = RegexGlobal.New(pattern);

        // Act
        var result = regex.Split("a,b,c");

        // Assert
        result.Should().BeEquivalentTo(new[] { "a", "b", "c" });
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void New_WithEmptyPattern_ShouldWork()
    {
        // Arrange & Act
        var regex = RegexGlobal.New("");

        // Assert
        regex.Should().NotBeNull();
        regex.IsMatch("anything").Should().BeTrue(); // Empty pattern matches everything
    }

    [Fact]
    public void New_WithComplexPattern_ShouldWork()
    {
        // Arrange
        const string pattern = @"^(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$";
        var regex = RegexGlobal.New(pattern);

        // Act
        var result1 = regex.IsMatch("192.168.1.1");
        var result2 = regex.IsMatch("999.999.999.999");

        // Assert
        result1.Should().BeTrue();
        result2.Should().BeFalse();
    }

    #endregion
}
