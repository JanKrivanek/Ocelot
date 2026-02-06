using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Claims;
using Ocelot.Configuration;
using Ocelot.Errors;
using Ocelot.Infrastructure.Claims;
using Ocelot.Responses;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.Claims;

/// <summary>
/// Tests for <see cref="AddClaimsToRequest"/>.
/// </summary>
public class AddClaimsToRequestTests
{
    private readonly Mock<IClaimsParser> _mockClaimsParser;
    private readonly AddClaimsToRequest _addClaimsToRequest;

    public AddClaimsToRequestTests()
    {
        _mockClaimsParser = new Mock<IClaimsParser>();
        _addClaimsToRequest = new AddClaimsToRequest(_mockClaimsParser.Object);
    }

    [Fact]
    public void SetClaimsOnContext_WithEmptyClaimsToThings_ReturnsOkResponse()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>();
        var context = CreateHttpContextWithClaims(new List<Claim>());

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        result.Should().BeOfType<OkResponse>();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void SetClaimsOnContext_WithValidClaim_AddsClaim()
    {
        // Arrange
        var claimToThing = new ClaimToThing("existingKey", "newKey", "", 0);
        var claimsToThings = new List<ClaimToThing> { claimToThing };
        var claims = new List<Claim> { new Claim("existingKey", "originalValue") };
        var context = CreateHttpContextWithClaims(claims);

        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "newKey", "", 0))
            .Returns(new OkResponse<string>("parsedValue"));

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        result.Should().BeOfType<OkResponse>();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void SetClaimsOnContext_WhenParserReturnsError_ReturnsErrorResponse()
    {
        // Arrange
        var claimToThing = new ClaimToThing("existingKey", "newKey", "", 0);
        var claimsToThings = new List<ClaimToThing> { claimToThing };
        var context = CreateHttpContextWithClaims(new List<Claim>());

        var errors = new List<Error> { new TestError("Parsing failed") };
        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "newKey", "", 0))
            .Returns(new ErrorResponse<string>(errors));

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        result.Should().BeOfType<ErrorResponse>();
        result.IsError.Should().BeTrue();
        result.Errors.Should().BeEquivalentTo(errors);
    }

    [Fact]
    public void SetClaimsOnContext_WhenExistingClaimExists_RemovesOldClaimAndAddsNew()
    {
        // Arrange
        var claimToThing = new ClaimToThing("role", "userRole", "", 0);
        var claimsToThings = new List<ClaimToThing> { claimToThing };
        var originalClaims = new List<Claim> { new Claim("role", "oldValue") };
        var context = CreateHttpContextWithClaims(originalClaims);

        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "userRole", "", 0))
            .Returns(new OkResponse<string>("newValue"));

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        result.Should().BeOfType<OkResponse>();
        var identity = context.User.Identity as ClaimsIdentity;
        identity.Should().NotBeNull();
        identity.FindFirst("role").Value.Should().Be("newValue");
    }

    [Fact]
    public void SetClaimsOnContext_WhenExistingClaimDoesNotExist_AddsNewClaim()
    {
        // Arrange
        var claimToThing = new ClaimToThing("newClaim", "sourceKey", ",", 1);
        var claimsToThings = new List<ClaimToThing> { claimToThing };
        var context = CreateHttpContextWithClaims(new List<Claim>());

        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "sourceKey", ",", 1))
            .Returns(new OkResponse<string>("claimValue"));

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        result.Should().BeOfType<OkResponse>();
        var identity = context.User.Identity as ClaimsIdentity;
        identity.Should().NotBeNull();
        identity.FindFirst("newClaim").Value.Should().Be("claimValue");
    }

    [Fact]
    public void SetClaimsOnContext_WithMultipleClaims_ProcessesAll()
    {
        // Arrange
        var claimToThing1 = new ClaimToThing("claim1", "source1", "", 0);
        var claimToThing2 = new ClaimToThing("claim2", "source2", "", 0);
        var claimsToThings = new List<ClaimToThing> { claimToThing1, claimToThing2 };
        var context = CreateHttpContextWithClaims(new List<Claim>());

        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "source1", "", 0))
            .Returns(new OkResponse<string>("value1"));
        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "source2", "", 0))
            .Returns(new OkResponse<string>("value2"));

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        result.Should().BeOfType<OkResponse>();
        var identity = context.User.Identity as ClaimsIdentity;
        identity.Should().NotBeNull();
        identity.FindFirst("claim1").Value.Should().Be("value1");
        identity.FindFirst("claim2").Value.Should().Be("value2");
    }

    [Fact]
    public void SetClaimsOnContext_WhenSecondClaimParsingFails_ReturnsErrorAfterFirst()
    {
        // Arrange
        var claimToThing1 = new ClaimToThing("claim1", "source1", "", 0);
        var claimToThing2 = new ClaimToThing("claim2", "source2", "", 0);
        var claimsToThings = new List<ClaimToThing> { claimToThing1, claimToThing2 };
        var context = CreateHttpContextWithClaims(new List<Claim>());

        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "source1", "", 0))
            .Returns(new OkResponse<string>("value1"));

        var errors = new List<Error> { new TestError("Second parsing failed") };
        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "source2", "", 0))
            .Returns(new ErrorResponse<string>(errors));

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        result.Should().BeOfType<ErrorResponse>();
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void SetClaimsOnContext_WithDelimiterAndIndex_PassesCorrectParameters()
    {
        // Arrange
        var claimToThing = new ClaimToThing("existingKey", "newKey", ",", 2);
        var claimsToThings = new List<ClaimToThing> { claimToThing };
        var context = CreateHttpContextWithClaims(new List<Claim>());

        _mockClaimsParser
            .Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "newKey", ",", 2))
            .Returns(new OkResponse<string>("parsedValue"));

        // Act
        var result = _addClaimsToRequest.SetClaimsOnContext(claimsToThings, context);

        // Assert
        _mockClaimsParser.Verify(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), "newKey", ",", 2), Times.Once);
    }

    private HttpContext CreateHttpContextWithClaims(List<Claim> claims)
    {
        var identity = new ClaimsIdentity(claims, "test");
        var principal = new ClaimsPrincipal(identity);
        var context = new DefaultHttpContext { User = principal };
        return context;
    }

    private class TestError : Error
    {
        public TestError(string message) : base(message, OcelotErrorCode.UnknownError, 500)
        {
        }
    }
}
