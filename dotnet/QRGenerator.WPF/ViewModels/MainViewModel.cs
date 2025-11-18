using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using QRGenerator.Core.Services;
using QRGenerator.Core.Models;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using QRCoder;

namespace QRGenerator.WPF.ViewModels;

/// <summary>
/// Main ViewModel for QR Generator application
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly IQRCodeService _qrCodeService;
    private readonly IQRCodeReaderService _qrReaderService;
    private readonly IWiFiService _wifiService;
    private readonly ILogger<MainViewModel> _logger;

    #region Observable Properties

    [ObservableProperty]
    private BitmapImage? _qrCodeImage;

    [ObservableProperty]
    private string _inputText = string.Empty;

    [ObservableProperty]
    private string _urlInput = string.Empty;

    [ObservableProperty]
    private string _firstName = string.Empty;

    [ObservableProperty]
    private string _lastName = string.Empty;

    [ObservableProperty]
    private string _phoneNumber = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _organization = string.Empty;

    [ObservableProperty]
    private string _wifiSsid = string.Empty;

    [ObservableProperty]
    private string _wifiPassword = string.Empty;

    [ObservableProperty]
    private WiFiSecurityType _wifiSecurity = WiFiSecurityType.WPA2;

    [ObservableProperty]
    private bool _wifiHidden = false;

    [ObservableProperty]
    private string _readResult = string.Empty;

    [ObservableProperty]
    private string _readDataType = string.Empty;

    [ObservableProperty]
    private int _pixelSize = 20;

    [ObservableProperty]
    private QRCodeGenerator.ECCLevel _errorCorrectionLevel = QRCodeGenerator.ECCLevel.M;

    [ObservableProperty]
    private int _selectedTabIndex = 0;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    #endregion

    public ObservableCollection<WiFiNetwork> SavedNetworks { get; }
    public ObservableCollection<string> SecurityTypes { get; }
    public ObservableCollection<string> ErrorCorrectionLevels { get; }

    public MainViewModel(
        IQRCodeService qrCodeService,
        IQRCodeReaderService qrReaderService,
        IWiFiService wifiService,
        ILogger<MainViewModel> logger)
    {
        _qrCodeService = qrCodeService ?? throw new ArgumentNullException(nameof(qrCodeService));
        _qrReaderService = qrReaderService ?? throw new ArgumentNullException(nameof(qrReaderService));
        _wifiService = wifiService ?? throw new ArgumentNullException(nameof(wifiService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        SavedNetworks = new ObservableCollection<WiFiNetwork>();
        SecurityTypes = new ObservableCollection<string>(Enum.GetNames(typeof(WiFiSecurityType)));
        ErrorCorrectionLevels = new ObservableCollection<string>(new[] { "L", "M", "Q", "H" });

        _ = LoadSavedNetworksAsync();
    }

    #region QR Code Generation Commands

    [RelayCommand]
    private void GenerateTextQR()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(InputText))
            {
                StatusMessage = "Please enter text to generate QR code";
                return;
            }

            _logger.LogInformation("Generating text QR code");
            var qrBytes = _qrCodeService.GenerateQRCode(InputText, PixelSize, ErrorCorrectionLevel);
            DisplayQRCode(qrBytes);
            StatusMessage = $"QR code generated successfully ({InputText.Length} characters)";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating text QR code");
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to generate QR code: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void GenerateUrlQR()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(UrlInput))
            {
                StatusMessage = "Please enter URL to generate QR code";
                return;
            }

            if (!Uri.TryCreate(UrlInput, UriKind.Absolute, out var uri))
            {
                StatusMessage = "Invalid URL format";
                MessageBox.Show("Please enter a valid URL (e.g., https://example.com)", "Invalid URL",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _logger.LogInformation("Generating URL QR code: {Url}", UrlInput);
            var qrBytes = _qrCodeService.GenerateUrlQRCode(UrlInput, PixelSize, ErrorCorrectionLevel);
            DisplayQRCode(qrBytes);
            StatusMessage = $"URL QR code generated: {uri.Host}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating URL QR code");
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to generate QR code: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void GenerateContactQR()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(FirstName) && string.IsNullOrWhiteSpace(LastName))
            {
                StatusMessage = "Please enter at least a name";
                return;
            }

            _logger.LogInformation("Generating vCard QR code");
            var qrBytes = _qrCodeService.GenerateVCardQRCode(
                FirstName, LastName, PhoneNumber, Email, Organization,
                PixelSize, ErrorCorrectionLevel);
            DisplayQRCode(qrBytes);
            StatusMessage = $"Contact QR code generated: {FirstName} {LastName}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating vCard QR code");
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to generate QR code: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task GenerateWiFiQRAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(WifiSsid))
            {
                StatusMessage = "Please enter WiFi SSID";
                return;
            }

            _logger.LogInformation("Generating WiFi QR code for SSID: {Ssid}", WifiSsid);
            var qrBytes = _qrCodeService.GenerateWiFiQRCode(
                WifiSsid, WifiPassword, WifiSecurity, WifiHidden,
                PixelSize, ErrorCorrectionLevel);
            DisplayQRCode(qrBytes);

            // Ask if user wants to save network
            var result = MessageBox.Show(
                "Do you want to save this WiFi network for later use?",
                "Save Network",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                await _wifiService.SaveNetworkAsync(WifiSsid, WifiPassword, WifiSecurity, WifiHidden);
                await LoadSavedNetworksAsync();
                _logger.LogInformation("WiFi network saved: {Ssid}", WifiSsid);
            }

            StatusMessage = $"WiFi QR code generated: {WifiSsid}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating WiFi QR code");
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to generate QR code: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    #endregion

    #region QR Code Reading Commands

    [RelayCommand]
    private void ReadQRFromFile()
    {
        try
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files|*.*",
                Title = "Select QR Code Image"
            };

            if (openFileDialog.ShowDialog() != true)
                return;

            _logger.LogInformation("Reading QR code from file: {FilePath}", openFileDialog.FileName);
            var result = _qrReaderService.ReadQRCodeFromFile(openFileDialog.FileName);

            if (string.IsNullOrEmpty(result))
            {
                ReadResult = "No QR code detected in the image";
                ReadDataType = "None";
                StatusMessage = "No QR code found";
                return;
            }

            ReadResult = result;
            var dataInfo = _qrReaderService.AnalyzeQRCodeData(result);
            ReadDataType = $"Type: {dataInfo.Type}";
            StatusMessage = $"QR code read successfully: {dataInfo.Type}";

            _logger.LogInformation("QR code decoded: {Type}", dataInfo.Type);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading QR code");
            ReadResult = $"Error: {ex.Message}";
            ReadDataType = "Error";
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to read QR code: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CopyReadResult()
    {
        if (string.IsNullOrWhiteSpace(ReadResult))
            return;

        try
        {
            Clipboard.SetText(ReadResult);
            StatusMessage = "Result copied to clipboard";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error copying to clipboard");
            StatusMessage = $"Copy failed: {ex.Message}";
        }
    }

    #endregion

    #region WiFi Management Commands

    [RelayCommand]
    private async Task LoadSavedNetworkAsync(WiFiNetwork network)
    {
        if (network == null)
            return;

        try
        {
            var password = await _wifiService.GetNetworkPasswordAsync(network.Ssid);

            WifiSsid = network.Ssid;
            WifiPassword = password ?? string.Empty;
            WifiSecurity = network.Security;
            WifiHidden = network.Hidden;

            SelectedTabIndex = 3; // Switch to WiFi tab
            StatusMessage = $"Loaded network: {network.Ssid}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading saved network");
            StatusMessage = $"Error loading network: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task DeleteNetworkAsync(WiFiNetwork network)
    {
        if (network == null)
            return;

        try
        {
            var result = MessageBox.Show(
                $"Are you sure you want to delete '{network.Ssid}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            await _wifiService.DeleteNetworkAsync(network.Ssid);
            await LoadSavedNetworksAsync();
            StatusMessage = $"Deleted network: {network.Ssid}";
            _logger.LogInformation("Deleted WiFi network: {Ssid}", network.Ssid);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting network");
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to delete network: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadSavedNetworksAsync()
    {
        try
        {
            var networks = await _wifiService.GetAllNetworksAsync();
            SavedNetworks.Clear();
            foreach (var network in networks.OrderByDescending(n => n.SavedDate))
            {
                SavedNetworks.Add(network);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading saved networks");
        }
    }

    #endregion

    #region Save Commands

    [RelayCommand]
    private void SaveQRCode()
    {
        if (QrCodeImage == null)
        {
            StatusMessage = "No QR code to save";
            return;
        }

        try
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PNG Image|*.png|JPEG Image|*.jpg|Bitmap Image|*.bmp",
                FileName = $"QRCode_{DateTime.Now:yyyyMMdd_HHmmss}",
                DefaultExt = ".png"
            };

            if (saveFileDialog.ShowDialog() != true)
                return;

            var encoder = GetEncoder(saveFileDialog.FileName);
            encoder.Frames.Add(BitmapFrame.Create(QrCodeImage));

            using var fileStream = new FileStream(saveFileDialog.FileName, FileMode.Create);
            encoder.Save(fileStream);

            StatusMessage = $"QR code saved: {Path.GetFileName(saveFileDialog.FileName)}";
            _logger.LogInformation("QR code saved to: {FilePath}", saveFileDialog.FileName);

            MessageBox.Show($"QR code saved successfully to:\n{saveFileDialog.FileName}",
                "Save Successful", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving QR code");
            StatusMessage = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to save QR code: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CopyQRToClipboard()
    {
        if (QrCodeImage == null)
        {
            StatusMessage = "No QR code to copy";
            return;
        }

        try
        {
            Clipboard.SetImage(QrCodeImage);
            StatusMessage = "QR code copied to clipboard";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error copying to clipboard");
            StatusMessage = $"Copy failed: {ex.Message}";
        }
    }

    #endregion

    #region Clear Commands

    [RelayCommand]
    private void ClearAll()
    {
        InputText = string.Empty;
        UrlInput = string.Empty;
        FirstName = string.Empty;
        LastName = string.Empty;
        PhoneNumber = string.Empty;
        Email = string.Empty;
        Organization = string.Empty;
        WifiSsid = string.Empty;
        WifiPassword = string.Empty;
        WifiSecurity = WiFiSecurityType.WPA2;
        WifiHidden = false;
        ReadResult = string.Empty;
        ReadDataType = string.Empty;
        QrCodeImage = null;
        StatusMessage = "Cleared all fields";
    }

    #endregion

    #region Helper Methods

    private void DisplayQRCode(byte[] imageBytes)
    {
        using var ms = new MemoryStream(imageBytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = ms;
        bitmap.EndInit();
        bitmap.Freeze();

        QrCodeImage = bitmap;
    }

    private BitmapEncoder GetEncoder(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".png" => new PngBitmapEncoder(),
            ".jpg" or ".jpeg" => new JpegBitmapEncoder { QualityLevel = 95 },
            ".bmp" => new BmpBitmapEncoder(),
            _ => new PngBitmapEncoder()
        };
    }

    #endregion
}
