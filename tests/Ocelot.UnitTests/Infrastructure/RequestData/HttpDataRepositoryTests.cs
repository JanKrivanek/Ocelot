using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using Ocelot.Infrastructure.RequestData;
using Xunit;

namespace Ocelot.UnitTests.Infrastructure.RequestData;

/// <summary>
/// Tests for the HttpDataRepository class (implementation of IRequestScopedDataRepository).
/// </summary>
public class HttpDataRepositoryTests
{
    private readonly Mock<IHttpContextAccessor> _contextAccessor;
    private readonly DefaultHttpContext _httpContext;
    private readonly HttpDataRepository _repository;

    public HttpDataRepositoryTests()
    {
        _contextAccessor = new Mock<IHttpContextAccessor>();
        _httpContext = new DefaultHttpContext();
        _contextAccessor.Setup(x => x.HttpContext).Returns(_httpContext);
        _repository = new HttpDataRepository(_contextAccessor.Object);
    }

    #region Add Tests

    [Fact]
    public void Add_ShouldStoreValueInHttpContext()
    {
        // Arrange
        const string key = "test-key";
        const string value = "test-value";

        // Act
        var result = _repository.Add(key, value);

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items.Should().ContainKey(key);
        _httpContext.Items[key].Should().Be(value);
    }

    [Fact]
    public void Add_WithIntValue_ShouldStoreCorrectly()
    {
        // Arrange
        const string key = "int-key";
        const int value = 42;

        // Act
        var result = _repository.Add(key, value);

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items[key].Should().Be(42);
    }

    [Fact]
    public void Add_WithComplexType_ShouldStoreReference()
    {
        // Arrange
        const string key = "complex-key";
        var value = new TestData { Id = 1, Name = "Test" };

        // Act
        var result = _repository.Add(key, value);

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items[key].Should().BeSameAs(value);
    }

    [Fact]
    public void Add_WithNullValue_ShouldStoreNull()
    {
        // Arrange
        const string key = "null-key";

        // Act
        var result = _repository.Add<string>(key, null);

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items.Should().ContainKey(key);
        _httpContext.Items[key].Should().BeNull();
    }

    [Fact]
    public void Add_DuplicateKey_ShouldReturnError()
    {
        // Arrange
        const string key = "duplicate-key";
        _repository.Add(key, "first-value");

        // Act
        var result = _repository.Add(key, "second-value");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotAddDataError>();
    }

    [Fact]
    public void Add_WithEmptyKey_ShouldSucceed()
    {
        // Arrange
        const string key = "";

        // Act
        var result = _repository.Add(key, "value");

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items[key].Should().Be("value");
    }

    #endregion

    #region Update Tests

    [Fact]
    public void Update_ExistingKey_ShouldUpdateValue()
    {
        // Arrange
        const string key = "update-key";
        _httpContext.Items[key] = "old-value";

        // Act
        var result = _repository.Update(key, "new-value");

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items[key].Should().Be("new-value");
    }

    [Fact]
    public void Update_NonExistingKey_ShouldCreateEntry()
    {
        // Arrange
        const string key = "new-key";

        // Act
        var result = _repository.Update(key, "value");

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items[key].Should().Be("value");
    }

    [Fact]
    public void Update_WithNullValue_ShouldSetNull()
    {
        // Arrange
        const string key = "null-update-key";
        _httpContext.Items[key] = "original";

        // Act
        var result = _repository.Update<string>(key, null);

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items[key].Should().BeNull();
    }

    [Fact]
    public void Update_MultipleUpdates_ShouldReflectLatestValue()
    {
        // Arrange
        const string key = "multi-update-key";

        // Act
        _repository.Update(key, "value1");
        _repository.Update(key, "value2");
        var result = _repository.Update(key, "value3");

        // Assert
        result.IsError.Should().BeFalse();
        _httpContext.Items[key].Should().Be("value3");
    }

    #endregion

    #region Get Tests

    [Fact]
    public void Get_ExistingKey_ShouldReturnValue()
    {
        // Arrange
        const string key = "get-key";
        const string value = "get-value";
        _httpContext.Items[key] = value;

        // Act
        var result = _repository.Get<string>(key);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(value);
    }

    [Fact]
    public void Get_NonExistingKey_ShouldReturnError()
    {
        // Arrange
        const string key = "non-existing-key";

        // Act
        var result = _repository.Get<string>(key);

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotFindDataError>();
    }

    [Fact]
    public void Get_WithCorrectType_ShouldReturnTypedValue()
    {
        // Arrange
        const string key = "int-key";
        _httpContext.Items[key] = 42;

        // Act
        var result = _repository.Get<int>(key);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(42);
    }

    [Fact]
    public void Get_ComplexType_ShouldReturnSameInstance()
    {
        // Arrange
        const string key = "complex-key";
        var value = new TestData { Id = 1, Name = "Test" };
        _httpContext.Items[key] = value;

        // Act
        var result = _repository.Get<TestData>(key);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeSameAs(value);
    }

    [Fact]
    public void Get_WithNullHttpContext_ShouldReturnError()
    {
        // Arrange
        _contextAccessor.Setup(x => x.HttpContext).Returns((HttpContext)null);
        var repository = new HttpDataRepository(_contextAccessor.Object);

        // Act
        var result = repository.Get<string>("any-key");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotFindDataError>();
    }

    [Fact]
    public void Get_WithNullHttpContextItems_ShouldReturnError()
    {
        // Arrange
        var mockHttpContext = new Mock<HttpContext>();
        mockHttpContext.Setup(x => x.Items).Returns((IDictionary<object, object>)null);
        _contextAccessor.Setup(x => x.HttpContext).Returns(mockHttpContext.Object);
        var repository = new HttpDataRepository(_contextAccessor.Object);

        // Act
        var result = repository.Get<string>("any-key");

        // Assert
        result.IsError.Should().BeTrue();
        result.Errors[0].Should().BeOfType<CannotFindDataError>();
    }

    [Fact]
    public void Get_NullValue_ShouldReturnNull()
    {
        // Arrange
        const string key = "null-key";
        _httpContext.Items[key] = null;

        // Act
        var result = _repository.Get<string>(key);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().BeNull();
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void AddThenGet_ShouldReturnSameValue()
    {
        // Arrange
        const string key = "roundtrip-key";
        const string value = "roundtrip-value";

        // Act
        _repository.Add(key, value);
        var result = _repository.Get<string>(key);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be(value);
    }

    [Fact]
    public void AddThenUpdateThenGet_ShouldReturnUpdatedValue()
    {
        // Arrange
        const string key = "update-roundtrip-key";

        // Act
        _repository.Add(key, "initial");
        _repository.Update(key, "updated");
        var result = _repository.Get<string>(key);

        // Assert
        result.IsError.Should().BeFalse();
        result.Data.Should().Be("updated");
    }

    [Fact]
    public void MultipleKeys_ShouldBeIndependent()
    {
        // Arrange & Act
        _repository.Add("key1", "value1");
        _repository.Add("key2", "value2");
        _repository.Update("key1", "updated1");

        // Assert
        _repository.Get<string>("key1").Data.Should().Be("updated1");
        _repository.Get<string>("key2").Data.Should().Be("value2");
    }

    #endregion

    #region Error Message Tests

    [Fact]
    public void Add_Error_ShouldContainKeyInMessage()
    {
        // Arrange
        const string key = "error-test-key";
        _repository.Add(key, "value");

        // Act
        var result = _repository.Add(key, "value2");

        // Assert
        result.Errors[0].Message.Should().Contain(key);
    }

    [Fact]
    public void Get_Error_ShouldContainKeyInMessage()
    {
        // Arrange
        const string key = "missing-key-error";

        // Act
        var result = _repository.Get<string>(key);

        // Assert
        result.Errors[0].Message.Should().Contain(key);
    }

    [Fact]
    public void Get_NullContext_ErrorMessage_ShouldIndicateHttpContextIssue()
    {
        // Arrange
        _contextAccessor.Setup(x => x.HttpContext).Returns((HttpContext)null);
        var repository = new HttpDataRepository(_contextAccessor.Object);

        // Act
        var result = repository.Get<string>("key");

        // Assert
        result.Errors[0].Message.Should().Contain("HttpContext");
    }

    #endregion

    #region Helper Classes

    private class TestData
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    #endregion
}
