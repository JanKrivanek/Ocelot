using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.Parser;
using Ocelot.Errors;
using Ocelot.Logging;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="ClaimsToThingCreator"/> class.
/// </summary>
public class ClaimsToThingCreatorTests
{
    private readonly Mock<IClaimToThingConfigurationParser> _mockParser;
    private readonly Mock<IOcelotLoggerFactory> _mockLoggerFactory;
    private readonly Mock<IOcelotLogger> _mockLogger;
    private readonly ClaimsToThingCreator _creator;

    public ClaimsToThingCreatorTests()
    {
        _mockParser = new Mock<IClaimToThingConfigurationParser>();
        _mockLoggerFactory = new Mock<IOcelotLoggerFactory>();
        _mockLogger = new Mock<IOcelotLogger>();

        _mockLoggerFactory.Setup(x => x.CreateLogger<ClaimsToThingCreator>())
            .Returns(_mockLogger.Object);

        _creator = new ClaimsToThingCreator(_mockParser.Object, _mockLoggerFactory.Object);
    }

    [Fact]
    public void Create_WithValidInput_ShouldReturnListOfClaimToThing()
    {
        // Arrange
        var input = new Dictionary<string, string>
        {
            { "HeaderKey", "Claims[sub] > value" },
        };

        var claimToThing = new ClaimToThing("HeaderKey", "sub", string.Empty, 0);
        _mockParser.Setup(x => x.Extract("HeaderKey", "Claims[sub] > value"))
            .Returns(new OkResponse<ClaimToThing>(claimToThing));

        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().HaveCount(1);
        result[0].ExistingKey.Should().Be("HeaderKey");
        result[0].NewKey.Should().Be("sub");
    }

    [Fact]
    public void Create_WithMultipleValidInputs_ShouldReturnAllClaimToThings()
    {
        // Arrange
        var input = new Dictionary<string, string>
        {
            { "HeaderKey1", "Claims[sub] > value" },
            { "HeaderKey2", "Claims[email] > value" },
            { "HeaderKey3", "Claims[role] > value" },
        };

        _mockParser.Setup(x => x.Extract("HeaderKey1", "Claims[sub] > value"))
            .Returns(new OkResponse<ClaimToThing>(new ClaimToThing("HeaderKey1", "sub", string.Empty, 0)));
        _mockParser.Setup(x => x.Extract("HeaderKey2", "Claims[email] > value"))
            .Returns(new OkResponse<ClaimToThing>(new ClaimToThing("HeaderKey2", "email", string.Empty, 0)));
        _mockParser.Setup(x => x.Extract("HeaderKey3", "Claims[role] > value"))
            .Returns(new OkResponse<ClaimToThing>(new ClaimToThing("HeaderKey3", "role", string.Empty, 0)));

        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(x => x.NewKey == "sub");
        result.Should().Contain(x => x.NewKey == "email");
        result.Should().Contain(x => x.NewKey == "role");
    }

    [Fact]
    public void Create_WithEmptyInput_ShouldReturnEmptyList()
    {
        // Arrange
        var input = new Dictionary<string, string>();

        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Create_WhenParserReturnsError_ShouldSkipAndLogDebug()
    {
        // Arrange
        var input = new Dictionary<string, string>
        {
            { "InvalidKey", "invalid value" },
        };

        _mockParser.Setup(x => x.Extract("InvalidKey", "invalid value"))
            .Returns(new ErrorResponse<ClaimToThing>(new FakeError()));

        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().BeEmpty();
        _mockLogger.Verify(x => x.LogDebug(It.IsAny<Func<string>>()), Times.Once);
    }

    [Fact]
    public void Create_WhenSomeInputsAreValid_ShouldReturnOnlyValidOnes()
    {
        // Arrange
        var input = new Dictionary<string, string>
        {
            { "ValidKey", "Claims[sub] > value" },
            { "InvalidKey", "invalid value" },
            { "AnotherValidKey", "Claims[email] > value" },
        };

        _mockParser.Setup(x => x.Extract("ValidKey", "Claims[sub] > value"))
            .Returns(new OkResponse<ClaimToThing>(new ClaimToThing("ValidKey", "sub", string.Empty, 0)));
        _mockParser.Setup(x => x.Extract("InvalidKey", "invalid value"))
            .Returns(new ErrorResponse<ClaimToThing>(new FakeError()));
        _mockParser.Setup(x => x.Extract("AnotherValidKey", "Claims[email] > value"))
            .Returns(new OkResponse<ClaimToThing>(new ClaimToThing("AnotherValidKey", "email", string.Empty, 0)));

        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(x => x.NewKey == "sub");
        result.Should().Contain(x => x.NewKey == "email");
    }

    [Fact]
    public void Create_WithClaimToThingContainingDelimiter_ShouldReturnCorrectly()
    {
        // Arrange
        var input = new Dictionary<string, string>
        {
            { "HeaderKey", "Claims[roles] > value[0] > |" },
        };

        var claimToThing = new ClaimToThing("HeaderKey", "roles", "|", 0);
        _mockParser.Setup(x => x.Extract("HeaderKey", "Claims[roles] > value[0] > |"))
            .Returns(new OkResponse<ClaimToThing>(claimToThing));

        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().HaveCount(1);
        result[0].Delimiter.Should().Be("|");
    }

    [Fact]
    public void Create_WithClaimToThingContainingIndex_ShouldReturnCorrectly()
    {
        // Arrange
        var input = new Dictionary<string, string>
        {
            { "HeaderKey", "Claims[roles] > value[2] > |" },
        };

        var claimToThing = new ClaimToThing("HeaderKey", "roles", "|", 2);
        _mockParser.Setup(x => x.Extract("HeaderKey", "Claims[roles] > value[2] > |"))
            .Returns(new OkResponse<ClaimToThing>(claimToThing));

        // Act
        var result = _creator.Create(input);

        // Assert
        result.Should().HaveCount(1);
        result[0].Index.Should().Be(2);
    }

    [Fact]
    public void Create_ShouldCallParserForEachInput()
    {
        // Arrange
        var input = new Dictionary<string, string>
        {
            { "Key1", "Value1" },
            { "Key2", "Value2" },
            { "Key3", "Value3" },
        };

        _mockParser.Setup(x => x.Extract(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(new ErrorResponse<ClaimToThing>(new FakeError()));

        // Act
        _creator.Create(input);

        // Assert
        _mockParser.Verify(x => x.Extract("Key1", "Value1"), Times.Once);
        _mockParser.Verify(x => x.Extract("Key2", "Value2"), Times.Once);
        _mockParser.Verify(x => x.Extract("Key3", "Value3"), Times.Once);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IClaimsToThingCreator>();
    }

    private class FakeError : Error
    {
        public FakeError() : base("Fake error", OcelotErrorCode.CannotAddDataError, 500)
        {
        }
    }
}
