using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Errors;
using Ocelot.Request.Mapper;
using Ocelot.Requester;
using Xunit;

namespace Ocelot.UnitTests.Requester;

/// <summary>
/// Tests for <see cref="HttpExceptionToErrorMapper"/>.
/// </summary>
public class HttpExceptionToErrorMapperTests
{
    private HttpExceptionToErrorMapper _sut;
    private ServiceCollection _services;

    public HttpExceptionToErrorMapperTests()
    {
        _services = new ServiceCollection();
    }

    private void BuildSut()
    {
        var serviceProvider = _services.BuildServiceProvider();
        _sut = new HttpExceptionToErrorMapper(serviceProvider);
    }

    [Fact]
    public void Map_WithTimeoutException_ShouldReturnRequestTimedOutError()
    {
        // Arrange
        BuildSut();
        var exception = new TimeoutException("Request timed out");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<RequestTimedOutError>();
        result.Code.Should().Be(OcelotErrorCode.RequestTimedOutError);
        result.HttpStatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    [Fact]
    public void Map_WithOperationCanceledException_ShouldReturnRequestCanceledError()
    {
        // Arrange
        BuildSut();
        var exception = new OperationCanceledException("Operation was canceled");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<RequestCanceledError>();
        result.Code.Should().Be(OcelotErrorCode.RequestCanceled);
        result.HttpStatusCode.Should().Be(499);
    }

    [Fact]
    public void Map_WithTaskCanceledException_ShouldReturnRequestCanceledError()
    {
        // Arrange
        BuildSut();
        var exception = new TaskCanceledException("Task was canceled");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<RequestCanceledError>();
        result.Code.Should().Be(OcelotErrorCode.RequestCanceled);
    }

    [Fact]
    public void Map_WithHttpRequestException_ShouldReturnConnectionToDownstreamServiceError()
    {
        // Arrange
        BuildSut();
        var exception = new HttpRequestException("Connection refused");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<ConnectionToDownstreamServiceError>();
        result.Code.Should().Be(OcelotErrorCode.ConnectionToDownstreamServiceError);
        result.HttpStatusCode.Should().Be(502);
    }

    [Fact]
    public void Map_WithHttpRequestException_AndPayloadTooLargeInnerException_ShouldReturnPayloadTooLargeError()
    {
        // Arrange
        BuildSut();
        var innerException = new BadHttpRequestException("Request body too large", StatusCodes.Status413RequestEntityTooLarge);
        var exception = new HttpRequestException("Request failed", innerException);

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<PayloadTooLargeError>();
        result.Code.Should().Be(OcelotErrorCode.PayloadTooLargeError);
        result.HttpStatusCode.Should().Be(StatusCodes.Status413RequestEntityTooLarge);
    }

    [Fact]
    public void Map_WithUnknownException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new InvalidOperationException("Something went wrong");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
        result.Code.Should().Be(OcelotErrorCode.UnableToCompleteRequestError);
        result.HttpStatusCode.Should().Be(500);
    }

    [Fact]
    public void Map_WithCustomMapper_ShouldUseCustomMapper()
    {
        // Arrange
        var customMappers = new Dictionary<Type, Func<Exception, Error>>
        {
            { typeof(ArgumentException), ex => new TestError(ex.Message) }
        };
        _services.AddSingleton<IDictionary<Type, Func<Exception, Error>>>(customMappers);
        BuildSut();
        var exception = new ArgumentException("Invalid argument");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<TestError>();
        result.Message.Should().Be("Invalid argument");
    }

    [Fact]
    public void Map_WithCustomMapperAndMatchingException_ShouldPreferCustomMapper()
    {
        // Arrange
        var customMappers = new Dictionary<Type, Func<Exception, Error>>
        {
            { typeof(TimeoutException), ex => new TestError("Custom timeout error") }
        };
        _services.AddSingleton<IDictionary<Type, Func<Exception, Error>>>(customMappers);
        BuildSut();
        var exception = new TimeoutException("Request timed out");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<TestError>();
        result.Message.Should().Be("Custom timeout error");
    }

    [Fact]
    public void Map_WithNoCustomMappers_ShouldUseDefaultMapping()
    {
        // Arrange
        BuildSut();
        var exception = new TimeoutException("Request timed out");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<RequestTimedOutError>();
    }

    [Fact]
    public void Map_WithCustomOperationCanceledException_ShouldReturnRequestCanceledError()
    {
        // Arrange
        BuildSut();
        var exception = new CustomOperationCanceledException("Custom cancel");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<RequestCanceledError>();
    }

    [Fact]
    public void Map_WithAggregateException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new AggregateException("Multiple errors");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
    }

    [Fact]
    public void Map_WithNullReferenceException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new NullReferenceException("Object reference not set");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
    }

    [Fact]
    public void Map_WithArgumentNullException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new ArgumentNullException("param");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
    }

    [Fact]
    public void Map_WithFormatException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new FormatException("Invalid format");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
    }

    [Fact]
    public void Map_WithNotSupportedException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new NotSupportedException("Not supported");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
    }

    [Fact]
    public void Map_WithNotImplementedException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new NotImplementedException("Not implemented");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
    }

    [Fact]
    public void Map_WithIOException_ShouldReturnUnableToCompleteRequestError()
    {
        // Arrange
        BuildSut();
        var exception = new IOException("I/O error");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UnableToCompleteRequestError>();
    }

    [Fact]
    public void Map_ErrorMessage_ShouldContainExceptionDetails()
    {
        // Arrange
        BuildSut();
        var exception = new InvalidOperationException("Detailed error message");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Message.Should().Contain("exception");
    }

    [Fact]
    public void Map_TimeoutError_MessageShouldContainTimeout()
    {
        // Arrange
        BuildSut();
        var exception = new TimeoutException("Request timed out after 30 seconds");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Message.Should().Contain("Timeout");
    }

    [Fact]
    public void Map_ConnectionError_MessageShouldContainConnection()
    {
        // Arrange
        BuildSut();
        var exception = new HttpRequestException("Failed to connect to host");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Message.Should().Contain("connecting");
    }

    [Fact]
    public void Map_CanceledError_MessageShouldContainExceptionMessage()
    {
        // Arrange
        BuildSut();
        var exception = new OperationCanceledException("Operation was canceled by user");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Message.Should().Contain("canceled");
    }

    [Fact]
    public void Map_WithEmptyCustomMappers_ShouldUseDefaultMapping()
    {
        // Arrange
        var emptyMappers = new Dictionary<Type, Func<Exception, Error>>();
        _services.AddSingleton<IDictionary<Type, Func<Exception, Error>>>(emptyMappers);
        BuildSut();
        var exception = new TimeoutException("Timeout");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().BeOfType<RequestTimedOutError>();
    }

    [Fact]
    public void Map_WithMultipleCustomMappers_ShouldUseMatchingMapper()
    {
        // Arrange
        var customMappers = new Dictionary<Type, Func<Exception, Error>>
        {
            { typeof(ArgumentException), ex => new TestError("arg error") },
            { typeof(InvalidOperationException), ex => new TestError("invalid op error") },
            { typeof(NotSupportedException), ex => new TestError("not supported error") }
        };
        _services.AddSingleton<IDictionary<Type, Func<Exception, Error>>>(customMappers);
        BuildSut();
        var exception = new InvalidOperationException("Test");

        // Act
        var result = _sut.Map(exception);

        // Assert
        result.Should().BeOfType<TestError>();
        result.Message.Should().Be("invalid op error");
    }

    private class TestError : Error
    {
        public TestError(string message) : base(message, OcelotErrorCode.UnableToCompleteRequestError, 500)
        {
        }
    }

    private class CustomOperationCanceledException : OperationCanceledException
    {
        public CustomOperationCanceledException(string message) : base(message)
        {
        }
    }
}
