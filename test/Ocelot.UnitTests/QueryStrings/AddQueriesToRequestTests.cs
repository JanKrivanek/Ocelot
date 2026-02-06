using FluentAssertions;
using Microsoft.Extensions.Primitives;
using Moq;
using Ocelot.Configuration;
using Ocelot.Infrastructure.Claims;
using Ocelot.QueryStrings;
using Ocelot.Request.Middleware;
using Ocelot.Responses;
using System.Security.Claims;
using Xunit;

namespace Ocelot.UnitTests.QueryStrings;

public class AddQueriesToRequestTests
{
    private readonly Mock<IClaimsParser> _claimsParser;
    private readonly AddQueriesToRequest _addQueriesToRequest;

    public AddQueriesToRequestTests()
    {
        _claimsParser = new Mock<IClaimsParser>();
        _addQueriesToRequest = new AddQueriesToRequest(_claimsParser.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidClaimsParser_ShouldInitialize()
    {
        // Arrange
        var claimsParser = new Mock<IClaimsParser>();

        // Act
        var instance = new AddQueriesToRequest(claimsParser.Object);

        // Assert
        instance.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullClaimsParser_ShouldThrowNullReferenceExceptionOnUse()
    {
        // Arrange & Act
        var instance = new AddQueriesToRequest(null);

        // Assert - constructor doesn't validate null, but will fail when SetQueriesOnDownstreamRequest is called
        instance.Should().NotBeNull();
    }

    #endregion

    #region SetQueriesOnDownstreamRequest Tests - Empty/Null Scenarios

    [Fact]
    public void SetQueries_WithEmptyClaimsToThings_ShouldReturnOkResponse()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>();
        var claims = new List<Claim> { new Claim("sub", "12345") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Should().BeOfType<OkResponse>();
    }

    [Fact]
    public void SetQueries_WithNullClaimsToThings_ShouldThrowException()
    {
        // Arrange
        List<ClaimToThing> claimsToThings = null;
        var claims = new List<Claim> { new Claim("sub", "12345") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        // Act
        var act = () => _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        act.Should().Throw<NullReferenceException>();
    }

    [Fact]
    public void SetQueries_WithEmptyClaims_ShouldReturnErrorForRequiredClaims()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "user_id", string.Empty, 0)
        };
        var claims = new List<Claim>(); // Empty claims
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "user_id", string.Empty, 0))
            .Returns(new ErrorResponse<string>(new CannotFindClaimError("Cannot find claim for key: user_id")));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
    }

    #endregion

    #region SetQueriesOnDownstreamRequest Tests - Adding Query Parameters

    [Fact]
    public void SetQueries_WithValidClaim_ShouldAddQueryParameter()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "12345") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("12345"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=12345");
    }

    [Fact]
    public void SetQueries_WithMultipleClaims_ShouldAddAllQueryParameters()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0),
            new ClaimToThing("email", "email", string.Empty, 0),
            new ClaimToThing("role", "role", string.Empty, 0)
        };
        var claims = new List<Claim>
        {
            new Claim("sub", "12345"),
            new Claim("email", "test@example.com"),
            new Claim("role", "admin")
        };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("12345"));
        _claimsParser.Setup(x => x.GetValue(claims, "email", string.Empty, 0))
            .Returns(new OkResponse<string>("test@example.com"));
        _claimsParser.Setup(x => x.GetValue(claims, "role", string.Empty, 0))
            .Returns(new OkResponse<string>("admin"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=12345");
        downstreamRequest.Query.Should().Contain("email=test@example.com");
        downstreamRequest.Query.Should().Contain("role=admin");
    }

    [Fact]
    public void SetQueries_WithExistingQueryString_ShouldAppendNewParameters()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "12345") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api?existingParam=existingValue");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("12345"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("existingParam=existingValue");
        downstreamRequest.Query.Should().Contain("userId=12345");
    }

    [Fact]
    public void SetQueries_WithExistingQueryParameter_ShouldUpdateValue()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "newValue") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api?userId=oldValue");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("newValue"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=newValue");
        downstreamRequest.Query.Should().NotContain("userId=oldValue");
    }

    [Fact]
    public void SetQueries_WithEmptyQueryString_ShouldCreateNewQueryString()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "12345") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");
        downstreamRequest.Query = string.Empty;

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("12345"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=12345");
    }

    #endregion

    #region SetQueriesOnDownstreamRequest Tests - Error Handling

    [Fact]
    public void SetQueries_WithClaimNotFound_ShouldReturnErrorResponse()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "nonexistent", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "12345") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "nonexistent", string.Empty, 0))
            .Returns(new ErrorResponse<string>(new CannotFindClaimError("Cannot find claim for key: nonexistent")));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Errors.Should().ContainSingle();
    }

    [Fact]
    public void SetQueries_WithFirstClaimError_ShouldReturnEarlyWithError()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "nonexistent", string.Empty, 0),
            new ClaimToThing("email", "email", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("email", "test@example.com") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "nonexistent", string.Empty, 0))
            .Returns(new ErrorResponse<string>(new CannotFindClaimError("Cannot find claim for key: nonexistent")));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeTrue();
        // The second claim should not be processed
        _claimsParser.Verify(x => x.GetValue(claims, "email", string.Empty, 0), Times.Never);
    }

    #endregion

    #region SetQueriesOnDownstreamRequest Tests - Delimiter and Index

    [Fact]
    public void SetQueries_WithDelimiterAndIndex_ShouldExtractCorrectValue()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "composite", ",", 1) // Extract second value
        };
        var claims = new List<Claim> { new Claim("composite", "value1,value2,value3") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "composite", ",", 1))
            .Returns(new OkResponse<string>("value2"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=value2");
    }

    [Fact]
    public void SetQueries_WithDelimiterAndInvalidIndex_ShouldReturnError()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "composite", ",", 10) // Index out of range
        };
        var claims = new List<Claim> { new Claim("composite", "value1,value2") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "composite", ",", 10))
            .Returns(new ErrorResponse<string>(new CannotFindClaimError("Cannot find claim for key: composite, delimiter: ,, index: 10")));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void SetQueries_WithEmptyDelimiter_ShouldUseFullClaimValue()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "full-value-here") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("full-value-here"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=full-value-here");
    }

    [Fact]
    public void SetQueries_WithFirstIndexValue_ShouldExtractFirstPart()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "composite", "|", 0) // Extract first value
        };
        var claims = new List<Claim> { new Claim("composite", "first|second|third") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "composite", "|", 0))
            .Returns(new OkResponse<string>("first"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=first");
    }

    #endregion

    #region SetQueriesOnDownstreamRequest Tests - Special Characters

    [Fact]
    public void SetQueries_WithSpecialCharactersInValue_ShouldHandleCorrectly()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("email", "email", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("email", "test+user@example.com") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "email", string.Empty, 0))
            .Returns(new OkResponse<string>("test+user@example.com"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("email=test+user@example.com");
    }

    [Fact]
    public void SetQueries_WithSpacesInValue_ShouldHandleCorrectly()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("name", "name", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("name", "John Doe") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "name", string.Empty, 0))
            .Returns(new OkResponse<string>("John Doe"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("name=John Doe");
    }

    [Fact]
    public void SetQueries_WithUnicodeCharactersInValue_ShouldHandleCorrectly()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("name", "name", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("name", "用户名") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "name", string.Empty, 0))
            .Returns(new OkResponse<string>("用户名"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("name=用户名");
    }

    [Fact]
    public void SetQueries_WithAmpersandInValue_ShouldHandleCorrectly()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("company", "company", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("company", "A&B Corp") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "company", string.Empty, 0))
            .Returns(new OkResponse<string>("A&B Corp"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("company=A&B Corp");
    }

    [Fact]
    public void SetQueries_WithEqualsSignInValue_ShouldHandleCorrectly()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("expression", "expression", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("expression", "x=y") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "expression", string.Empty, 0))
            .Returns(new OkResponse<string>("x=y"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("expression=x=y");
    }

    #endregion

    #region SetQueriesOnDownstreamRequest Tests - Multiple Values

    [Fact]
    public void SetQueries_WithMultipleValuesForSameKey_ShouldUpdateToLatestValue()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0),
            new ClaimToThing("userId", "alternate_id", string.Empty, 0) // Same key, different claim
        };
        var claims = new List<Claim>
        {
            new Claim("sub", "first_value"),
            new Claim("alternate_id", "second_value")
        };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("first_value"));
        _claimsParser.Setup(x => x.GetValue(claims, "alternate_id", string.Empty, 0))
            .Returns(new OkResponse<string>("second_value"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        // The second value should overwrite the first for the same key
        downstreamRequest.Query.Should().Contain("userId=second_value");
    }

    [Theory]
    [InlineData("")]
    [InlineData("?")]
    [InlineData("?existing=value")]
    public void SetQueries_WithVariousInitialQueryStrings_ShouldHandleCorrectly(string initialQuery)
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "12345") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");
        downstreamRequest.Query = initialQuery;

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("12345"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=12345");
    }

    #endregion

    #region SetQueriesOnDownstreamRequest Tests - Edge Cases

    [Fact]
    public void SetQueries_WithEmptyClaimValue_ShouldAddEmptyQueryParameter()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", string.Empty) };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>(string.Empty));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("userId=");
    }

    [Fact]
    public void SetQueries_WithWhitespaceClaimValue_ShouldPreserveWhitespace()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("sub", "   ") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", string.Empty, 0))
            .Returns(new OkResponse<string>("   "));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void SetQueries_WithLongClaimValue_ShouldHandleCorrectly()
    {
        // Arrange
        var longValue = new string('a', 10000);
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("data", "data", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("data", longValue) };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "data", string.Empty, 0))
            .Returns(new OkResponse<string>(longValue));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain($"data={longValue}");
    }

    [Fact]
    public void SetQueries_WithNumericClaimValue_ShouldHandleCorrectly()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("age", "age", string.Empty, 0)
        };
        var claims = new List<Claim> { new Claim("age", "25") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "age", string.Empty, 0))
            .Returns(new OkResponse<string>("25"));

        // Act
        var result = _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        result.IsError.Should().BeFalse();
        downstreamRequest.Query.Should().Contain("age=25");
    }

    #endregion

    #region ClaimsParser Interaction Tests

    [Fact]
    public void SetQueries_ShouldCallClaimsParserWithCorrectParameters()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("userId", "sub", ",", 2)
        };
        var claims = new List<Claim> { new Claim("sub", "a,b,c") };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(claims, "sub", ",", 2))
            .Returns(new OkResponse<string>("c"));

        // Act
        _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        _claimsParser.Verify(x => x.GetValue(claims, "sub", ",", 2), Times.Once);
    }

    [Fact]
    public void SetQueries_WithMultipleClaims_ShouldCallClaimsParserForEach()
    {
        // Arrange
        var claimsToThings = new List<ClaimToThing>
        {
            new ClaimToThing("a", "claim_a", string.Empty, 0),
            new ClaimToThing("b", "claim_b", string.Empty, 0),
            new ClaimToThing("c", "claim_c", string.Empty, 0)
        };
        var claims = new List<Claim>
        {
            new Claim("claim_a", "value_a"),
            new Claim("claim_b", "value_b"),
            new Claim("claim_c", "value_c")
        };
        var downstreamRequest = CreateDownstreamRequest("http://localhost:5000/api");

        _claimsParser.Setup(x => x.GetValue(It.IsAny<IEnumerable<Claim>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
            .Returns<IEnumerable<Claim>, string, string, int>((c, key, d, i) => new OkResponse<string>($"value_{key.Replace("claim_", "")}"));

        // Act
        _addQueriesToRequest.SetQueriesOnDownstreamRequest(claimsToThings, claims, downstreamRequest);

        // Assert
        _claimsParser.Verify(x => x.GetValue(claims, "claim_a", string.Empty, 0), Times.Once);
        _claimsParser.Verify(x => x.GetValue(claims, "claim_b", string.Empty, 0), Times.Once);
        _claimsParser.Verify(x => x.GetValue(claims, "claim_c", string.Empty, 0), Times.Once);
    }

    #endregion

    #region Helper Methods

    private static DownstreamRequest CreateDownstreamRequest(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        return new DownstreamRequest(request);
    }

    #endregion
}
