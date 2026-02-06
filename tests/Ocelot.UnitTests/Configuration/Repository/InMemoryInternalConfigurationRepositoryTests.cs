using FluentAssertions;
using Moq;
using Ocelot.Configuration;
using Ocelot.Configuration.ChangeTracking;
using Ocelot.Configuration.Repository;
using Ocelot.Responses;
using Xunit;

namespace Ocelot.UnitTests.Configuration.Repository;

public class InMemoryInternalConfigurationRepositoryTests
{
    private readonly Mock<IOcelotConfigurationChangeTokenSource> _mockChangeTokenSource;
    private readonly InMemoryInternalConfigurationRepository _repository;

    public InMemoryInternalConfigurationRepositoryTests()
    {
        _mockChangeTokenSource = new Mock<IOcelotConfigurationChangeTokenSource>();
        _repository = new InMemoryInternalConfigurationRepository(_mockChangeTokenSource.Object);
    }

    [Fact]
    public void Constructor_ShouldNotThrow()
    {
        // Arrange & Act
        var exception = Record.Exception(() =>
            new InMemoryInternalConfigurationRepository(_mockChangeTokenSource.Object));

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void Get_WhenNoConfigurationSet_ShouldReturnOkResponseWithNullData()
    {
        // Act
        var result = _repository.Get();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OkResponse<IInternalConfiguration>>();
        result.Data.Should().BeNull();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void AddOrReplace_ShouldStoreConfiguration()
    {
        // Arrange
        var mockConfig = new Mock<IInternalConfiguration>();

        // Act
        var result = _repository.AddOrReplace(mockConfig.Object);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OkResponse>();
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void AddOrReplace_ShouldActivateChangeTokenSource()
    {
        // Arrange
        var mockConfig = new Mock<IInternalConfiguration>();

        // Act
        _repository.AddOrReplace(mockConfig.Object);

        // Assert
        _mockChangeTokenSource.Verify(x => x.Activate(), Times.Once);
    }

    [Fact]
    public void Get_AfterAddOrReplace_ShouldReturnStoredConfiguration()
    {
        // Arrange
        var mockConfig = new Mock<IInternalConfiguration>();
        _repository.AddOrReplace(mockConfig.Object);

        // Act
        var result = _repository.Get();

        // Assert
        result.Should().NotBeNull();
        result.Should().BeOfType<OkResponse<IInternalConfiguration>>();
        result.Data.Should().Be(mockConfig.Object);
        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void AddOrReplace_ShouldReplaceExistingConfiguration()
    {
        // Arrange
        var mockConfig1 = new Mock<IInternalConfiguration>();
        var mockConfig2 = new Mock<IInternalConfiguration>();
        _repository.AddOrReplace(mockConfig1.Object);

        // Act
        _repository.AddOrReplace(mockConfig2.Object);
        var result = _repository.Get();

        // Assert
        result.Data.Should().Be(mockConfig2.Object);
        result.Data.Should().NotBe(mockConfig1.Object);
    }

    [Fact]
    public void AddOrReplace_ShouldActivateChangeTokenSourceEachTime()
    {
        // Arrange
        var mockConfig1 = new Mock<IInternalConfiguration>();
        var mockConfig2 = new Mock<IInternalConfiguration>();

        // Act
        _repository.AddOrReplace(mockConfig1.Object);
        _repository.AddOrReplace(mockConfig2.Object);

        // Assert
        _mockChangeTokenSource.Verify(x => x.Activate(), Times.Exactly(2));
    }

    [Fact]
    public void AddOrReplace_WithNullConfiguration_ShouldStoreNull()
    {
        // Arrange
        var mockConfig = new Mock<IInternalConfiguration>();
        _repository.AddOrReplace(mockConfig.Object);

        // Act
        _repository.AddOrReplace(null);
        var result = _repository.Get();

        // Assert
        result.Data.Should().BeNull();
    }

    [Fact]
    public void Get_ShouldBeThreadSafe()
    {
        // Arrange
        var mockConfig = new Mock<IInternalConfiguration>();
        _repository.AddOrReplace(mockConfig.Object);
        var results = new List<Response<IInternalConfiguration>>();

        // Act - Multiple concurrent Get calls
        Parallel.For(0, 100, _ =>
        {
            var result = _repository.Get();
            lock (results)
            {
                results.Add(result);
            }
        });

        // Assert - All results should be consistent
        results.Should().HaveCount(100);
        results.Should().AllSatisfy(r =>
        {
            r.Should().BeOfType<OkResponse<IInternalConfiguration>>();
            r.Data.Should().Be(mockConfig.Object);
        });
    }

    [Fact]
    public void AddOrReplace_ShouldBeThreadSafe()
    {
        // Arrange
        var configs = Enumerable.Range(0, 100)
            .Select(_ => new Mock<IInternalConfiguration>().Object)
            .ToList();

        // Act - Multiple concurrent AddOrReplace calls
        var exception = Record.Exception(() =>
        {
            Parallel.ForEach(configs, config =>
            {
                _repository.AddOrReplace(config);
            });
        });

        // Assert
        exception.Should().BeNull();
        _mockChangeTokenSource.Verify(x => x.Activate(), Times.Exactly(100));
    }

    [Fact]
    public void ConcurrentReadAndWrite_ShouldNotThrow()
    {
        // Arrange
        var mockConfig = new Mock<IInternalConfiguration>();

        // Act - Concurrent reads and writes
        var exception = Record.Exception(() =>
        {
            Parallel.Invoke(
                () =>
                {
                    for (int i = 0; i < 100; i++)
                    {
                        _repository.AddOrReplace(mockConfig.Object);
                    }
                },
                () =>
                {
                    for (int i = 0; i < 100; i++)
                    {
                        _repository.Get();
                    }
                });
        });

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public void Get_ShouldAlwaysReturnOkResponse()
    {
        // Act & Assert - Before any configuration is set
        var result1 = _repository.Get();
        result1.Should().BeOfType<OkResponse<IInternalConfiguration>>();
        result1.IsError.Should().BeFalse();

        // After setting configuration
        var mockConfig = new Mock<IInternalConfiguration>();
        _repository.AddOrReplace(mockConfig.Object);

        var result2 = _repository.Get();
        result2.Should().BeOfType<OkResponse<IInternalConfiguration>>();
        result2.IsError.Should().BeFalse();
    }

    [Fact]
    public void AddOrReplace_ShouldAlwaysReturnOkResponse()
    {
        // Arrange
        var mockConfig = new Mock<IInternalConfiguration>();

        // Act
        var result = _repository.AddOrReplace(mockConfig.Object);

        // Assert
        result.Should().BeOfType<OkResponse>();
        result.IsError.Should().BeFalse();
        result.Errors.Should().BeEmpty();
    }
}
