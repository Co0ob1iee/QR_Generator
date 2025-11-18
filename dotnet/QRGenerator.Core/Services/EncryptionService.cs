using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace QRGenerator.Core.Services;

/// <summary>
/// Service for encrypting and decrypting sensitive data using AES-256-GCM
/// </summary>
public class EncryptionService : IEncryptionService
{
    private readonly ILogger<EncryptionService> _logger;
    private readonly byte[] _masterKey;
    private const int KeySize = 256; // AES-256
    private const int NonceSize = 12; // GCM nonce size (96 bits)
    private const int TagSize = 16; // GCM tag size (128 bits)
    private const int SaltSize = 16; // Salt size (128 bits)
    private const int Iterations = 100000; // PBKDF2 iterations

    public EncryptionService(ILogger<EncryptionService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _masterKey = DeriveKeyFromMachineIdentity();
    }

    /// <summary>
    /// Encrypts plaintext using AES-256-GCM
    /// </summary>
    public string Encrypt(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext))
        {
            _logger.LogWarning("Attempted to encrypt empty plaintext");
            return string.Empty;
        }

        try
        {
            _logger.LogDebug("Encrypting data, plaintext length: {Length}", plaintext.Length);

            // Generate random salt and nonce
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);

            // Derive encryption key from master key and salt
            var key = DeriveKey(_masterKey, salt);

            // Encrypt using AES-GCM
            var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
            var ciphertext = new byte[plaintextBytes.Length];
            var tag = new byte[TagSize];

            using (var aesGcm = new AesGcm(key, TagSize))
            {
                aesGcm.Encrypt(nonce, plaintextBytes, ciphertext, tag);
            }

            // Combine: salt (16) + nonce (12) + tag (16) + ciphertext (variable)
            var result = new byte[SaltSize + NonceSize + TagSize + ciphertext.Length];
            Buffer.BlockCopy(salt, 0, result, 0, SaltSize);
            Buffer.BlockCopy(nonce, 0, result, SaltSize, NonceSize);
            Buffer.BlockCopy(tag, 0, result, SaltSize + NonceSize, TagSize);
            Buffer.BlockCopy(ciphertext, 0, result, SaltSize + NonceSize + TagSize, ciphertext.Length);

            var encrypted = Convert.ToBase64String(result);
            _logger.LogDebug("Encryption successful, ciphertext length: {Length}", encrypted.Length);

            return encrypted;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during encryption");
            throw new CryptographicException("Encryption failed", ex);
        }
    }

    /// <summary>
    /// Decrypts ciphertext using AES-256-GCM
    /// </summary>
    public string Decrypt(string ciphertext)
    {
        if (string.IsNullOrEmpty(ciphertext))
        {
            _logger.LogWarning("Attempted to decrypt empty ciphertext");
            return string.Empty;
        }

        try
        {
            _logger.LogDebug("Decrypting data, ciphertext length: {Length}", ciphertext.Length);

            var combined = Convert.FromBase64String(ciphertext);

            // Validate minimum length
            if (combined.Length < SaltSize + NonceSize + TagSize)
            {
                _logger.LogWarning("Ciphertext too short, possible corruption");
                throw new CryptographicException("Invalid ciphertext format");
            }

            // Extract components
            var salt = new byte[SaltSize];
            var nonce = new byte[NonceSize];
            var tag = new byte[TagSize];
            var encryptedData = new byte[combined.Length - SaltSize - NonceSize - TagSize];

            Buffer.BlockCopy(combined, 0, salt, 0, SaltSize);
            Buffer.BlockCopy(combined, SaltSize, nonce, 0, NonceSize);
            Buffer.BlockCopy(combined, SaltSize + NonceSize, tag, 0, TagSize);
            Buffer.BlockCopy(combined, SaltSize + NonceSize + TagSize, encryptedData, 0, encryptedData.Length);

            // Derive decryption key from master key and salt
            var key = DeriveKey(_masterKey, salt);

            // Decrypt using AES-GCM
            var plaintext = new byte[encryptedData.Length];

            using (var aesGcm = new AesGcm(key, TagSize))
            {
                aesGcm.Decrypt(nonce, encryptedData, tag, plaintext);
            }

            var result = Encoding.UTF8.GetString(plaintext);
            _logger.LogDebug("Decryption successful, plaintext length: {Length}", result.Length);

            return result;
        }
        catch (CryptographicException ex)
        {
            _logger.LogError(ex, "Decryption failed - authentication tag mismatch or corrupted data");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during decryption");
            throw new CryptographicException("Decryption failed", ex);
        }
    }

    /// <summary>
    /// Derives encryption key using PBKDF2
    /// </summary>
    private byte[] DeriveKey(byte[] masterKey, byte[] salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(masterKey, salt, Iterations, HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(KeySize / 8); // 32 bytes for AES-256
    }

    /// <summary>
    /// Derives master key from machine-specific identifiers
    /// </summary>
    private byte[] DeriveKeyFromMachineIdentity()
    {
        // Combine machine name, user name, and OS version for uniqueness
        var machineId = $"{Environment.MachineName}|{Environment.UserName}|{Environment.OSVersion}";
        var combinedWithSecret = $"{machineId}|QRGenerator_MasterKey_v2_2024";

        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(combinedWithSecret));

        _logger.LogDebug("Master key derived from machine identity");
        return hash;
    }
}

public interface IEncryptionService
{
    string Encrypt(string plaintext);
    string Decrypt(string ciphertext);
}
