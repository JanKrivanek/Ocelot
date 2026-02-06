using FluentAssertions;
using Ocelot.Errors;
using Xunit;

namespace Ocelot.UnitTests.Errors;

/// <summary>
/// Tests for <see cref="OcelotErrorCode"/> enumeration.
/// </summary>
public class OcelotErrorCodeTests
{
    [Fact]
    public void UnauthenticatedError_ShouldHaveValue_0()
    {
        // Assert
        ((int)OcelotErrorCode.UnauthenticatedError).Should().Be(0);
    }

    [Fact]
    public void UnknownError_ShouldHaveValue_1()
    {
        // Assert
        ((int)OcelotErrorCode.UnknownError).Should().Be(1);
    }

    [Fact]
    public void DownstreampathTemplateAlreadyUsedError_ShouldHaveValue_2()
    {
        // Assert
        ((int)OcelotErrorCode.DownstreampathTemplateAlreadyUsedError).Should().Be(2);
    }

    [Fact]
    public void UnableToFindDownstreamRouteError_ShouldHaveValue_3()
    {
        // Assert
        ((int)OcelotErrorCode.UnableToFindDownstreamRouteError).Should().Be(3);
    }

    [Fact]
    public void CannotAddDataError_ShouldHaveValue_4()
    {
        // Assert
        ((int)OcelotErrorCode.CannotAddDataError).Should().Be(4);
    }

    [Fact]
    public void CannotFindDataError_ShouldHaveValue_5()
    {
        // Assert
        ((int)OcelotErrorCode.CannotFindDataError).Should().Be(5);
    }

    [Fact]
    public void UnableToCompleteRequestError_ShouldHaveValue_6()
    {
        // Assert
        ((int)OcelotErrorCode.UnableToCompleteRequestError).Should().Be(6);
    }

    [Fact]
    public void UnableToCreateAuthenticationHandlerError_ShouldHaveValue_7()
    {
        // Assert
        ((int)OcelotErrorCode.UnableToCreateAuthenticationHandlerError).Should().Be(7);
    }

    [Fact]
    public void UnsupportedAuthenticationProviderError_ShouldHaveValue_8()
    {
        // Assert
        ((int)OcelotErrorCode.UnsupportedAuthenticationProviderError).Should().Be(8);
    }

    [Fact]
    public void CannotFindClaimError_ShouldHaveValue_9()
    {
        // Assert
        ((int)OcelotErrorCode.CannotFindClaimError).Should().Be(9);
    }

    [Fact]
    public void ParsingConfigurationHeaderError_ShouldHaveValue_10()
    {
        // Assert
        ((int)OcelotErrorCode.ParsingConfigurationHeaderError).Should().Be(10);
    }

    [Fact]
    public void NoInstructionsError_ShouldHaveValue_11()
    {
        // Assert
        ((int)OcelotErrorCode.NoInstructionsError).Should().Be(11);
    }

    [Fact]
    public void InstructionNotForClaimsError_ShouldHaveValue_12()
    {
        // Assert
        ((int)OcelotErrorCode.InstructionNotForClaimsError).Should().Be(12);
    }

    [Fact]
    public void UnauthorizedError_ShouldHaveValue_13()
    {
        // Assert
        ((int)OcelotErrorCode.UnauthorizedError).Should().Be(13);
    }

    [Fact]
    public void ClaimValueNotAuthorizedError_ShouldHaveValue_14()
    {
        // Assert
        ((int)OcelotErrorCode.ClaimValueNotAuthorizedError).Should().Be(14);
    }

    [Fact]
    public void ScopeNotAuthorizedError_ShouldHaveValue_15()
    {
        // Assert
        ((int)OcelotErrorCode.ScopeNotAuthorizedError).Should().Be(15);
    }

    [Fact]
    public void UserDoesNotHaveClaimError_ShouldHaveValue_16()
    {
        // Assert
        ((int)OcelotErrorCode.UserDoesNotHaveClaimError).Should().Be(16);
    }

    [Fact]
    public void DownstreamPathTemplateContainsSchemeError_ShouldHaveValue_17()
    {
        // Assert
        ((int)OcelotErrorCode.DownstreamPathTemplateContainsSchemeError).Should().Be(17);
    }

    [Fact]
    public void DownstreamPathNullOrEmptyError_ShouldHaveValue_18()
    {
        // Assert
        ((int)OcelotErrorCode.DownstreamPathNullOrEmptyError).Should().Be(18);
    }

    [Fact]
    public void DownstreamSchemeNullOrEmptyError_ShouldHaveValue_19()
    {
        // Assert
        ((int)OcelotErrorCode.DownstreamSchemeNullOrEmptyError).Should().Be(19);
    }

    [Fact]
    public void DownstreamHostNullOrEmptyError_ShouldHaveValue_20()
    {
        // Assert
        ((int)OcelotErrorCode.DownstreamHostNullOrEmptyError).Should().Be(20);
    }

    [Fact]
    public void ServicesAreNullError_ShouldHaveValue_21()
    {
        // Assert
        ((int)OcelotErrorCode.ServicesAreNullError).Should().Be(21);
    }

    [Fact]
    public void ServicesAreEmptyError_ShouldHaveValue_22()
    {
        // Assert
        ((int)OcelotErrorCode.ServicesAreEmptyError).Should().Be(22);
    }

    [Fact]
    public void UnableToFindServiceDiscoveryProviderError_ShouldHaveValue_23()
    {
        // Assert
        ((int)OcelotErrorCode.UnableToFindServiceDiscoveryProviderError).Should().Be(23);
    }

    [Fact]
    public void UnableToFindLoadBalancerError_ShouldHaveValue_24()
    {
        // Assert
        ((int)OcelotErrorCode.UnableToFindLoadBalancerError).Should().Be(24);
    }

    [Fact]
    public void RequestTimedOutError_ShouldHaveValue_25()
    {
        // Assert
        ((int)OcelotErrorCode.RequestTimedOutError).Should().Be(25);
    }

    [Fact]
    public void UnableToFindQoSProviderError_ShouldHaveValue_26()
    {
        // Assert
        ((int)OcelotErrorCode.UnableToFindQoSProviderError).Should().Be(26);
    }

    [Fact]
    public void UnmappableRequestError_ShouldHaveValue_27()
    {
        // Assert
        ((int)OcelotErrorCode.UnmappableRequestError).Should().Be(27);
    }

    [Fact]
    public void RateLimitOptionsError_ShouldHaveValue_28()
    {
        // Assert
        ((int)OcelotErrorCode.RateLimitOptionsError).Should().Be(28);
    }

    [Fact]
    public void PathTemplateDoesntStartWithForwardSlash_ShouldHaveValue_29()
    {
        // Assert
        ((int)OcelotErrorCode.PathTemplateDoesntStartWithForwardSlash).Should().Be(29);
    }

    [Fact]
    public void FileValidationFailedError_ShouldHaveValue_30()
    {
        // Assert
        ((int)OcelotErrorCode.FileValidationFailedError).Should().Be(30);
    }

    [Fact]
    public void UnableToFindDelegatingHandlerProviderError_ShouldHaveValue_31()
    {
        // Assert
        ((int)OcelotErrorCode.UnableToFindDelegatingHandlerProviderError).Should().Be(31);
    }

    [Fact]
    public void CouldNotFindPlaceholderError_ShouldHaveValue_32()
    {
        // Assert
        ((int)OcelotErrorCode.CouldNotFindPlaceholderError).Should().Be(32);
    }

    [Fact]
    public void CouldNotFindAggregatorError_ShouldHaveValue_33()
    {
        // Assert
        ((int)OcelotErrorCode.CouldNotFindAggregatorError).Should().Be(33);
    }

    [Fact]
    public void CannotAddPlaceholderError_ShouldHaveValue_34()
    {
        // Assert
        ((int)OcelotErrorCode.CannotAddPlaceholderError).Should().Be(34);
    }

    [Fact]
    public void CannotRemovePlaceholderError_ShouldHaveValue_35()
    {
        // Assert
        ((int)OcelotErrorCode.CannotRemovePlaceholderError).Should().Be(35);
    }

    [Fact]
    public void QuotaExceededError_ShouldHaveValue_36()
    {
        // Assert
        ((int)OcelotErrorCode.QuotaExceededError).Should().Be(36);
    }

    [Fact]
    public void RequestCanceled_ShouldHaveValue_37()
    {
        // Assert
        ((int)OcelotErrorCode.RequestCanceled).Should().Be(37);
    }

    [Fact]
    public void ConnectionToDownstreamServiceError_ShouldHaveValue_38()
    {
        // Assert
        ((int)OcelotErrorCode.ConnectionToDownstreamServiceError).Should().Be(38);
    }

    [Fact]
    public void CouldNotFindLoadBalancerCreator_ShouldHaveValue_39()
    {
        // Assert
        ((int)OcelotErrorCode.CouldNotFindLoadBalancerCreator).Should().Be(39);
    }

    [Fact]
    public void ErrorInvokingLoadBalancerCreator_ShouldHaveValue_40()
    {
        // Assert
        ((int)OcelotErrorCode.ErrorInvokingLoadBalancerCreator).Should().Be(40);
    }

    [Fact]
    public void PayloadTooLargeError_ShouldHaveValue_41()
    {
        // Assert
        ((int)OcelotErrorCode.PayloadTooLargeError).Should().Be(41);
    }

    [Fact]
    public void OcelotErrorCode_ShouldHaveExpectedCount_Of42Values()
    {
        // Arrange
        var values = Enum.GetValues(typeof(OcelotErrorCode));

        // Assert
        values.Length.Should().Be(42);
    }

    [Theory]
    [InlineData(OcelotErrorCode.UnauthenticatedError, "UnauthenticatedError")]
    [InlineData(OcelotErrorCode.UnknownError, "UnknownError")]
    [InlineData(OcelotErrorCode.RequestTimedOutError, "RequestTimedOutError")]
    [InlineData(OcelotErrorCode.PayloadTooLargeError, "PayloadTooLargeError")]
    public void OcelotErrorCode_ToString_ShouldReturnExpectedName(OcelotErrorCode code, string expectedName)
    {
        // Act
        var result = code.ToString();

        // Assert
        result.Should().Be(expectedName);
    }
}
