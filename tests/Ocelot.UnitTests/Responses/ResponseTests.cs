using FluentAssertions;
using Ocelot.Errors;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Responses;

/// <summary>
/// Tests for the base Response class and Response<T> class.
/// </summary>
public class ResponseTests
{
    // Test helper: concrete implementation of abstract Error class
    private class TestError : Error
    {
        public TestError(string message, OcelotErrorCode code, int httpStatusCode = 400)
            : base(message, code, httpStatusCode)
        {
        }
    }

    #region OkResponse Tests

    [Fact]
    public void OkResponse_Constructor_ShouldCreateResponseWithEmptyErrorList()
    {
        // Arrange & Act
        var response = new OkResponse();

        // Assert
        response.Errors.Should().NotBeNull();
        response.Errors.Should().BeEmpty();
    }

    [Fact]
    public void OkResponse_IsError_ShouldReturnFalse()
    {
        // Arrange
        var response = new OkResponse();

        // Act
        var isError = response.IsError;

        // Assert
        isError.Should().BeFalse();
    }

    #endregion

    #region OkResponse<T> Tests

    [Fact]
    public void OkResponseT_Constructor_ShouldStoreData()
    {
        // Arrange
        const string testData = "test data";

        // Act
        var response = new OkResponse<string>(testData);

        // Assert
        response.Data.Should().Be(testData);
    }

    [Fact]
    public void OkResponseT_Constructor_ShouldCreateResponseWithEmptyErrorList()
    {
        // Arrange & Act
        var response = new OkResponse<int>(42);

        // Assert
        response.Errors.Should().NotBeNull();
        response.Errors.Should().BeEmpty();
    }

    [Fact]
    public void OkResponseT_IsError_ShouldReturnFalse()
    {
        // Arrange
        var response = new OkResponse<bool>(true);

        // Act
        var isError = response.IsError;

        // Assert
        isError.Should().BeFalse();
    }

    [Fact]
    public void OkResponseT_Constructor_WithNullData_ShouldStoreNull()
    {
        // Arrange & Act
        var response = new OkResponse<string>(null);

        // Assert
        response.Data.Should().BeNull();
        response.IsError.Should().BeFalse();
    }

    [Fact]
    public void OkResponseT_Constructor_WithReferenceType_ShouldStoreReference()
    {
        // Arrange
        var testObject = new List<int> { 1, 2, 3 };

        // Act
        var response = new OkResponse<List<int>>(testObject);

        // Assert
        response.Data.Should().BeSameAs(testObject);
    }

    [Fact]
    public void OkResponseT_Constructor_WithValueType_ShouldStoreValue()
    {
        // Arrange
        const int testValue = 12345;

        // Act
        var response = new OkResponse<int>(testValue);

        // Assert
        response.Data.Should().Be(testValue);
    }

    [Fact]
    public void OkResponseT_Constructor_WithComplexObject_ShouldStoreObject()
    {
        // Arrange
        var complexObject = new { Name = "Test", Value = 42 };

        // Act
        var response = new OkResponse<object>(complexObject);

        // Assert
        response.Data.Should().Be(complexObject);
        response.IsError.Should().BeFalse();
    }

    #endregion

    #region ErrorResponse Tests

    [Fact]
    public void ErrorResponse_SingleErrorConstructor_ShouldStoreError()
    {
        // Arrange
        var error = new TestError("Test error", OcelotErrorCode.UnknownError);

        // Act
        var response = new ErrorResponse(error);

        // Assert
        response.Errors.Should().ContainSingle();
        response.Errors[0].Should().Be(error);
    }

    [Fact]
    public void ErrorResponse_SingleErrorConstructor_IsError_ShouldReturnTrue()
    {
        // Arrange
        var error = new TestError("Test error", OcelotErrorCode.UnknownError);

        // Act
        var response = new ErrorResponse(error);

        // Assert
        response.IsError.Should().BeTrue();
    }

    [Fact]
    public void ErrorResponse_ListErrorConstructor_ShouldStoreAllErrors()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError),
            new TestError("Error 2", OcelotErrorCode.UnableToCompleteRequestError),
            new TestError("Error 3", OcelotErrorCode.UnauthenticatedError)
        };

        // Act
        var response = new ErrorResponse(errors);

        // Assert
        response.Errors.Should().HaveCount(3);
        response.Errors.Should().BeEquivalentTo(errors);
    }

    [Fact]
    public void ErrorResponse_ListErrorConstructor_IsError_ShouldReturnTrue()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError)
        };

        // Act
        var response = new ErrorResponse(errors);

        // Assert
        response.IsError.Should().BeTrue();
    }

    [Fact]
    public void ErrorResponse_ListErrorConstructor_WithEmptyList_IsError_ShouldReturnFalse()
    {
        // Arrange
        var errors = new List<Error>();

        // Act
        var response = new ErrorResponse(errors);

        // Assert
        response.IsError.Should().BeFalse();
        response.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ErrorResponse_ListErrorConstructor_WithNullList_ShouldCreateEmptyErrorList()
    {
        // Arrange & Act
        var response = new ErrorResponse((List<Error>)null);

        // Assert
        response.Errors.Should().NotBeNull();
        response.Errors.Should().BeEmpty();
        response.IsError.Should().BeFalse();
    }

    #endregion

    #region ErrorResponse<T> Tests

    [Fact]
    public void ErrorResponseT_SingleErrorConstructor_ShouldStoreError()
    {
        // Arrange
        var error = new TestError("Test error", OcelotErrorCode.UnknownError);

        // Act
        var response = new ErrorResponse<string>(error);

        // Assert
        response.Errors.Should().ContainSingle();
        response.Errors[0].Should().Be(error);
    }

    [Fact]
    public void ErrorResponseT_SingleErrorConstructor_IsError_ShouldReturnTrue()
    {
        // Arrange
        var error = new TestError("Test error", OcelotErrorCode.UnknownError);

        // Act
        var response = new ErrorResponse<int>(error);

        // Assert
        response.IsError.Should().BeTrue();
    }

    [Fact]
    public void ErrorResponseT_SingleErrorConstructor_Data_ShouldBeDefault()
    {
        // Arrange
        var error = new TestError("Test error", OcelotErrorCode.UnknownError);

        // Act
        var response = new ErrorResponse<string>(error);

        // Assert
        response.Data.Should().BeNull();
    }

    [Fact]
    public void ErrorResponseT_SingleErrorConstructor_WithValueType_Data_ShouldBeDefault()
    {
        // Arrange
        var error = new TestError("Test error", OcelotErrorCode.UnknownError);

        // Act
        var response = new ErrorResponse<int>(error);

        // Assert
        response.Data.Should().Be(default(int));
    }

    [Fact]
    public void ErrorResponseT_ListErrorConstructor_ShouldStoreAllErrors()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError),
            new TestError("Error 2", OcelotErrorCode.UnableToCompleteRequestError)
        };

        // Act
        var response = new ErrorResponse<bool>(errors);

        // Assert
        response.Errors.Should().HaveCount(2);
        response.Errors.Should().BeEquivalentTo(errors);
    }

    [Fact]
    public void ErrorResponseT_ListErrorConstructor_IsError_ShouldReturnTrue()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError)
        };

        // Act
        var response = new ErrorResponse<double>(errors);

        // Assert
        response.IsError.Should().BeTrue();
    }

    [Fact]
    public void ErrorResponseT_ListErrorConstructor_Data_ShouldBeDefault()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Error 1", OcelotErrorCode.UnknownError)
        };

        // Act
        var response = new ErrorResponse<List<string>>(errors);

        // Assert
        response.Data.Should().BeNull();
    }

    [Fact]
    public void ErrorResponseT_ListErrorConstructor_WithEmptyList_IsError_ShouldReturnFalse()
    {
        // Arrange
        var errors = new List<Error>();

        // Act
        var response = new ErrorResponse<string>(errors);

        // Assert
        response.IsError.Should().BeFalse();
        response.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ErrorResponseT_ListErrorConstructor_WithNullList_ShouldCreateEmptyErrorList()
    {
        // Arrange & Act
        var response = new ErrorResponse<int>((List<Error>)null);

        // Assert
        response.Errors.Should().NotBeNull();
        response.Errors.Should().BeEmpty();
        response.IsError.Should().BeFalse();
    }

    #endregion

    #region Edge Cases and Boundary Tests

    [Fact]
    public void ErrorResponse_WithMultipleErrors_ShouldPreserveOrder()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("First", OcelotErrorCode.UnknownError),
            new TestError("Second", OcelotErrorCode.UnableToCompleteRequestError),
            new TestError("Third", OcelotErrorCode.UnauthenticatedError)
        };

        // Act
        var response = new ErrorResponse(errors);

        // Assert
        response.Errors[0].Message.Should().Be("First");
        response.Errors[1].Message.Should().Be("Second");
        response.Errors[2].Message.Should().Be("Third");
    }

    [Fact]
    public void OkResponseT_WithEmptyString_ShouldStoreEmptyString()
    {
        // Arrange & Act
        var response = new OkResponse<string>(string.Empty);

        // Assert
        response.Data.Should().Be(string.Empty);
        response.IsError.Should().BeFalse();
    }

    [Fact]
    public void OkResponseT_WithDefaultValueType_ShouldStoreDefaultValue()
    {
        // Arrange & Act
        var response = new OkResponse<int>(default);

        // Assert
        response.Data.Should().Be(0);
        response.IsError.Should().BeFalse();
    }

    [Fact]
    public void ErrorResponseT_WithDifferentErrorCodes_ShouldStoreAll()
    {
        // Arrange
        var errors = new List<Error>
        {
            new TestError("Auth error", OcelotErrorCode.UnauthenticatedError, 401),
            new TestError("Not found error", OcelotErrorCode.UnableToFindDownstreamRouteError, 404),
            new TestError("Validation error", OcelotErrorCode.FileValidationFailedError, 400)
        };

        // Act
        var response = new ErrorResponse<object>(errors);

        // Assert
        response.Errors.Should().HaveCount(3);
        response.Errors[0].Code.Should().Be(OcelotErrorCode.UnauthenticatedError);
        response.Errors[1].Code.Should().Be(OcelotErrorCode.UnableToFindDownstreamRouteError);
        response.Errors[2].Code.Should().Be(OcelotErrorCode.FileValidationFailedError);
    }

    [Fact]
    public void Response_ErrorsProperty_ShouldBeMutableList()
    {
        // Arrange
        var response = new OkResponse();

        // Act - This tests that the Errors list is accessible and can be modified
        // (though in practice, this might not be desired behavior)
        var initialCount = response.Errors.Count;
        response.Errors.Add(new TestError("Added error", OcelotErrorCode.UnknownError));

        // Assert
        response.Errors.Should().HaveCount(initialCount + 1);
        // Note: After adding an error, IsError should now return true
        response.IsError.Should().BeTrue();
    }

    #endregion
}
