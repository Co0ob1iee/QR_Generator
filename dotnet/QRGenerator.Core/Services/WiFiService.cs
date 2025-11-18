using QRGenerator.Core.Models;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace QRGenerator.Core.Services;

/// <summary>
/// Service for managing WiFi network configurations
/// </summary>
public class WiFiService : IWiFiService
{
    private readonly IEncryptionService _encryptionService;
    private readonly ILogger<WiFiService> _logger;
    private readonly string _configDirectory;
    private readonly string _wifiConfigFile;
    private Dictionary<string, WiFiNetwork> _networks = new();

    public WiFiService(IEncryptionService encryptionService, ILogger<WiFiService> logger)
    {
        _encryptionService = encryptionService ?? throw new ArgumentNullException(nameof(encryptionService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Setup configuration directory
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _configDirectory = Path.Combine(appDataPath, "QRGenerator");
        _wifiConfigFile = Path.Combine(_configDirectory, "wifi_networks.json");

        EnsureConfigDirectoryExists();
        LoadNetworks();
    }

    /// <summary>
    /// Saves a WiFi network with encrypted password
    /// </summary>
    public async Task<bool> SaveNetworkAsync(string ssid, string password, WiFiSecurityType security, bool hidden)
    {
        if (string.IsNullOrWhiteSpace(ssid))
        {
            _logger.LogWarning("Attempted to save network with empty SSID");
            throw new ArgumentException("SSID cannot be empty", nameof(ssid));
        }

        try
        {
            _logger.LogInformation("Saving WiFi network: {SSID}", ssid);

            var encryptedPassword = string.IsNullOrEmpty(password) ? string.Empty : _encryptionService.Encrypt(password);

            var network = new WiFiNetwork
            {
                Ssid = ssid,
                EncryptedPassword = encryptedPassword,
                Security = security,
                Hidden = hidden,
                SavedDate = DateTime.UtcNow
            };

            _networks[ssid] = network;
            await SaveNetworksToFileAsync();

            _logger.LogInformation("WiFi network saved successfully: {SSID}", ssid);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving WiFi network: {SSID}", ssid);
            return false;
        }
    }

    /// <summary>
    /// Loads a saved WiFi network and decrypts password
    /// </summary>
    public WiFiNetwork? GetNetwork(string ssid)
    {
        if (_networks.TryGetValue(ssid, out var network))
        {
            _logger.LogInformation("Retrieved WiFi network: {SSID}", ssid);
            return network;
        }

        _logger.LogWarning("WiFi network not found: {SSID}", ssid);
        return null;
    }

    /// <summary>
    /// Decrypts WiFi password
    /// </summary>
    public string DecryptPassword(string encryptedPassword)
    {
        if (string.IsNullOrEmpty(encryptedPassword))
            return string.Empty;

        try
        {
            return _encryptionService.Decrypt(encryptedPassword);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error decrypting password");
            return string.Empty;
        }
    }

    /// <summary>
    /// Gets all saved networks
    /// </summary>
    public IEnumerable<WiFiNetwork> GetAllNetworks()
    {
        _logger.LogInformation("Retrieved {Count} saved networks", _networks.Count);
        return _networks.Values.OrderByDescending(n => n.SavedDate);
    }

    /// <summary>
    /// Deletes a saved network
    /// </summary>
    public async Task<bool> DeleteNetworkAsync(string ssid)
    {
        if (_networks.Remove(ssid))
        {
            _logger.LogInformation("Deleted WiFi network: {SSID}", ssid);
            await SaveNetworksToFileAsync();
            return true;
        }

        _logger.LogWarning("WiFi network not found for deletion: {SSID}", ssid);
        return false;
    }

    /// <summary>
    /// Checks if a network exists
    /// </summary>
    public bool NetworkExists(string ssid)
    {
        return _networks.ContainsKey(ssid);
    }

    /// <summary>
    /// Gets network count
    /// </summary>
    public int NetworkCount => _networks.Count;

    private void EnsureConfigDirectoryExists()
    {
        if (!Directory.Exists(_configDirectory))
        {
            Directory.CreateDirectory(_configDirectory);
            _logger.LogInformation("Created configuration directory: {Directory}", _configDirectory);
        }
    }

    private void LoadNetworks()
    {
        if (!File.Exists(_wifiConfigFile))
        {
            _logger.LogInformation("WiFi configuration file not found, starting with empty list");
            return;
        }

        try
        {
            _logger.LogInformation("Loading WiFi networks from: {File}", _wifiConfigFile);

            var json = File.ReadAllText(_wifiConfigFile);
            var networks = JsonSerializer.Deserialize<Dictionary<string, WiFiNetwork>>(json);

            if (networks != null)
            {
                _networks = networks;
                _logger.LogInformation("Loaded {Count} WiFi networks", _networks.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading WiFi networks from file");
            _networks = new Dictionary<string, WiFiNetwork>();
        }
    }

    private async Task SaveNetworksToFileAsync()
    {
        try
        {
            _logger.LogDebug("Saving WiFi networks to: {File}", _wifiConfigFile);

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            var json = JsonSerializer.Serialize(_networks, options);
            await File.WriteAllTextAsync(_wifiConfigFile, json);

            _logger.LogDebug("WiFi networks saved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving WiFi networks to file");
            throw;
        }
    }
}

public interface IWiFiService
{
    Task<bool> SaveNetworkAsync(string ssid, string password, WiFiSecurityType security, bool hidden);
    WiFiNetwork? GetNetwork(string ssid);
    string DecryptPassword(string encryptedPassword);
    IEnumerable<WiFiNetwork> GetAllNetworks();
    Task<bool> DeleteNetworkAsync(string ssid);
    bool NetworkExists(string ssid);
    int NetworkCount { get; }
}
