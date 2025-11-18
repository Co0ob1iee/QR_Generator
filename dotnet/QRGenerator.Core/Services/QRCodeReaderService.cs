using ZXing;
using ZXing.Windows.Compatibility;
using System.Drawing;
using Microsoft.Extensions.Logging;

namespace QRGenerator.Core.Services;

/// <summary>
/// Service for reading/decoding QR codes from images
/// </summary>
public class QRCodeReaderService : IQRCodeReaderService
{
    private readonly ILogger<QRCodeReaderService> _logger;
    private readonly BarcodeReader _reader;

    public QRCodeReaderService(ILogger<QRCodeReaderService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _reader = new BarcodeReader
        {
            AutoRotate = true,
            TryInverted = true,
            Options = new ZXing.Common.DecodingOptions
            {
                TryHarder = true,
                PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }
            }
        };
    }

    /// <summary>
    /// Reads QR code from image file
    /// </summary>
    public string? ReadQRCodeFromFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("File not found: {FilePath}", filePath);
            throw new FileNotFoundException("QR code image file not found", filePath);
        }

        try
        {
            _logger.LogInformation("Reading QR code from file: {FilePath}", filePath);

            using var bitmap = new Bitmap(filePath);
            var result = _reader.Decode(bitmap);

            if (result != null)
            {
                _logger.LogInformation("QR code decoded successfully, length: {Length}", result.Text.Length);
                return result.Text;
            }

            _logger.LogWarning("No QR code found in image");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading QR code from file");
            throw;
        }
    }

    /// <summary>
    /// Reads QR code from byte array (image data)
    /// </summary>
    public string? ReadQRCodeFromBytes(byte[] imageData)
    {
        if (imageData == null || imageData.Length == 0)
        {
            _logger.LogWarning("Image data is null or empty");
            throw new ArgumentException("Image data cannot be null or empty", nameof(imageData));
        }

        try
        {
            _logger.LogInformation("Reading QR code from byte array, size: {Size}", imageData.Length);

            using var memoryStream = new MemoryStream(imageData);
            using var bitmap = new Bitmap(memoryStream);
            var result = _reader.Decode(bitmap);

            if (result != null)
            {
                _logger.LogInformation("QR code decoded successfully");
                return result.Text;
            }

            _logger.LogWarning("No QR code found in image data");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading QR code from bytes");
            throw;
        }
    }

    /// <summary>
    /// Analyzes decoded QR code data and returns structured information
    /// </summary>
    public QRCodeDataInfo AnalyzeQRCodeData(string data)
    {
        if (string.IsNullOrWhiteSpace(data))
            return new QRCodeDataInfo { Type = QRCodeType.Unknown, RawData = data };

        // WiFi format: WIFI:T:WPA;S:network;P:password;H:false;;
        if (data.StartsWith("WIFI:", StringComparison.OrdinalIgnoreCase))
        {
            return new QRCodeDataInfo
            {
                Type = QRCodeType.WiFi,
                RawData = data,
                ParsedData = ParseWiFiData(data)
            };
        }

        // vCard format
        if (data.StartsWith("BEGIN:VCARD", StringComparison.OrdinalIgnoreCase))
        {
            return new QRCodeDataInfo
            {
                Type = QRCodeType.VCard,
                RawData = data,
                ParsedData = ParseVCardData(data)
            };
        }

        // URL format
        if (Uri.TryCreate(data, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return new QRCodeDataInfo
            {
                Type = QRCodeType.Url,
                RawData = data,
                ParsedData = new Dictionary<string, string> { { "url", data } }
            };
        }

        // Plain text
        return new QRCodeDataInfo
        {
            Type = QRCodeType.Text,
            RawData = data
        };
    }

    private Dictionary<string, string> ParseWiFiData(string data)
    {
        var result = new Dictionary<string, string>();
        var parts = data.Split(';', StringSplitOptions.RemoveEmptyEntries);

        foreach (var part in parts)
        {
            if (part.StartsWith("T:"))
                result["security"] = part.Substring(2);
            else if (part.StartsWith("S:"))
                result["ssid"] = part.Substring(2);
            else if (part.StartsWith("P:"))
                result["password"] = part.Substring(2);
            else if (part.StartsWith("H:"))
                result["hidden"] = part.Substring(2);
        }

        return result;
    }

    private Dictionary<string, string> ParseVCardData(string data)
    {
        var result = new Dictionary<string, string>();
        var lines = data.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            if (line.StartsWith("FN:"))
                result["fullName"] = line.Substring(3);
            else if (line.StartsWith("TEL:"))
                result["phone"] = line.Substring(4);
            else if (line.StartsWith("EMAIL:"))
                result["email"] = line.Substring(6);
            else if (line.StartsWith("ORG:"))
                result["company"] = line.Substring(4);
            else if (line.StartsWith("URL:"))
                result["website"] = line.Substring(4);
        }

        return result;
    }
}

public interface IQRCodeReaderService
{
    string? ReadQRCodeFromFile(string filePath);
    string? ReadQRCodeFromBytes(byte[] imageData);
    QRCodeDataInfo AnalyzeQRCodeData(string data);
}

public class QRCodeDataInfo
{
    public QRCodeType Type { get; set; }
    public string RawData { get; set; } = string.Empty;
    public Dictionary<string, string>? ParsedData { get; set; }
}

public enum QRCodeType
{
    Unknown,
    Text,
    Url,
    WiFi,
    VCard
}
