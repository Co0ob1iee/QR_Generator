using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using QRGenerator.Core.Models;
using QRGenerator.Core.Services;
using System.Drawing;
using System.Drawing.Imaging;
using QRCoder;
using Xunit;

namespace QRGenerator.Tests.Services;

public class QRCodeReaderServiceTests : IDisposable
{
    private readonly Mock<ILogger<QRCodeReaderService>> _loggerMock;
    private readonly QRCodeReaderService _readerService;
    private readonly QRCodeService _qrCodeService;
    private readonly List<string> _tempFiles;

    public QRCodeReaderServiceTests()
    {
        _loggerMock = new Mock<ILogger<QRCodeReaderService>>();
        _readerService = new QRCodeReaderService(_loggerMock.Object);

        var qrLoggerMock = new Mock<ILogger<QRCodeService>>();
        _qrCodeService = new QRCodeService(qrLoggerMock.Object);

        _tempFiles = new List<string>();
    }

    public void Dispose()
    {
        // Clean up temp files
        foreach (var file in _tempFiles)
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        var action = () => new QRCodeReaderService(null!);
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    [Theory]
    [InlineData("Hello World")]
    [InlineData("https://example.com")]
    [InlineData("Test QR Code")]
    public void ReadQRCodeFromFile_WithValidQRCode_ReturnsData(string expectedData)
    {
        // Arrange
        var qrBytes = _qrCodeService.GenerateQRCode(expectedData);
        var tempFile = SaveToTempFile(qrBytes);

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);

        // Assert
        result.Should().Be(expectedData);
    }

    [Fact]
    public void ReadQRCodeFromFile_WithNonExistentFile_ThrowsFileNotFoundException()
    {
        // Act & Assert
        var action = () => _readerService.ReadQRCodeFromFile("nonexistent.png");
        action.Should().Throw<FileNotFoundException>();
    }

    [Fact]
    public void ReadQRCodeFromFile_WithImageWithoutQRCode_ReturnsNull()
    {
        // Arrange
        var tempFile = CreateBlankImage();

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void ReadQRCodeFromFile_WithInvalidPath_ThrowsArgumentException(string path)
    {
        // Act & Assert
        var action = () => _readerService.ReadQRCodeFromFile(path);
        action.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("Plain text")]
    [InlineData("Some random data")]
    public void AnalyzeQRCodeData_WithPlainText_ReturnsTextType(string data)
    {
        // Act
        var result = _readerService.AnalyzeQRCodeData(data);

        // Assert
        result.Type.Should().Be(QRCodeType.Text);
        result.Data.Should().Be(data);
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://test.org")]
    [InlineData("https://github.com/user/repo")]
    public void AnalyzeQRCodeData_WithUrl_ReturnsUrlType(string url)
    {
        // Act
        var result = _readerService.AnalyzeQRCodeData(url);

        // Assert
        result.Type.Should().Be(QRCodeType.URL);
        result.Data.Should().Be(url);
    }

    [Theory]
    [InlineData("mailto:test@example.com")]
    [InlineData("MAILTO:USER@DOMAIN.COM")]
    public void AnalyzeQRCodeData_WithEmail_ReturnsEmailType(string email)
    {
        // Act
        var result = _readerService.AnalyzeQRCodeData(email);

        // Assert
        result.Type.Should().Be(QRCodeType.Email);
        result.Data.Should().Be(email);
    }

    [Theory]
    [InlineData("tel:+1234567890")]
    [InlineData("TEL:555-1234")]
    public void AnalyzeQRCodeData_WithPhone_ReturnsPhoneType(string phone)
    {
        // Act
        var result = _readerService.AnalyzeQRCodeData(phone);

        // Assert
        result.Type.Should().Be(QRCodeType.Phone);
        result.Data.Should().Be(phone);
    }

    [Theory]
    [InlineData("BEGIN:VCARD\nVERSION:3.0\nFN:John Doe\nEND:VCARD")]
    [InlineData("begin:vcard\nversion:2.1\nfn:Test\nend:vcard")]
    public void AnalyzeQRCodeData_WithVCard_ReturnsVCardType(string vcard)
    {
        // Act
        var result = _readerService.AnalyzeQRCodeData(vcard);

        // Assert
        result.Type.Should().Be(QRCodeType.VCard);
        result.Data.Should().Be(vcard);
    }

    [Theory]
    [InlineData("WIFI:T:WPA;S:MyNetwork;P:password;;")]
    [InlineData("wifi:t:WPA2;s:TestNet;p:secret;;")]
    public void AnalyzeQRCodeData_WithWiFi_ReturnsWiFiType(string wifi)
    {
        // Act
        var result = _readerService.AnalyzeQRCodeData(wifi);

        // Assert
        result.Type.Should().Be(QRCodeType.WiFi);
        result.Data.Should().Be(wifi);
    }

    [Fact]
    public void AnalyzeQRCodeData_WithNullData_ThrowsArgumentException()
    {
        // Act & Assert
        var action = () => _readerService.AnalyzeQRCodeData(null!);
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AnalyzeQRCodeData_WithEmptyData_ThrowsArgumentException()
    {
        // Act & Assert
        var action = () => _readerService.AnalyzeQRCodeData(string.Empty);
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void ReadQRCodeFromFile_WithUnicodeContent_ReturnsCorrectData()
    {
        // Arrange
        var expectedData = "Zażółć gęślą jaźń 你好世界";
        var qrBytes = _qrCodeService.GenerateQRCode(expectedData);
        var tempFile = SaveToTempFile(qrBytes);

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);

        // Assert
        result.Should().Be(expectedData);
    }

    [Fact]
    public void ReadQRCodeFromFile_WithMultilineContent_PreservesNewlines()
    {
        // Arrange
        var expectedData = "Line 1\nLine 2\nLine 3";
        var qrBytes = _qrCodeService.GenerateQRCode(expectedData);
        var tempFile = SaveToTempFile(qrBytes);

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);

        // Assert
        result.Should().Be(expectedData);
    }

    [Theory]
    [InlineData("https://example.com", QRCodeType.URL)]
    [InlineData("tel:123456", QRCodeType.Phone)]
    [InlineData("mailto:test@test.com", QRCodeType.Email)]
    [InlineData("Plain text", QRCodeType.Text)]
    public void AnalyzeQRCodeData_ReturnsCorrectTypeForVariousInputs(string data, QRCodeType expectedType)
    {
        // Act
        var result = _readerService.AnalyzeQRCodeData(data);

        // Assert
        result.Type.Should().Be(expectedType);
    }

    [Fact]
    public void ReadQRCodeFromFile_Integration_WithGeneratedWiFiQR_ReadsCorrectly()
    {
        // Arrange
        var ssid = "TestNetwork";
        var password = "TestPassword";
        var qrBytes = _qrCodeService.GenerateWiFiQRCode(ssid, password, WiFiSecurityType.WPA2, false);
        var tempFile = SaveToTempFile(qrBytes);

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);
        var analysis = _readerService.AnalyzeQRCodeData(result!);

        // Assert
        result.Should().NotBeNull();
        analysis.Type.Should().Be(QRCodeType.WiFi);
        result.Should().Contain(ssid);
    }

    [Fact]
    public void ReadQRCodeFromFile_Integration_WithGeneratedUrlQR_ReadsCorrectly()
    {
        // Arrange
        var url = "https://github.com/test/repo";
        var qrBytes = _qrCodeService.GenerateUrlQRCode(url);
        var tempFile = SaveToTempFile(qrBytes);

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);
        var analysis = _readerService.AnalyzeQRCodeData(result!);

        // Assert
        result.Should().Be(url);
        analysis.Type.Should().Be(QRCodeType.URL);
    }

    [Fact]
    public void ReadQRCodeFromFile_Integration_WithGeneratedVCardQR_ReadsCorrectly()
    {
        // Arrange
        var qrBytes = _qrCodeService.GenerateVCardQRCode("John", "Doe", "123456", "john@test.com", "Acme");
        var tempFile = SaveToTempFile(qrBytes);

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);
        var analysis = _readerService.AnalyzeQRCodeData(result!);

        // Assert
        result.Should().NotBeNull();
        analysis.Type.Should().Be(QRCodeType.VCard);
        result.Should().Contain("John");
        result.Should().Contain("Doe");
    }

    [Fact]
    public void ReadQRCodeFromFile_WithLargeData_ReadsSuccessfully()
    {
        // Arrange
        var largeData = new string('A', 2000);
        var qrBytes = _qrCodeService.GenerateQRCode(largeData);
        var tempFile = SaveToTempFile(qrBytes);

        // Act
        var result = _readerService.ReadQRCodeFromFile(tempFile);

        // Assert
        result.Should().Be(largeData);
    }

    #region Helper Methods

    private string SaveToTempFile(byte[] imageBytes)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"qr_test_{Guid.NewGuid()}.png");
        File.WriteAllBytes(tempFile, imageBytes);
        _tempFiles.Add(tempFile);
        return tempFile;
    }

    private string CreateBlankImage()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"blank_{Guid.NewGuid()}.png");

        using (var bitmap = new Bitmap(200, 200))
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            bitmap.Save(tempFile, ImageFormat.Png);
        }

        _tempFiles.Add(tempFile);
        return tempFile;
    }

    #endregion
}
