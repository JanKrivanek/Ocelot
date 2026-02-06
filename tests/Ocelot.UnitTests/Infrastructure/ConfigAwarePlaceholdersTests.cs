using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using Ocelot.Infrastructure;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure;

/// <summary>
/// Tests for the ConfigAwarePlaceholders class.
/// </summary>
public class ConfigAwarePlaceholdersTests
{
    private readonly Mock<IConfiguration> _configuration;
    private readonly Mock<IPlaceholders> _placeholders;
    private readonly ConfigAwarePlaceholders _configAwarePlaceholders;

    public ConfigAwarePlaceholdersTests()
    {
        _configuration = new Mock<IConfiguration>();
        _placeholders = new Mock<IPlaceholders>();
        _configAwarePlaceholders = new ConfigAwarePlaceholders(_configuration.Object, _placeholders.Object);
    }

    #region Get(string key) Tests

    [Fact]
    public void Get_WhenPlaceholderFound_ShouldReturnPlaceholderValue()
    {
        // Arrange
        const string expectedValue = "placeholder-value";
        _placeholders.Setup(x => x.Get("{TestKey}"))
            .Returns(new OkResponse<string>(expectedValue));

        // Act
        var result = _configAwarePlaceholders.Get("{TestKey}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(expectedValue);
    }

    [Fact]
    public void Get_WhenPlaceholderNotFound_ShouldFallbackToConfiguration()
    {
        // Arrange
        const string configValue = "config-value";
        _placeholders.Setup(x => x.Get("{ConfigKey}"))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{ConfigKey}")));
        _configuration.Setup(x => x["ConfigKey"]).Returns(configValue);

        // Act
        var result = _configAwarePlaceholders.Get("{ConfigKey}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(configValue);
    }

    [Fact]
    public void Get_WhenPlaceholderAndConfigNotFound_ShouldReturnError()
    {
        // Arrange
        _placeholders.Setup(x => x.Get("{MissingKey}"))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{MissingKey}")));
        _configuration.Setup(x => x["MissingKey"]).Returns((string)null);

        // Act
        var result = _configAwarePlaceholders.Get("{MissingKey}");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CouldNotFindPlaceholderError>();
    }

    [Fact]
    public void Get_ShouldCleanBracesFromKeyWhenQueryingConfig()
    {
        // Arrange
        _placeholders.Setup(x => x.Get("{AppSettings:ConnectionString}"))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{AppSettings:ConnectionString}")));
        _configuration.Setup(x => x["AppSettings:ConnectionString"]).Returns("connection-string-value");

        // Act
        var result = _configAwarePlaceholders.Get("{AppSettings:ConnectionString}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("connection-string-value");
    }

    [Fact]
    public void Get_WithNestedBraces_ShouldCleanAllBraces()
    {
        // Arrange
        _placeholders.Setup(x => x.Get("{{NestedKey}}"))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{{NestedKey}}")));
        _configuration.Setup(x => x["NestedKey"]).Returns("nested-value");

        // Act
        var result = _configAwarePlaceholders.Get("{{NestedKey}}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("nested-value");
    }

    [Fact]
    public void Get_WithEmptyKey_ShouldDelegateToPlaceholders()
    {
        // Arrange
        _placeholders.Setup(x => x.Get(""))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("")));

        // Act
        var result = _configAwarePlaceholders.Get("");

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_PlaceholderPriority_ShouldPreferPlaceholderOverConfig()
    {
        // Arrange
        const string placeholderValue = "from-placeholder";
        const string configValue = "from-config";

        _placeholders.Setup(x => x.Get("{SameKey}"))
            .Returns(new OkResponse<string>(placeholderValue));
        _configuration.Setup(x => x["SameKey"]).Returns(configValue);

        // Act
        var result = _configAwarePlaceholders.Get("{SameKey}");

        // Assert
        result.Data.Should().Be(placeholderValue);
        _configuration.Verify(x => x["SameKey"], Times.Never);
    }

    #endregion

    #region Get(string key, DownstreamRequest request) Tests

    [Fact]
    public void Get_WithRequest_WhenPlaceholderFound_ShouldReturnPlaceholderValue()
    {
        // Arrange
        const string expectedValue = "request-placeholder-value";
        var request = CreateDownstreamRequest();
        _placeholders.Setup(x => x.Get("{TestKey}", request))
            .Returns(new OkResponse<string>(expectedValue));

        // Act
        var result = _configAwarePlaceholders.Get("{TestKey}", request);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(expectedValue);
    }

    [Fact]
    public void Get_WithRequest_WhenPlaceholderNotFound_ShouldFallbackToConfiguration()
    {
        // Arrange
        const string configValue = "config-value-for-request";
        var request = CreateDownstreamRequest();
        _placeholders.Setup(x => x.Get("{ConfigKey}", request))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{ConfigKey}")));
        _configuration.Setup(x => x["ConfigKey"]).Returns(configValue);

        // Act
        var result = _configAwarePlaceholders.Get("{ConfigKey}", request);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(configValue);
    }

    [Fact]
    public void Get_WithRequest_WhenBothNotFound_ShouldReturnError()
    {
        // Arrange
        var request = CreateDownstreamRequest();
        _placeholders.Setup(x => x.Get("{MissingKey}", request))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{MissingKey}")));
        _configuration.Setup(x => x["MissingKey"]).Returns((string)null);

        // Act
        var result = _configAwarePlaceholders.Get("{MissingKey}", request);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WithRequest_ShouldCleanBracesFromKeyForConfig()
    {
        // Arrange
        var request = CreateDownstreamRequest();
        _placeholders.Setup(x => x.Get("{Setting}", request))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{Setting}")));
        _configuration.Setup(x => x["Setting"]).Returns("setting-value");

        // Act
        var result = _configAwarePlaceholders.Get("{Setting}", request);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("setting-value");
    }

    #endregion

    #region Add Tests

    [Fact]
    public void Add_ShouldDelegateToUnderlyingPlaceholders()
    {
        // Arrange
        Func<Response<string>> func = () => new OkResponse<string>("value");
        _placeholders.Setup(x => x.Add("{NewPlaceholder}", func))
            .Returns(new OkResponse());

        // Act
        var result = _configAwarePlaceholders.Add("{NewPlaceholder}", func);

        // Assert
        result.IsError.Should().BeFalse();
        _placeholders.Verify(x => x.Add("{NewPlaceholder}", func), Times.Once);
    }

    [Fact]
    public void Add_WhenUnderlyingFails_ShouldReturnError()
    {
        // Arrange
        Func<Response<string>> func = () => new OkResponse<string>("value");
        _placeholders.Setup(x => x.Add("{ExistingPlaceholder}", func))
            .Returns(new ErrorResponse(new CannotAddPlaceholderError("Already exists")));

        // Act
        var result = _configAwarePlaceholders.Add("{ExistingPlaceholder}", func);

        // Assert
        result.IsError.Should().BeTrue();
    }

    #endregion

    #region Remove Tests

    [Fact]
    public void Remove_ShouldDelegateToUnderlyingPlaceholders()
    {
        // Arrange
        _placeholders.Setup(x => x.Remove("{ToRemove}"))
            .Returns(new OkResponse());

        // Act
        var result = _configAwarePlaceholders.Remove("{ToRemove}");

        // Assert
        result.IsError.Should().BeFalse();
        _placeholders.Verify(x => x.Remove("{ToRemove}"), Times.Once);
    }

    [Fact]
    public void Remove_WhenUnderlyingFails_ShouldReturnError()
    {
        // Arrange
        _placeholders.Setup(x => x.Remove("{NonExisting}"))
            .Returns(new ErrorResponse(new CannotRemovePlaceholderError("Does not exist")));

        // Act
        var result = _configAwarePlaceholders.Remove("{NonExisting}");

        // Assert
        result.IsError.Should().BeTrue();
    }

    #endregion

    #region Configuration Key Format Tests

    [Fact]
    public void Get_ConfigKeyWithColons_ShouldWorkWithNestedConfiguration()
    {
        // Arrange
        _placeholders.Setup(x => x.Get("{Section:Subsection:Key}"))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{Section:Subsection:Key}")));
        _configuration.Setup(x => x["Section:Subsection:Key"]).Returns("nested-config-value");

        // Act
        var result = _configAwarePlaceholders.Get("{Section:Subsection:Key}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("nested-config-value");
    }

    [Fact]
    public void Get_ConfigKeyWithSpecialCharacters_ShouldBeCleanedProperly()
    {
        // Arrange
        _placeholders.Setup(x => x.Get("{Key_With-Special.Chars}"))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{Key_With-Special.Chars}")));
        _configuration.Setup(x => x["Key_With-Special.Chars"]).Returns("special-value");

        // Act
        var result = _configAwarePlaceholders.Get("{Key_With-Special.Chars}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("special-value");
    }

    [Fact]
    public void Get_EmptyConfigValue_ShouldReturnEmptyString()
    {
        // Arrange
        _placeholders.Setup(x => x.Get("{EmptyKey}"))
            .Returns(new ErrorResponse<string>(new CouldNotFindPlaceholderError("{EmptyKey}")));
        _configuration.Setup(x => x["EmptyKey"]).Returns(string.Empty);

        // Act
        var result = _configAwarePlaceholders.Get("{EmptyKey}");

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(string.Empty);
    }

    #endregion

    #region Helper Methods

    private static DownstreamRequest CreateDownstreamRequest()
    {
        var httpRequestMessage = new HttpRequestMessage
        {
            RequestUri = new Uri("http://localhost:5000/api/values")
        };
        return new DownstreamRequest(httpRequestMessage);
    }

    #endregion
}
