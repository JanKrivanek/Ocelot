using Moq;
using Ocelot.Logging;

namespace Ocelot.UnitTests.TestHelpers;

/// <summary>
/// Factory for creating mock loggers used in unit tests.
/// </summary>
public static class MockLoggerFactory
{
    /// <summary>
    /// Creates a mock IOcelotLoggerFactory that returns a mock IOcelotLogger.
    /// </summary>
    /// <returns>A Mock of IOcelotLoggerFactory configured to return a mock logger.</returns>
    public static Mock<IOcelotLoggerFactory> Create()
    {
        var mockLogger = new Mock<IOcelotLogger>();
        var mockFactory = new Mock<IOcelotLoggerFactory>();
        mockFactory.Setup(x => x.CreateLogger<It.IsAnyType>()).Returns(mockLogger.Object);
        return mockFactory;
    }

    /// <summary>
    /// Creates a mock IOcelotLoggerFactory that returns the provided mock logger.
    /// </summary>
    /// <param name="mockLogger">The mock logger to be returned by the factory.</param>
    /// <returns>A Mock of IOcelotLoggerFactory configured to return the specified mock logger.</returns>
    public static Mock<IOcelotLoggerFactory> Create(Mock<IOcelotLogger> mockLogger)
    {
        var mockFactory = new Mock<IOcelotLoggerFactory>();
        mockFactory.Setup(x => x.CreateLogger<It.IsAnyType>()).Returns(mockLogger.Object);
        return mockFactory;
    }

    /// <summary>
    /// Creates a mock IOcelotLogger with all methods set up to do nothing.
    /// </summary>
    /// <returns>A Mock of IOcelotLogger.</returns>
    public static Mock<IOcelotLogger> CreateMockLogger()
    {
        return new Mock<IOcelotLogger>();
    }
}
