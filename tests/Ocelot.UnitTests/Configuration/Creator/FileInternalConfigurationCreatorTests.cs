using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Configuration.Creator;
using Ocelot.Configuration.File;
using Ocelot.Configuration.Validator;
using Ocelot.Errors;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Creator;

/// <summary>
/// Tests for the <see cref="FileInternalConfigurationCreator"/> class.
/// </summary>
public class FileInternalConfigurationCreatorTests
{
    private readonly Mock<IConfigurationValidator> _mockValidator;
    private readonly Mock<IRoutesCreator> _mockRoutesCreator;
    private readonly Mock<IAggregatesCreator> _mockAggregatesCreator;
    private readonly Mock<IDynamicsCreator> _mockDynamicsCreator;
    private readonly Mock<IConfigurationCreator> _mockConfigCreator;
    private readonly FileInternalConfigurationCreator _creator;

    public FileInternalConfigurationCreatorTests()
    {
        _mockValidator = new Mock<IConfigurationValidator>();
        _mockRoutesCreator = new Mock<IRoutesCreator>();
        _mockAggregatesCreator = new Mock<IAggregatesCreator>();
        _mockDynamicsCreator = new Mock<IDynamicsCreator>();
        _mockConfigCreator = new Mock<IConfigurationCreator>();

        _creator = new FileInternalConfigurationCreator(
            _mockValidator.Object,
            _mockRoutesCreator.Object,
            _mockAggregatesCreator.Object,
            _mockDynamicsCreator.Object,
            _mockConfigCreator.Object);
    }

    [Fact]
    public async Task Create_WithValidConfiguration_ShouldReturnOkResponse()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration
        {
            Routes = new List<FileRoute>
            {
                new FileRoute { UpstreamPathTemplate = "/api/values" },
            },
        };

        var validationResult = new ConfigurationValidationResult(false);
        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(validationResult));

        var routes = new List<Route>().AsReadOnly();
        _mockRoutesCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(routes);

        var aggregates = new List<Route>();
        _mockAggregatesCreator.Setup(x => x.Create(fileConfiguration, routes))
            .Returns(aggregates);

        var dynamicRoutes = new List<Route>().AsReadOnly();
        _mockDynamicsCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(dynamicRoutes);

        var internalConfig = new InternalConfiguration(Array.Empty<Route>());
        _mockConfigCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<Route[]>()))
            .Returns(internalConfig);

        // Act
        var result = await _creator.Create(fileConfiguration);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_WithInvalidConfiguration_ShouldReturnErrorResponse()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();

        var errors = new List<Error> { new FakeError("Validation error") };
        var validationResult = new ConfigurationValidationResult(true, errors);
        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(validationResult));

        // Act
        var result = await _creator.Create(fileConfiguration);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors.Should().HaveCount(1);
    }

    [Fact]
    public async Task Create_ShouldCallRoutesCreator()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();

        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(new ConfigurationValidationResult(false)));

        _mockRoutesCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(new List<Route>().AsReadOnly());
        _mockAggregatesCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<IReadOnlyList<Route>>()))
            .Returns(new List<Route>());
        _mockDynamicsCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(new List<Route>().AsReadOnly());
        _mockConfigCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<Route[]>()))
            .Returns(new InternalConfiguration(Array.Empty<Route>()));

        // Act
        await _creator.Create(fileConfiguration);

        // Assert
        _mockRoutesCreator.Verify(x => x.Create(fileConfiguration), Times.Once);
    }

    [Fact]
    public async Task Create_ShouldCallAggregatesCreator()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();
        var routes = new List<Route>().AsReadOnly();

        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(new ConfigurationValidationResult(false)));

        _mockRoutesCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(routes);
        _mockAggregatesCreator.Setup(x => x.Create(fileConfiguration, routes))
            .Returns(new List<Route>());
        _mockDynamicsCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(new List<Route>().AsReadOnly());
        _mockConfigCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<Route[]>()))
            .Returns(new InternalConfiguration(Array.Empty<Route>()));

        // Act
        await _creator.Create(fileConfiguration);

        // Assert
        _mockAggregatesCreator.Verify(x => x.Create(fileConfiguration, routes), Times.Once);
    }

    [Fact]
    public async Task Create_ShouldCallDynamicsCreator()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();

        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(new ConfigurationValidationResult(false)));

        _mockRoutesCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(new List<Route>().AsReadOnly());
        _mockAggregatesCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<IReadOnlyList<Route>>()))
            .Returns(new List<Route>());
        _mockDynamicsCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(new List<Route>().AsReadOnly());
        _mockConfigCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<Route[]>()))
            .Returns(new InternalConfiguration(Array.Empty<Route>()));

        // Act
        await _creator.Create(fileConfiguration);

        // Assert
        _mockDynamicsCreator.Verify(x => x.Create(fileConfiguration), Times.Once);
    }

    [Fact]
    public async Task Create_ShouldCallConfigurationCreator()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();

        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(new ConfigurationValidationResult(false)));

        _mockRoutesCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(new List<Route>().AsReadOnly());
        _mockAggregatesCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<IReadOnlyList<Route>>()))
            .Returns(new List<Route>());
        _mockDynamicsCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(new List<Route>().AsReadOnly());
        _mockConfigCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<Route[]>()))
            .Returns(new InternalConfiguration(Array.Empty<Route>()));

        // Act
        await _creator.Create(fileConfiguration);

        // Assert
        _mockConfigCreator.Verify(x => x.Create(fileConfiguration, It.IsAny<Route[]>()), Times.Once);
    }

    [Fact]
    public async Task Create_ShouldMergeAllRoutes()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();

        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(new ConfigurationValidationResult(false)));

        var downstreamRoute1 = new DownstreamRouteBuilder().WithKey("route1").Build();
        var downstreamRoute2 = new DownstreamRouteBuilder().WithKey("route2").Build();
        var downstreamRoute3 = new DownstreamRouteBuilder().WithKey("route3").Build();

        var routes = new List<Route> { new Route(downstreamRoute1) }.AsReadOnly();
        var aggregates = new List<Route> { new Route(downstreamRoute2) };
        var dynamicRoutes = new List<Route> { new Route(true, downstreamRoute3) }.AsReadOnly();

        _mockRoutesCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(routes);
        _mockAggregatesCreator.Setup(x => x.Create(fileConfiguration, routes))
            .Returns(aggregates);
        _mockDynamicsCreator.Setup(x => x.Create(fileConfiguration))
            .Returns(dynamicRoutes);

        Route[] capturedRoutes = null;
        _mockConfigCreator.Setup(x => x.Create(fileConfiguration, It.IsAny<Route[]>()))
            .Callback<FileConfiguration, Route[]>((cfg, r) => capturedRoutes = r)
            .Returns(new InternalConfiguration(Array.Empty<Route>()));

        // Act
        await _creator.Create(fileConfiguration);

        // Assert
        capturedRoutes.Should().HaveCount(3);
    }

    [Fact]
    public async Task Create_WhenValidatorReturnsError_ShouldNotCallCreators()
    {
        // Arrange
        var fileConfiguration = new FileConfiguration();
        var errors = new List<Error> { new FakeError("Validation error") };
        var validationResult = new ConfigurationValidationResult(true, errors);
        _mockValidator.Setup(x => x.IsValid(fileConfiguration))
            .ReturnsAsync(new OkResponse<ConfigurationValidationResult>(validationResult));

        // Act
        await _creator.Create(fileConfiguration);

        // Assert
        _mockRoutesCreator.Verify(x => x.Create(It.IsAny<FileConfiguration>()), Times.Never);
        _mockAggregatesCreator.Verify(x => x.Create(It.IsAny<FileConfiguration>(), It.IsAny<IReadOnlyList<Route>>()), Times.Never);
        _mockDynamicsCreator.Verify(x => x.Create(It.IsAny<FileConfiguration>()), Times.Never);
        _mockConfigCreator.Verify(x => x.Create(It.IsAny<FileConfiguration>(), It.IsAny<Route[]>()), Times.Never);
    }

    [Fact]
    public void ImplementsInterface()
    {
        // Assert
        _creator.Should().BeAssignableTo<IInternalConfigurationCreator>();
    }

    private class FakeError : Error
    {
        public FakeError(string message) : base(message, OcelotErrorCode.UnableToFindDownstreamRouteError, 500)
        {
        }
    }
}
