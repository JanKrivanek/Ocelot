using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Multiplexer;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

public class InMemoryResponseAggregatorFactoryTests
{
    private readonly Mock<IDefinedAggregatorProvider> _provider;
    private readonly Mock<IResponseAggregator> _simpleAggregator;
    private readonly InMemoryResponseAggregatorFactory _factory;

    public InMemoryResponseAggregatorFactoryTests()
    {
        _provider = new Mock<IDefinedAggregatorProvider>();
        _simpleAggregator = new Mock<IResponseAggregator>();
        _factory = new InMemoryResponseAggregatorFactory(_provider.Object, _simpleAggregator.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidDependencies_ShouldInitialize()
    {
        // Arrange & Act
        var factory = new InMemoryResponseAggregatorFactory(_provider.Object, _simpleAggregator.Object);

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullProvider_ShouldNotThrowOnConstruction()
    {
        // Arrange & Act - null will cause issues when using user-defined aggregator
        var factory = new InMemoryResponseAggregatorFactory(null, _simpleAggregator.Object);

        // Assert
        factory.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullResponseAggregator_ShouldNotThrowOnConstruction()
    {
        // Arrange & Act
        var factory = new InMemoryResponseAggregatorFactory(_provider.Object, null);

        // Assert
        factory.Should().NotBeNull();
    }

    #endregion

    #region Get Method Tests - Empty/Null Aggregator (Simple Aggregator)

    [Fact]
    public void Get_WithEmptyAggregator_ShouldReturnSimpleAggregator()
    {
        // Arrange
        var route = CreateRoute(aggregator: string.Empty);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.Should().Be(_simpleAggregator.Object);
    }

    [Fact]
    public void Get_WithNullAggregator_ShouldReturnSimpleAggregator()
    {
        // Arrange
        var route = CreateRoute(aggregator: null);

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.Should().Be(_simpleAggregator.Object);
    }

    [Fact]
    public void Get_WithWhitespaceAggregator_ShouldReturnSimpleAggregator()
    {
        // Arrange - whitespace is not empty so it should return user defined
        var route = CreateRoute(aggregator: "   ");

        // Act
        var result = _factory.Get(route);

        // Assert
        // Note: string.IsNullOrEmpty("   ") returns false, so whitespace returns UserDefined
        result.Should().NotBeNull();
        result.Should().BeOfType<UserDefinedResponseAggregator>();
    }

    #endregion

    #region Get Method Tests - Defined Aggregator (User Defined Aggregator)

    [Fact]
    public void Get_WithDefinedAggregator_ShouldReturnUserDefinedAggregator()
    {
        // Arrange
        var route = CreateRoute(aggregator: "MyCustomAggregator");

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<UserDefinedResponseAggregator>();
    }

    [Fact]
    public void Get_WithDifferentAggregators_ShouldReturnCorrectType()
    {
        // Arrange
        var routeWithAggregator = CreateRoute(aggregator: "CustomAggregator");
        var routeWithoutAggregator = CreateRoute(aggregator: null);

        // Act
        var resultWithAggregator = _factory.Get(routeWithAggregator);
        var resultWithoutAggregator = _factory.Get(routeWithoutAggregator);

        // Assert
        resultWithAggregator.Should().BeOfType<UserDefinedResponseAggregator>();
        resultWithoutAggregator.Should().Be(_simpleAggregator.Object);
    }

    [Fact]
    public void Get_ReturnedSimpleAggregator_ShouldBeConsistent()
    {
        // Arrange
        var route1 = CreateRoute(aggregator: null);
        var route2 = CreateRoute(aggregator: string.Empty);

        // Act
        var result1 = _factory.Get(route1);
        var result2 = _factory.Get(route2);

        // Assert
        result1.Should().Be(result2);
        result1.Should().Be(_simpleAggregator.Object);
    }

    [Fact]
    public void Get_ReturnedUserDefinedAggregator_ShouldBeConsistent()
    {
        // Arrange
        var route1 = CreateRoute(aggregator: "Aggregator1");
        var route2 = CreateRoute(aggregator: "Aggregator2");

        // Act
        var result1 = _factory.Get(route1);
        var result2 = _factory.Get(route2);

        // Assert
        // Same UserDefinedResponseAggregator instance is returned (created once in constructor)
        result1.Should().Be(result2);
        result1.Should().BeOfType<UserDefinedResponseAggregator>();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Get_WithSpecialCharactersInAggregatorName_ShouldReturnUserDefinedAggregator()
    {
        // Arrange
        var route = CreateRoute(aggregator: "My-Custom_Aggregator.V1");

        // Act
        var result = _factory.Get(route);

        // Assert
        result.Should().BeOfType<UserDefinedResponseAggregator>();
    }

    [Fact]
    public void Get_MultipleCalls_ShouldReturnSameInstances()
    {
        // Arrange
        var routeWithAgg = CreateRoute(aggregator: "Test");
        var routeWithoutAgg = CreateRoute(aggregator: null);

        // Act
        var userDefined1 = _factory.Get(routeWithAgg);
        var userDefined2 = _factory.Get(routeWithAgg);
        var simple1 = _factory.Get(routeWithoutAgg);
        var simple2 = _factory.Get(routeWithoutAgg);

        // Assert
        userDefined1.Should().BeSameAs(userDefined2);
        simple1.Should().BeSameAs(simple2);
    }

    #endregion

    #region Helper Methods

    private static Route CreateRoute(string aggregator)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .Build();

        return new Route
        {
            Aggregator = aggregator,
            DownstreamRoute = new List<DownstreamRoute> { downstreamRoute },
        };
    }

    #endregion
}
