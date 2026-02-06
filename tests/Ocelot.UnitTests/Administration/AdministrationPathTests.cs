using FluentAssertions;
using Ocelot.Administration;
using Xunit;

namespace Ocelot.UnitTests.Administration;

/// <summary>
/// Tests for <see cref="AdministrationPath"/>.
/// </summary>
public class AdministrationPathTests
{
    [Fact]
    public void Constructor_WithValidParameters_SetsPropertiesCorrectly()
    {
        // Arrange
        var path = "/admin";
        var apiSecret = "my-secret-key";
        var externalJwtServerUrl = new Uri("https://auth.example.com");

        // Act
        var administrationPath = new AdministrationPath(path, apiSecret, externalJwtServerUrl);

        // Assert
        administrationPath.Path.Should().Be(path);
        administrationPath.IssuerSigningKey.Should().Be(apiSecret);
        administrationPath.ExternalJwtSigningUrl.Should().Be(externalJwtServerUrl);
    }

    [Fact]
    public void Constructor_WithNullExternalJwtServerUrl_SetsUrlToNull()
    {
        // Arrange
        var path = "/admin";
        var apiSecret = "my-secret-key";

        // Act
        var administrationPath = new AdministrationPath(path, apiSecret);

        // Assert
        administrationPath.Path.Should().Be(path);
        administrationPath.IssuerSigningKey.Should().Be(apiSecret);
        administrationPath.ExternalJwtSigningUrl.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithEmptyPath_SetsPathAsEmpty()
    {
        // Arrange
        var path = string.Empty;
        var apiSecret = "my-secret-key";

        // Act
        var administrationPath = new AdministrationPath(path, apiSecret);

        // Assert
        administrationPath.Path.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithEmptyApiSecret_SetsApiSecretAsEmpty()
    {
        // Arrange
        var path = "/admin";
        var apiSecret = string.Empty;

        // Act
        var administrationPath = new AdministrationPath(path, apiSecret);

        // Assert
        administrationPath.IssuerSigningKey.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_WithNullPath_SetsPathAsNull()
    {
        // Arrange
        string path = null;
        var apiSecret = "my-secret-key";

        // Act
        var administrationPath = new AdministrationPath(path, apiSecret);

        // Assert
        administrationPath.Path.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithNullApiSecret_SetsApiSecretAsNull()
    {
        // Arrange
        var path = "/admin";
        string apiSecret = null;

        // Act
        var administrationPath = new AdministrationPath(path, apiSecret);

        // Assert
        administrationPath.IssuerSigningKey.Should().BeNull();
    }

    [Fact]
    public void Interface_AdministrationPath_ShouldImplementIAdministrationPath()
    {
        // Arrange & Act
        var administrationPath = new AdministrationPath("/admin", "secret");

        // Assert
        administrationPath.Should().BeAssignableTo<IAdministrationPath>();
    }
}
