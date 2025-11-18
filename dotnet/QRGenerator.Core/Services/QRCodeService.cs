using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;
using Microsoft.Extensions.Logging;

namespace QRGenerator.Core.Services;

/// <summary>
/// Service for generating QR codes
/// </summary>
public class QRCodeService : IQRCodeService
{
    private readonly ILogger<QRCodeService> _logger;

    public QRCodeService(ILogger<QRCodeService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Generates a QR code from text data
    /// </summary>
    public byte[] GenerateQRCode(string data, int pixelsPerModule = 20, QRCodeGenerator.ECCLevel eccLevel = QRCodeGenerator.ECCLevel.M)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            _logger.LogWarning("Attempted to generate QR code with empty data");
            throw new ArgumentException("Data cannot be null or empty", nameof(data));
        }

        try
        {
            _logger.LogInformation("Generating QR code, data length: {Length}", data.Length);

            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(data, eccLevel);
            using var qrCode = new QRCode(qrCodeData);
            using var qrCodeImage = qrCode.GetGraphic(pixelsPerModule);

            using var memoryStream = new MemoryStream();
            qrCodeImage.Save(memoryStream, ImageFormat.Png);
            var result = memoryStream.ToArray();

            _logger.LogInformation("QR code generated successfully, size: {Size} bytes", result.Length);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating QR code");
            throw;
        }
    }

    /// <summary>
    /// Generates a QR code for a URL
    /// </summary>
    public byte[] GenerateUrlQRCode(string url, int pixelsPerModule = 20)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            // Try adding https:// prefix
            url = $"https://{url}";
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                _logger.LogWarning("Invalid URL format: {Url}", url);
                throw new ArgumentException("Invalid URL format", nameof(url));
            }
        }

        return GenerateQRCode(uri.ToString(), pixelsPerModule);
    }

    /// <summary>
    /// Generates a QR code for a vCard contact
    /// </summary>
    public byte[] GenerateVCardQRCode(string firstName, string lastName, string phone, string email, string company, string website, int pixelsPerModule = 20)
    {
        var vCard = GenerateVCard(firstName, lastName, phone, email, company, website);
        return GenerateQRCode(vCard, pixelsPerModule);
    }

    /// <summary>
    /// Generates a QR code for WiFi credentials
    /// </summary>
    public byte[] GenerateWiFiQRCode(string ssid, string password, string securityType, bool hidden, int pixelsPerModule = 20)
    {
        var wifiString = GenerateWiFiString(ssid, password, securityType, hidden);
        return GenerateQRCode(wifiString, pixelsPerModule);
    }

    /// <summary>
    /// Generates vCard format string
    /// </summary>
    private string GenerateVCard(string firstName, string lastName, string phone, string email, string company, string website)
    {
        var fullName = $"{firstName} {lastName}".Trim();

        var vCard = new System.Text.StringBuilder();
        vCard.AppendLine("BEGIN:VCARD");
        vCard.AppendLine("VERSION:3.0");

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            vCard.AppendLine($"FN:{fullName}");
            vCard.AppendLine($"N:{lastName};{firstName};;;");
        }

        if (!string.IsNullOrWhiteSpace(phone))
            vCard.AppendLine($"TEL:{phone}");

        if (!string.IsNullOrWhiteSpace(email))
            vCard.AppendLine($"EMAIL:{email}");

        if (!string.IsNullOrWhiteSpace(company))
            vCard.AppendLine($"ORG:{company}");

        if (!string.IsNullOrWhiteSpace(website))
            vCard.AppendLine($"URL:{website}");

        vCard.AppendLine("END:VCARD");

        return vCard.ToString();
    }

    /// <summary>
    /// Generates WiFi configuration string
    /// </summary>
    private string GenerateWiFiString(string ssid, string password, string securityType, bool hidden)
    {
        // Format: WIFI:T:WPA;S:mynetwork;P:mypass;H:false;;
        return $"WIFI:T:{securityType};S:{ssid};P:{password};H:{(hidden ? "true" : "false")};;";
    }
}

public interface IQRCodeService
{
    byte[] GenerateQRCode(string data, int pixelsPerModule = 20, QRCodeGenerator.ECCLevel eccLevel = QRCodeGenerator.ECCLevel.M);
    byte[] GenerateUrlQRCode(string url, int pixelsPerModule = 20);
    byte[] GenerateVCardQRCode(string firstName, string lastName, string phone, string email, string company, string website, int pixelsPerModule = 20);
    byte[] GenerateWiFiQRCode(string ssid, string password, string securityType, bool hidden, int pixelsPerModule = 20);
}
