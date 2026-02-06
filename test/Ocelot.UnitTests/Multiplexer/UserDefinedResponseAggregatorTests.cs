using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.Builder;
using Ocelot.Errors;
using Ocelot.Middleware;
using Ocelot.Multiplexer;
using Ocelot.Responses;
using System.Net;
using Xunit;

namespace Ocelot.UnitTests.Multiplexer;

public class UserDefinedResponseAggregatorTests
{
    private readonly Mock<IDefinedAggregatorProvider> _provider;
    private readonly UserDefinedResponseAggregator _aggregator;

    public UserDefinedResponseAggregatorTests()
    {
        _provider = new Mock<IDefinedAggregatorProvider>();
        _aggregator = new UserDefinedResponseAggregator(_provider.Object);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidProvider_ShouldInitialize()
    {
        // Arrange & Act
        var aggregator = new UserDefinedResponseAggregator(_provider.Object);

        // Assert
        aggregator.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullProvider_ShouldNotThrowOnConstruction()
    {
        // Arrange & Act - null will cause issues at runtime
        var aggregator = new UserDefinedResponseAggregator(null);

        // Assert
        aggregator.Should().NotBeNull();
    }

    #endregion

    #region Aggregate Tests - Successful Aggregation

    [Fact]
    public async Task Aggregate_WithValidAggregator_ShouldCallAggregatorAggregate()
    {
        // Arrange
        var route = CreateRoute("TestAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext(), CreateHttpContext() };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var expectedResponse = CreateDownstreamResponse("Aggregated content", HttpStatusCode.OK);
        mockDefinedAggregator
            .Setup(x => x.Aggregate(It.IsAny<List<HttpContext>>()))
            .ReturnsAsync(expectedResponse);

        _provider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        mockDefinedAggregator.Verify(x => x.Aggregate(downstreamContexts), Times.Once);
    }

    [Fact]
    public async Task Aggregate_WithValidResponse_ShouldUpsertDownstreamResponse()
    {
        // Arrange
        var route = CreateRoute("TestAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext() };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var expectedResponse = CreateDownstreamResponse("Aggregated", HttpStatusCode.OK);
        mockDefinedAggregator
            .Setup(x => x.Aggregate(It.IsAny<List<HttpContext>>()))
            .ReturnsAsync(expectedResponse);

        _provider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task Aggregate_WithMultipleResponses_ShouldPassAllToAggregator()
    {
        // Arrange
        var route = CreateRoute("MultiAggregator");
        var originalContext = CreateHttpContext();
        var context1 = CreateHttpContext();
        var context2 = CreateHttpContext();
        var context3 = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { context1, context2, context3 };

        List<HttpContext> capturedContexts = null;
        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        mockDefinedAggregator
            .Setup(x => x.Aggregate(It.IsAny<List<HttpContext>>()))
            .Callback<List<HttpContext>>(ctx => capturedContexts = ctx)
            .ReturnsAsync(CreateDownstreamResponse("result", HttpStatusCode.OK));

        _provider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        capturedContexts.Should().NotBeNull();
        capturedContexts.Should().HaveCount(3);
        capturedContexts.Should().ContainInOrder(context1, context2, context3);
    }

    [Fact]
    public async Task Aggregate_ShouldUseCorrectRoute()
    {
        // Arrange
        var route = CreateRoute("SpecificAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext() };

        Route capturedRoute = null;
        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        mockDefinedAggregator
            .Setup(x => x.Aggregate(It.IsAny<List<HttpContext>>()))
            .ReturnsAsync(CreateDownstreamResponse("result", HttpStatusCode.OK));

        _provider
            .Setup(x => x.Get(It.IsAny<Route>()))
            .Callback<Route>(r => capturedRoute = r)
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        capturedRoute.Should().Be(route);
    }

    #endregion

    #region Aggregate Tests - Provider Returns Error

    [Fact]
    public async Task Aggregate_WithProviderReturningError_ShouldAddErrorsToContext()
    {
        // Arrange
        var route = CreateRoute("NonExistentAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext() };

        var error = new CouldNotFindAggregatorError("NonExistentAggregator");
        _provider
            .Setup(x => x.Get(route))
            .Returns(new ErrorResponse<IDefinedAggregator>(error));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var errors = originalContext.Items.Errors();
        errors.Should().NotBeEmpty();
        errors.Should().Contain(e => e.Code == OcelotErrorCode.CouldNotFindAggregatorError);
    }

    [Fact]
    public async Task Aggregate_WithProviderReturningError_ShouldNotCallAggregate()
    {
        // Arrange
        var route = CreateRoute("InvalidAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext() };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        var error = new CouldNotFindAggregatorError("InvalidAggregator");
        _provider
            .Setup(x => x.Get(route))
            .Returns(new ErrorResponse<IDefinedAggregator>(error));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        mockDefinedAggregator.Verify(x => x.Aggregate(It.IsAny<List<HttpContext>>()), Times.Never);
    }

    [Fact]
    public async Task Aggregate_WithMultipleErrors_ShouldAddAllErrorsToContext()
    {
        // Arrange
        var route = CreateRoute("BadAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext() };

        var errors = new List<Error>
        {
            new CouldNotFindAggregatorError("BadAggregator"),
            new FakeError("Additional error"),
        };
        _provider
            .Setup(x => x.Get(route))
            .Returns(new ErrorResponse<IDefinedAggregator>(errors));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var contextErrors = originalContext.Items.Errors();
        contextErrors.Should().HaveCount(2);
    }

    #endregion

    #region Aggregate Tests - Edge Cases

    [Fact]
    public async Task Aggregate_WithEmptyResponses_ShouldCallAggregatorWithEmptyList()
    {
        // Arrange
        var route = CreateRoute("EmptyAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext>();

        List<HttpContext> capturedContexts = null;
        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        mockDefinedAggregator
            .Setup(x => x.Aggregate(It.IsAny<List<HttpContext>>()))
            .Callback<List<HttpContext>>(ctx => capturedContexts = ctx)
            .ReturnsAsync(CreateDownstreamResponse("empty result", HttpStatusCode.OK));

        _provider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        capturedContexts.Should().NotBeNull();
        capturedContexts.Should().BeEmpty();
    }

    [Fact]
    public async Task Aggregate_WhenAggregatorReturnsNull_ShouldSetNullResponse()
    {
        // Arrange
        var route = CreateRoute("NullResponseAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext() };

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        mockDefinedAggregator
            .Setup(x => x.Aggregate(It.IsAny<List<HttpContext>>()))
            .ReturnsAsync((DownstreamResponse)null);

        _provider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        var response = originalContext.Items.DownstreamResponse();
        response.Should().BeNull();
    }

    [Fact]
    public async Task Aggregate_ShouldNotModifyDownstreamContexts()
    {
        // Arrange
        var route = CreateRoute("TestAggregator");
        var originalContext = CreateHttpContext();
        var downstreamContexts = new List<HttpContext> { CreateHttpContext(), CreateHttpContext() };
        var originalCount = downstreamContexts.Count;

        var mockDefinedAggregator = new Mock<IDefinedAggregator>();
        mockDefinedAggregator
            .Setup(x => x.Aggregate(It.IsAny<List<HttpContext>>()))
            .ReturnsAsync(CreateDownstreamResponse("result", HttpStatusCode.OK));

        _provider
            .Setup(x => x.Get(route))
            .Returns(new OkResponse<IDefinedAggregator>(mockDefinedAggregator.Object));

        // Act
        await _aggregator.Aggregate(route, originalContext, downstreamContexts);

        // Assert
        downstreamContexts.Should().HaveCount(originalCount);
    }

    #endregion

    #region Helper Methods

    private static Route CreateRoute(string aggregator)
    {
        var downstreamRoute = new DownstreamRouteBuilder()
            .WithDownstreamPathTemplate("/api/test")
            .WithDownstreamScheme("http")
            .WithKey("test-key")
            .Build();

        return new Route
        {
            Aggregator = aggregator,
            DownstreamRoute = new List<DownstreamRoute> { downstreamRoute },
        };
    }

    private static HttpContext CreateHttpContext()
    {
        return new DefaultHttpContext();
    }

    private static DownstreamResponse CreateDownstreamResponse(string content, HttpStatusCode statusCode)
    {
        var httpContent = new StringContent(content);
        return new DownstreamResponse(
            httpContent,
            statusCode,
            new List<KeyValuePair<string, IEnumerable<string>>>(),
            "OK");
    }

    private class FakeError : Error
    {
        public FakeError(string message) : base(message, OcelotErrorCode.UnableToFindDownstreamRouteError, 500)
        {
        }
    }

    #endregion
}
