using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Multiplexer;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

public class ServiceLocatorDefinedAggregatorProviderTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidServiceProvider_ShouldInitialize()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceProvider = services.BuildServiceProvider();

        // Act
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);

        // Assert
        provider.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithAggregatorRegistered_ShouldInitialize()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();

        // Act
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);

        // Assert
        provider.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithMultipleAggregatorsRegistered_ShouldInitialize()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        services.AddSingleton<IDefinedAggregator, AnotherTestAggregator>();
        var serviceProvider = services.BuildServiceProvider();

        // Act
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);

        // Assert
        provider.Should().NotBeNull();
    }

    #endregion

    #region Get Method Tests - Aggregator Found

    [Fact]
    public void Get_WithRegisteredAggregator_ShouldReturnOkResponse()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("TestAggregator");

        // Act
        var result = provider.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeFalse();
        result.Should().BeOfType<OkResponse<IDefinedAggregator>>();
    }

    [Fact]
    public void Get_WithRegisteredAggregator_ShouldReturnCorrectAggregatorInstance()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("TestAggregator");

        // Act
        var result = provider.Get(route);

        // Assert
        result.Data.Should().NotBeNull();
        result.Data.Should().BeOfType<TestAggregator>();
    }

    [Fact]
    public void Get_WithMultipleAggregators_ShouldReturnCorrectOne()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        services.AddSingleton<IDefinedAggregator, AnotherTestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("AnotherTestAggregator");

        // Act
        var result = provider.Get(route);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeOfType<AnotherTestAggregator>();
    }

    [Fact]
    public void Get_MultipleCalls_ShouldReturnSameInstance()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("TestAggregator");

        // Act
        var result1 = provider.Get(route);
        var result2 = provider.Get(route);

        // Assert
        result1.Data.Should().BeSameAs(result2.Data);
    }

    #endregion

    #region Get Method Tests - Aggregator Not Found

    [Fact]
    public void Get_WithUnregisteredAggregator_ShouldReturnErrorResponse()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("NonExistentAggregator");

        // Act
        var result = provider.Get(route);

        // Assert
        result.Should().NotBeNull();
        result.IsError.Should().BeTrue();
        result.Should().BeOfType<ErrorResponse<IDefinedAggregator>>();
    }

    [Fact]
    public void Get_WithUnregisteredAggregator_ShouldReturnCouldNotFindAggregatorError()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("MissingAggregator");

        // Act
        var result = provider.Get(route);

        // Assert
        result.Errors.Should().NotBeEmpty();
        result.Errors.Should().ContainSingle(e => e is CouldNotFindAggregatorError);
    }

    [Fact]
    public void Get_WithWrongAggregatorName_ShouldReturnError()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("WrongName");

        // Act
        var result = provider.Get(route);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_ErrorMessage_ShouldContainAggregatorName()
    {
        // Arrange
        var services = new ServiceCollection();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var aggregatorName = "SpecificMissingAggregator";
        var route = CreateRoute(aggregatorName);

        // Act
        var result = provider.Get(route);

        // Assert
        result.Errors.First().Message.Should().Contain(aggregatorName);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Get_WithEmptyAggregatorName_ShouldReturnError()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute(string.Empty);

        // Act
        var result = provider.Get(route);

        // Assert
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WithNullAggregatorName_ShouldThrowArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute(null);

        // Act
        var act = () => provider.Get(route);

        // Assert - Dictionary throws ArgumentNullException for null key
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Get_AggregatorNameIsCaseSensitive()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route = CreateRoute("testaggregator"); // lowercase

        // Act
        var result = provider.Get(route);

        // Assert - Type name is "TestAggregator", so lowercase won't match
        result.IsError.Should().BeTrue();
    }

    [Fact]
    public void Get_WithDifferentRoutes_ShouldReturnCorrectAggregators()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddSingleton<IDefinedAggregator, TestAggregator>();
        services.AddSingleton<IDefinedAggregator, AnotherTestAggregator>();
        var serviceProvider = services.BuildServiceProvider();
        var provider = new ServiceLocatorDefinedAggregatorProvider(serviceProvider);
        var route1 = CreateRoute("TestAggregator");
        var route2 = CreateRoute("AnotherTestAggregator");

        // Act
        var result1 = provider.Get(route1);
        var result2 = provider.Get(route2);

        // Assert
        result1.IsError.Should().BeFalse();
        result2.IsError.Should().BeFalse();
        result1.Data.Should().BeOfType<TestAggregator>();
        result2.Data.Should().BeOfType<AnotherTestAggregator>();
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

    #region Test Aggregators

    private class TestAggregator : IDefinedAggregator
    {
        public Task<Ocelot.Middleware.DownstreamResponse> Aggregate(List<Microsoft.AspNetCore.Http.HttpContext> responses)
        {
            throw new NotImplementedException();
        }
    }

    private class AnotherTestAggregator : IDefinedAggregator
    {
        public Task<Ocelot.Middleware.DownstreamResponse> Aggregate(List<Microsoft.AspNetCore.Http.HttpContext> responses)
        {
            throw new NotImplementedException();
        }
    }

    #endregion
}
