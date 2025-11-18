using System.Text.Json.Serialization;

namespace QRGenerator.Core.Models;

/// <summary>
/// Represents a WiFi network configuration with encrypted credentials
/// </summary>
public class WiFiNetwork
{
    /// <summary>
    /// Network SSID (Service Set Identifier)
    /// </summary>
    [JsonPropertyName("ssid")]
    public string Ssid { get; set; } = string.Empty;

    /// <summary>
    /// Encrypted password (AES-256-GCM)
    /// </summary>
    [JsonPropertyName("encrypted_password")]
    public string EncryptedPassword { get; set; } = string.Empty;

    /// <summary>
    /// Security type: WPA, WPA2, WPA3, WEP, or nopass
    /// </summary>
    [JsonPropertyName("security")]
    public WiFiSecurityType Security { get; set; } = WiFiSecurityType.WPA2;

    /// <summary>
    /// Whether the network is hidden
    /// </summary>
    [JsonPropertyName("hidden")]
    public bool Hidden { get; set; }

    /// <summary>
    /// When the network was saved
    /// </summary>
    [JsonPropertyName("saved_date")]
    public DateTime SavedDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Encryption salt (base64 encoded)
    /// </summary>
    [JsonPropertyName("salt")]
    public string? Salt { get; set; }

    /// <summary>
    /// Encryption IV (base64 encoded)
    /// </summary>
    [JsonPropertyName("iv")]
    public string? Iv { get; set; }

    /// <summary>
    /// GCM authentication tag (base64 encoded)
    /// </summary>
    [JsonPropertyName("tag")]
    public string? Tag { get; set; }
}

/// <summary>
/// WiFi security types
/// </summary>
public enum WiFiSecurityType
{
    [JsonPropertyName("nopass")]
    NoPassword,

    [JsonPropertyName("WEP")]
    WEP,

    [JsonPropertyName("WPA")]
    WPA,

    [JsonPropertyName("WPA2")]
    WPA2,

    [JsonPropertyName("WPA3")]
    WPA3
}
