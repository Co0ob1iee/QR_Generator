using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using QRGenerator.Core.Models;
using QRGenerator.Core.Services;
using Xunit;

namespace QRGenerator.Tests.Services;

public class WiFiServiceTests : IDisposable
{
    private readonly Mock<ILogger<WiFiService>> _loggerMock;
    private readonly Mock<IEncryptionService> _encryptionServiceMock;
    private readonly WiFiService _wifiService;
    private readonly string _testDataPath;

    public WiFiServiceTests()
    {
        _loggerMock = new Mock<ILogger<WiFiService>>();
        _encryptionServiceMock = new Mock<IEncryptionService>();

        // Setup encryption mock
        _encryptionServiceMock
            .Setup(x => x.Encrypt(It.IsAny<string>()))
            .Returns<string>(plaintext => $"encrypted_{plaintext}");

        _encryptionServiceMock
            .Setup(x => x.Decrypt(It.IsAny<string>()))
            .Returns<string>(ciphertext => ciphertext.Replace("encrypted_", ""));

        _wifiService = new WiFiService(_encryptionServiceMock.Object, _loggerMock.Object);

        // Setup test data path
        _testDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "QRGenerator",
            "wifi_networks.json");
    }

    public void Dispose()
    {
        // Clean up test data
        if (File.Exists(_testDataPath))
        {
            File.Delete(_testDataPath);
        }
    }

    [Fact]
    public void Constructor_WithNullEncryptionService_ThrowsArgumentNullException()
    {
        // Act & Assert
        var action = () => new WiFiService(null!, _loggerMock.Object);
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("encryptionService");
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        var action = () => new WiFiService(_encryptionServiceMock.Object, null!);
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    [Fact]
    public async Task SaveNetworkAsync_WithValidData_SavesSuccessfully()
    {
        // Arrange
        var ssid = "TestNetwork";
        var password = "TestPassword";
        var security = WiFiSecurityType.WPA2;

        // Act
        var result = await _wifiService.SaveNetworkAsync(ssid, password, security, false);

        // Assert
        result.Should().BeTrue();
        _encryptionServiceMock.Verify(x => x.Encrypt(password), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task SaveNetworkAsync_WithInvalidSsid_ThrowsArgumentException(string ssid)
    {
        // Act & Assert
        var action = async () => await _wifiService.SaveNetworkAsync(ssid, "password", WiFiSecurityType.WPA2);
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task SaveNetworkAsync_DuplicateSsid_OverwritesExisting()
    {
        // Arrange
        var ssid = "TestNetwork";
        var password1 = "Password1";
        var password2 = "Password2";

        // Act
        await _wifiService.SaveNetworkAsync(ssid, password1, WiFiSecurityType.WPA2);
        await _wifiService.SaveNetworkAsync(ssid, password2, WiFiSecurityType.WPA3);

        var networks = await _wifiService.GetAllNetworksAsync();
        var network = networks.FirstOrDefault(n => n.Ssid == ssid);

        // Assert
        networks.Should().HaveCount(1, "duplicate SSID should overwrite");
        network.Should().NotBeNull();
        network!.Security.Should().Be(WiFiSecurityType.WPA3);
    }

    [Fact]
    public async Task GetNetworkAsync_WithExistingSsid_ReturnsNetwork()
    {
        // Arrange
        var ssid = "TestNetwork";
        await _wifiService.SaveNetworkAsync(ssid, "password", WiFiSecurityType.WPA2);

        // Act
        var result = await _wifiService.GetNetworkAsync(ssid);

        // Assert
        result.Should().NotBeNull();
        result!.Ssid.Should().Be(ssid);
        result.Security.Should().Be(WiFiSecurityType.WPA2);
    }

    [Fact]
    public async Task GetNetworkAsync_WithNonExistingSsid_ReturnsNull()
    {
        // Act
        var result = await _wifiService.GetNetworkAsync("NonExistentNetwork");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetNetworkPasswordAsync_WithExistingSsid_ReturnsDecryptedPassword()
    {
        // Arrange
        var ssid = "TestNetwork";
        var password = "TestPassword";
        await _wifiService.SaveNetworkAsync(ssid, password, WiFiSecurityType.WPA2);

        // Act
        var result = await _wifiService.GetNetworkPasswordAsync(ssid);

        // Assert
        result.Should().Be(password);
        _encryptionServiceMock.Verify(x => x.Decrypt(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task GetNetworkPasswordAsync_WithNonExistingSsid_ReturnsNull()
    {
        // Act
        var result = await _wifiService.GetNetworkPasswordAsync("NonExistent");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteNetworkAsync_WithExistingSsid_RemovesNetwork()
    {
        // Arrange
        var ssid = "TestNetwork";
        await _wifiService.SaveNetworkAsync(ssid, "password", WiFiSecurityType.WPA2);

        // Act
        var result = await _wifiService.DeleteNetworkAsync(ssid);

        // Assert
        result.Should().BeTrue();

        var network = await _wifiService.GetNetworkAsync(ssid);
        network.Should().BeNull();
    }

    [Fact]
    public async Task DeleteNetworkAsync_WithNonExistingSsid_ReturnsFalse()
    {
        // Act
        var result = await _wifiService.DeleteNetworkAsync("NonExistent");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetAllNetworksAsync_WithMultipleNetworks_ReturnsAll()
    {
        // Arrange
        await _wifiService.SaveNetworkAsync("Network1", "pass1", WiFiSecurityType.WPA2);
        await _wifiService.SaveNetworkAsync("Network2", "pass2", WiFiSecurityType.WPA3);
        await _wifiService.SaveNetworkAsync("Network3", "pass3", WiFiSecurityType.WPA);

        // Act
        var result = await _wifiService.GetAllNetworksAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Should().Contain(n => n.Ssid == "Network1");
        result.Should().Contain(n => n.Ssid == "Network2");
        result.Should().Contain(n => n.Ssid == "Network3");
    }

    [Fact]
    public async Task GetAllNetworksAsync_WithNoNetworks_ReturnsEmpty()
    {
        // Act
        var result = await _wifiService.GetAllNetworksAsync();

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveNetworkAsync_PersistsToFile()
    {
        // Arrange
        var ssid = "TestNetwork";
        await _wifiService.SaveNetworkAsync(ssid, "password", WiFiSecurityType.WPA2);

        // Create new service instance to test persistence
        var newService = new WiFiService(_encryptionServiceMock.Object, _loggerMock.Object);

        // Act
        var networks = await newService.GetAllNetworksAsync();

        // Assert
        networks.Should().HaveCount(1);
        networks.First().Ssid.Should().Be(ssid);
    }

    [Theory]
    [InlineData(WiFiSecurityType.None)]
    [InlineData(WiFiSecurityType.WEP)]
    [InlineData(WiFiSecurityType.WPA)]
    [InlineData(WiFiSecurityType.WPA2)]
    [InlineData(WiFiSecurityType.WPA3)]
    public async Task SaveNetworkAsync_WithAllSecurityTypes_SavesCorrectly(WiFiSecurityType security)
    {
        // Arrange
        var ssid = $"Network_{security}";

        // Act
        await _wifiService.SaveNetworkAsync(ssid, "password", security);
        var network = await _wifiService.GetNetworkAsync(ssid);

        // Assert
        network.Should().NotBeNull();
        network!.Security.Should().Be(security);
    }

    [Fact]
    public async Task SaveNetworkAsync_WithHiddenNetwork_SavesHiddenFlag()
    {
        // Arrange
        var ssid = "HiddenNetwork";

        // Act
        await _wifiService.SaveNetworkAsync(ssid, "password", WiFiSecurityType.WPA2, hidden: true);
        var network = await _wifiService.GetNetworkAsync(ssid);

        // Assert
        network.Should().NotBeNull();
        network!.Hidden.Should().BeTrue();
    }

    [Fact]
    public async Task SaveNetworkAsync_WithEmptyPassword_WorksForOpenNetwork()
    {
        // Arrange
        var ssid = "OpenNetwork";

        // Act
        await _wifiService.SaveNetworkAsync(ssid, string.Empty, WiFiSecurityType.None);
        var network = await _wifiService.GetNetworkAsync(ssid);

        // Assert
        network.Should().NotBeNull();
        network!.Ssid.Should().Be(ssid);
    }

    [Fact]
    public async Task SaveNetworkAsync_SetsSavedDate()
    {
        // Arrange
        var ssid = "TestNetwork";
        var beforeSave = DateTime.UtcNow;

        // Act
        await _wifiService.SaveNetworkAsync(ssid, "password", WiFiSecurityType.WPA2);
        var network = await _wifiService.GetNetworkAsync(ssid);
        var afterSave = DateTime.UtcNow;

        // Assert
        network.Should().NotBeNull();
        network!.SavedDate.Should().BeOnOrAfter(beforeSave);
        network.SavedDate.Should().BeOnOrBefore(afterSave);
    }

    [Fact]
    public async Task SaveNetworkAsync_WithSpecialCharactersInSsid_WorksCorrectly()
    {
        // Arrange
        var ssid = "Network-@#$%_123";

        // Act
        await _wifiService.SaveNetworkAsync(ssid, "password", WiFiSecurityType.WPA2);
        var network = await _wifiService.GetNetworkAsync(ssid);

        // Assert
        network.Should().NotBeNull();
        network!.Ssid.Should().Be(ssid);
    }

    [Fact]
    public async Task GetAllNetworksAsync_OrdersByMostRecentFirst()
    {
        // Arrange
        await _wifiService.SaveNetworkAsync("Old", "pass", WiFiSecurityType.WPA2);
        await Task.Delay(10); // Small delay to ensure different timestamps
        await _wifiService.SaveNetworkAsync("New", "pass", WiFiSecurityType.WPA2);

        // Act
        var networks = await _wifiService.GetAllNetworksAsync();

        // Assert - Note: WiFiService returns ordered by SavedDate descending
        var networkList = networks.ToList();
        networkList[0].Ssid.Should().Be("New");
        networkList[1].Ssid.Should().Be("Old");
    }
}
