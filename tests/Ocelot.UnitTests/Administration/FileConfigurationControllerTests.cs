using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Ocelot.Administration;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Repository;
using Ocelot.Configuration.Setter;
using Ocelot.Errors;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Administration;

/// <summary>
/// Tests for <see cref="FileConfigurationController"/>.
/// </summary>
public class FileConfigurationControllerTests
{
    private readonly Mock<IFileConfigurationRepository> _mockRepo;
    private readonly Mock<IFileConfigurationSetter> _mockSetter;
    private readonly FileConfigurationController _controller;

    public FileConfigurationControllerTests()
    {
        _mockRepo = new Mock<IFileConfigurationRepository>();
        _mockSetter = new Mock<IFileConfigurationSetter>();
        _controller = new FileConfigurationController(_mockRepo.Object, _mockSetter.Object);
    }

    [Fact]
    public async Task Get_WhenSuccessful_ReturnsOkObjectResultWithConfiguration()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = "/api/test",
                    UpstreamPathTemplate = "/test"
                }
            }
        };
        var response = new OkResponse<FileConfiguration>(fileConfiguration);
        _mockRepo.Setup(x => x.Get()).ReturnsAsync(response);

        // Act
        var result = await _controller.Get();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult.Value.Should().Be(fileConfiguration);
    }

    [Fact]
    public async Task Get_WhenError_ReturnsBadRequestObjectResultWithErrors()
    {
        // Arrange
        var errors = new List<Error> { new TestError("Something went wrong") };
        var response = new ErrorResponse<FileConfiguration>(errors);
        _mockRepo.Setup(x => x.Get()).ReturnsAsync(response);

        // Act
        var result = await _controller.Get();

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badResult = result as BadRequestObjectResult;
        badResult.Value.Should().BeEquivalentTo(errors);
    }

    [Fact]
    public async Task Post_WhenSuccessful_ReturnsOkObjectResultWithConfiguration()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute
                {
                    DownstreamPathTemplate = "/api/test",
                    UpstreamPathTemplate = "/test"
                }
            }
        };
        var response = new OkResponse();
        _mockSetter.Setup(x => x.Set(fileConfiguration)).ReturnsAsync(response);

        // Act
        var result = await _controller.Post(fileConfiguration);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult.Value.Should().Be(fileConfiguration);
    }

    [Fact]
    public async Task Post_WhenError_ReturnsBadRequestObjectResultWithErrors()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();
        var errors = new List<Error> { new TestError("Validation failed") };
        var response = new ErrorResponse(errors);
        _mockSetter.Setup(x => x.Set(fileConfiguration)).ReturnsAsync(response);

        // Act
        var result = await _controller.Post(fileConfiguration);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badResult = result as BadRequestObjectResult;
        badResult.Value.Should().BeEquivalentTo(errors);
    }

    [Fact]
    public async Task Post_WhenExceptionThrown_ReturnsBadRequestObjectResultWithExceptionDetails()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();
        var exceptionMessage = "Test exception message";
        _mockSetter.Setup(x => x.Set(fileConfiguration)).ThrowsAsync(new Exception(exceptionMessage));

        // Act
        var result = await _controller.Post(fileConfiguration);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badResult = result as BadRequestObjectResult;
        var resultValue = badResult.Value as string;
        resultValue.Should().Contain(exceptionMessage);
    }

    [Fact]
    public async Task Post_WhenNullConfiguration_SetsNullConfiguration()
    {
        // Arrange
        FileConfiguration fileConfiguration = null;
        var response = new OkResponse();
        _mockSetter.Setup(x => x.Set(null)).ReturnsAsync(response);

        // Act
        var result = await _controller.Post(fileConfiguration);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult.Value.Should().BeNull();
    }

    [Fact]
    public async Task Post_WhenEmptyConfiguration_SetsEmptyConfiguration()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();
        var response = new OkResponse();
        _mockSetter.Setup(x => x.Set(fileConfiguration)).ReturnsAsync(response);

        // Act
        var result = await _controller.Post(fileConfiguration);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult.Value.Should().Be(fileConfiguration);
    }

    private class TestError : Error
    {
        public TestError(string message) : base(message, OcelotErrorCode.UnknownError, 500)
        {
        }
    }
}
