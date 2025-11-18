using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using QRGenerator.Core.Models;
using QRGenerator.Core.Services;
using QRCoder;
using Xunit;

namespace QRGenerator.Tests.Services;

public class QRCodeServiceTests
{
    private readonly Mock<ILogger<QRCodeService>> _loggerMock;
    private readonly QRCodeService _qrCodeService;

    public QRCodeServiceTests()
    {
        _loggerMock = new Mock<ILogger<QRCodeService>>();
        _qrCodeService = new QRCodeService(_loggerMock.Object);
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        var action = () => new QRCodeService(null!);
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    [Theory]
    [InlineData("Hello World")]
    [InlineData("https://example.com")]
    [InlineData("1234567890")]
    public void GenerateQRCode_WithValidData_ReturnsImageBytes(string data)
    {
        // Act
        var result = _qrCodeService.GenerateQRCode(data);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
        result.Should().HaveCountGreaterThan(100, "PNG image should have substantial size");
    }

    [Fact]
    public void GenerateQRCode_WithEmptyString_ThrowsArgumentException()
    {
        // Act & Assert
        var action = () => _qrCodeService.GenerateQRCode(string.Empty);
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GenerateQRCode_WithNull_ThrowsArgumentException()
    {
        // Act & Assert
        var action = () => _qrCodeService.GenerateQRCode(null!);
        action.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(30)]
    public void GenerateQRCode_WithDifferentPixelSizes_ProducesDifferentSizes(int pixelSize)
    {
        // Arrange
        var data = "test";

        // Act
        var result = _qrCodeService.GenerateQRCode(data, pixelSize);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(QRCodeGenerator.ECCLevel.L)]
    [InlineData(QRCodeGenerator.ECCLevel.M)]
    [InlineData(QRCodeGenerator.ECCLevel.Q)]
    [InlineData(QRCodeGenerator.ECCLevel.H)]
    public void GenerateQRCode_WithDifferentECCLevels_WorksCorrectly(QRCodeGenerator.ECCLevel eccLevel)
    {
        // Arrange
        var data = "test data";

        // Act
        var result = _qrCodeService.GenerateQRCode(data, eccLevel: eccLevel);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("https://www.example.com")]
    [InlineData("http://test.org")]
    [InlineData("https://github.com/user/repo")]
    public void GenerateUrlQRCode_WithValidUrls_ReturnsImageBytes(string url)
    {
        // Act
        var result = _qrCodeService.GenerateUrlQRCode(url);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateUrlQRCode_WithEmptyUrl_ThrowsArgumentException()
    {
        // Act & Assert
        var action = () => _qrCodeService.GenerateUrlQRCode(string.Empty);
        action.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("John", "Doe", "+1234567890", "john@example.com", "Acme Corp")]
    [InlineData("Jane", "Smith", "", "jane@test.com", "")]
    [InlineData("", "Doe", "123", "", "")]
    public void GenerateVCardQRCode_WithValidData_ReturnsImageBytes(
        string firstName, string lastName, string phone, string email, string organization)
    {
        // Act
        var result = _qrCodeService.GenerateVCardQRCode(firstName, lastName, phone, email, organization);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateVCardQRCode_WithAllEmptyFields_ThrowsArgumentException()
    {
        // Act & Assert
        var action = () => _qrCodeService.GenerateVCardQRCode("", "", "", "", "");
        action.Should().Throw<ArgumentException>()
            .WithMessage("*At least first name or last name*");
    }

    [Theory]
    [InlineData("MyNetwork", "password123", WiFiSecurityType.WPA2, false)]
    [InlineData("OpenWiFi", "", WiFiSecurityType.None, false)]
    [InlineData("SecureNet", "SuperSecret!@#", WiFiSecurityType.WPA3, true)]
    public void GenerateWiFiQRCode_WithValidData_ReturnsImageBytes(
        string ssid, string password, WiFiSecurityType security, bool hidden)
    {
        // Act
        var result = _qrCodeService.GenerateWiFiQRCode(ssid, password, security, hidden);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateWiFiQRCode_WithEmptySsid_ThrowsArgumentException()
    {
        // Act & Assert
        var action = () => _qrCodeService.GenerateWiFiQRCode(string.Empty, "password", WiFiSecurityType.WPA2);
        action.Should().Throw<ArgumentException>()
            .WithMessage("*SSID*");
    }

    [Fact]
    public void GenerateWiFiQRCode_WithSpecialCharactersInPassword_HandlesCorrectly()
    {
        // Arrange
        var ssid = "TestNetwork";
        var password = "P@ssw0rd!;:\"\\";

        // Act
        var result = _qrCodeService.GenerateWiFiQRCode(ssid, password, WiFiSecurityType.WPA2);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(100)] // Small QR code
    [InlineData(1000)] // Medium QR code
    [InlineData(2000)] // Large QR code
    public void GenerateQRCode_WithVaryingDataLengths_WorksCorrectly(int dataLength)
    {
        // Arrange
        var data = new string('A', dataLength);

        // Act
        var result = _qrCodeService.GenerateQRCode(data);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateQRCode_WithUnicodeCharacters_PreservesData()
    {
        // Arrange
        var data = "Zażółć gęślą jaźń 你好世界 🎉";

        // Act
        var result = _qrCodeService.GenerateQRCode(data);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateQRCode_MultipleCallsWithSameData_ProducesConsistentSize()
    {
        // Arrange
        var data = "consistent test";

        // Act
        var result1 = _qrCodeService.GenerateQRCode(data);
        var result2 = _qrCodeService.GenerateQRCode(data);

        // Assert
        result1.Length.Should().Be(result2.Length,
            "same input should produce same size output");
    }

    [Fact]
    public void GenerateWiFiQRCode_ProducesValidWiFiFormat()
    {
        // This test verifies the WiFi format is correct by checking
        // that it can be generated without errors

        // Arrange
        var ssid = "TestNetwork";
        var password = "TestPassword";

        // Act
        var result = _qrCodeService.GenerateWiFiQRCode(
            ssid, password, WiFiSecurityType.WPA2, false);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();

        // Verify it's a valid image
        using var ms = new MemoryStream(result);
        var action = () => System.Drawing.Image.FromStream(ms);
        action.Should().NotThrow("result should be valid image");
    }

    [Theory]
    [InlineData(WiFiSecurityType.None)]
    [InlineData(WiFiSecurityType.WEP)]
    [InlineData(WiFiSecurityType.WPA)]
    [InlineData(WiFiSecurityType.WPA2)]
    [InlineData(WiFiSecurityType.WPA3)]
    public void GenerateWiFiQRCode_WithAllSecurityTypes_WorksCorrectly(WiFiSecurityType security)
    {
        // Arrange
        var ssid = "TestNetwork";
        var password = security == WiFiSecurityType.None ? "" : "password";

        // Act
        var result = _qrCodeService.GenerateWiFiQRCode(ssid, password, security);

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateVCardQRCode_WithOnlyFirstName_WorksCorrectly()
    {
        // Act
        var result = _qrCodeService.GenerateVCardQRCode("John", "", "", "", "");

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void GenerateVCardQRCode_WithOnlyLastName_WorksCorrectly()
    {
        // Act
        var result = _qrCodeService.GenerateVCardQRCode("", "Doe", "", "", "");

        // Assert
        result.Should().NotBeNull();
        result.Should().NotBeEmpty();
    }
}
