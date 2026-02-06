using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Ocelot.Infrastructure.RequestData;
using Ocelot.Logging;
using Xunit;

namespace Ocelot.UnitTests.Logging;

/// <summary>
/// Tests for <see cref="OcelotLoggerFactory"/>.
/// </summary>
public class OcelotLoggerFactoryTests
{
    private readonly Mock<ILoggerFactory> _mockLoggerFactory;
    private readonly Mock<IRequestScopedDataRepository> _mockRepository;
    private readonly Mock<ILogger> _mockLogger;

    public OcelotLoggerFactoryTests()
    {
        _mockLoggerFactory = new Mock<ILoggerFactory>();
        _mockRepository = new Mock<IRequestScopedDataRepository>();
        _mockLogger = new Mock<ILogger>();

        _mockLoggerFactory.Setup(x => x.CreateLogger(It.IsAny<string>()))
            .Returns(_mockLogger.Object);
    }

    private OcelotLoggerFactory CreateFactory()
    {
        return new OcelotLoggerFactory(_mockLoggerFactory.Object, _mockRepository.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateInstance()
    {
        // Act
        var factory = CreateFactory();

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullLoggerFactory_ShouldAcceptNull()
    {
        // Note: Current implementation does not validate null - this tests current behavior
        // Act
        var factory = new OcelotLoggerFactory(null, _mockRepository.Object);

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullRepository_ShouldAcceptNull()
    {
        // Note: Current implementation does not validate null - this tests current behavior
        // Act
        var factory = new OcelotLoggerFactory(_mockLoggerFactory.Object, null);

        // Assert
        factory.Should().NotBeNull();
    }

    #endregion

    #region CreateLogger Tests

    [Fact]
    public void CreateLogger_ShouldReturnOcelotLogger()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        var logger = factory.CreateLogger<OcelotLoggerFactoryTests>();

        // Assert
        logger.Should().NotBeNull();
        logger.Should().BeOfType<OcelotLogger>();
    }

    [Fact]
    public void CreateLogger_ShouldCallUnderlyingLoggerFactory()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        _ = factory.CreateLogger<OcelotLoggerFactoryTests>();

        // Assert
        _mockLoggerFactory.Verify(x => x.CreateLogger(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public void CreateLogger_WithDifferentTypes_ShouldCreateDifferentLoggers()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        var logger1 = factory.CreateLogger<OcelotLoggerFactoryTests>();
        var logger2 = factory.CreateLogger<string>();

        // Assert
        logger1.Should().NotBeNull();
        logger2.Should().NotBeNull();
        _mockLoggerFactory.Verify(x => x.CreateLogger(It.IsAny<string>()), Times.Exactly(2));
    }

    [Fact]
    public void CreateLogger_CalledMultipleTimes_ShouldReturnNewInstances()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        var logger1 = factory.CreateLogger<OcelotLoggerFactoryTests>();
        var logger2 = factory.CreateLogger<OcelotLoggerFactoryTests>();

        // Assert
        logger1.Should().NotBeSameAs(logger2);
    }

    [Fact]
    public void CreateLogger_ShouldCreateLoggerWithCorrectTypeName()
    {
        // Arrange
        string capturedCategoryName = null;
        _mockLoggerFactory.Setup(x => x.CreateLogger(It.IsAny<string>()))
            .Callback<string>(name => capturedCategoryName = name)
            .Returns(_mockLogger.Object);
        var factory = CreateFactory();

        // Act
        _ = factory.CreateLogger<OcelotLoggerFactoryTests>();

        // Assert
        capturedCategoryName.Should().Contain(nameof(OcelotLoggerFactoryTests));
    }

    #endregion

    #region Interface Implementation Tests

    [Fact]
    public void Class_ShouldImplementIOcelotLoggerFactory()
    {
        // Arrange & Act
        var factory = CreateFactory();

        // Assert
        factory.Should().BeAssignableTo<IOcelotLoggerFactory>();
    }

    [Fact]
    public void CreateLogger_ReturnedLogger_ShouldImplementIOcelotLogger()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        var logger = factory.CreateLogger<object>();

        // Assert
        logger.Should().BeAssignableTo<IOcelotLogger>();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void CreateLogger_WithGenericType_ShouldWork()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        var logger = factory.CreateLogger<List<int>>();

        // Assert
        logger.Should().NotBeNull();
    }

    [Fact]
    public void CreateLogger_WithNestedType_ShouldWork()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        var logger = factory.CreateLogger<Dictionary<string, List<int>>>();

        // Assert
        logger.Should().NotBeNull();
    }

    #endregion
}
