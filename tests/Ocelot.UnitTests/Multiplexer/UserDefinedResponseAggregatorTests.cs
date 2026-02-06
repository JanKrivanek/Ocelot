using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using Ocelot.Responses;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

/// <summary>
/// Tests for <see cref="UserDefinedResponseAggregator"/>.
/// </summary>
public class UserDefinedResponseAggregatorTests
{
    private readonly Mock<IDefinedAggregatorProvider> _mockProvider;
    private readonly UserDefinedResponseAggregator _aggregator;

    public UserDefinedResponseAggregatorTests()
    {
        _mockProvider = new Mock<IDefinedAggregatorProvider>();
        _aggregator = new UserDefinedResponseAggregator(_mockProvider.Object);
    }

    [Fact]
    public async Task Aggregate_WhenAggregatorFound_CallsAggregator()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>
        {
            new DefaultHttpContext(),
            new DefaultHttpContext()
        };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var expectedResponse = new DownstreamResponse(
            new StringContent("aggregated"),
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");

        mockDefinedAggregator
            .Setup(x => x.Aggregate(downstreamContexts))
            .ReturnsAsync(expectedResponse);

        _mockProvider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        mockDefinedAggregator.Verify(x => x.Aggregate(downstreamContexts), Times.Once);
    }

    [Fact]
    public async Task Aggregate_WhenAggregatorFound_SetsDownstreamResponseOnOriginalContext()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>
        {
            new DefaultHttpContext(),
            new DefaultHttpContext()
        };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var expectedResponse = new DownstreamResponse(
            new StringContent("aggregated result"),
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");

        mockDefinedAggregator
            .Setup(x => x.Aggregate(downstreamContexts))
            .ReturnsAsync(expectedResponse);

        _mockProvider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        originalContext.Items.DownstreamResponse().Should().Be(expectedResponse);
    }

    [Fact]
    public async Task Aggregate_WhenProviderReturnsError_SetsErrorsOnOriginalContext()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>
        {
            new DefaultHttpContext()
        };

        var error = new CouldNotFindAggregatorError("TestAggregator");
        _mockProvider
            .Setup(x => x.Get(route))
            .Returns(new ErrorResponse<IDefinedAggregator>(error));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        originalContext.Items.Errors().Should().Contain(error);
    }

    [Fact]
    public async Task Aggregate_WhenProviderReturnsError_DoesNotCallAggregator()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>
        {
            new DefaultHttpContext()
        };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var error = new CouldNotFindAggregatorError("TestAggregator");
        _mockProvider
            .Setup(x => x.Get(route))
            .Returns(new ErrorResponse<IDefinedAggregator>(error));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        mockDefinedAggregator.Verify(
            x => x.Aggregate(It.IsAny<List<HttpContext>>()),
            Times.Never);
    }

    [Fact]
    public async Task Aggregate_WithEmptyDownstreamResponses_CallsAggregatorWithEmptyList()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>();

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var expectedResponse = new DownstreamResponse(
            new StringContent("{}"),
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");

        mockDefinedAggregator
            .Setup(x => x.Aggregate(downstreamContexts))
            .ReturnsAsync(expectedResponse);

        _mockProvider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        mockDefinedAggregator.Verify(x => x.Aggregate(downstreamContexts), Times.Once);
    }

    [Fact]
    public async Task Aggregate_WithSingleDownstreamResponse_CallsAggregatorWithSingleItem()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>
        {
            new DefaultHttpContext()
        };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var expectedResponse = new DownstreamResponse(
            new StringContent("single"),
            HttpStatusCode.OK,
            new List<Header>(),
            "OK");

        mockDefinedAggregator
            .Setup(x => x.Aggregate(downstreamContexts))
            .ReturnsAsync(expectedResponse);

        _mockProvider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        mockDefinedAggregator.Verify(x => x.Aggregate(It.Is<List<HttpContext>>(l => l.Count == 1)), Times.Once);
    }

    [Fact]
    public async Task Aggregate_WithMultipleErrors_AddsAllErrorsToContext()
    {
        // Arrange
        var route = CreateRoute();
        var originalContext = new DefaultHttpContext();
        var downstreamContexts = new List<HttpContext>();

        var errors = new List<Ocelot.Errors.Error>
        {
            new CouldNotFindAggregatorError("Agg1"),
            new CouldNotFindAggregatorError("Agg2")
        };

        _mockProvider
            .Setup(x => x.Get(route))
            .Returns(new ErrorResponse<IDefinedAggregator>(errors));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        originalContext.Items.Errors().Should().HaveCount(2);
    }

    private static Route CreateRoute(string aggregator = "TestAggregator")
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/test")
            .Build();

        return new Route(downstreamRoute)
        {
            Aggregator = aggregator
        };
    }
}
