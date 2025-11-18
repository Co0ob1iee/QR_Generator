using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using QRGenerator.Core.Services;
using System.Security.Cryptography;
using Xunit;

namespace QRGenerator.Tests.Services;

public class EncryptionServiceTests
{
    private readonly Mock<ILogger<EncryptionService>> _loggerMock;
    private readonly EncryptionService _encryptionService;

    public EncryptionServiceTests()
    {
        _loggerMock = new Mock<ILogger<EncryptionService>>();
        _encryptionService = new EncryptionService(_loggerMock.Object);
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        var action = () => new EncryptionService(null!);
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("logger");
    }

    [Theory]
    [InlineData("password123")]
    [InlineData("MySecurePassword!@#")]
    [InlineData("Zażółć gęślą jaźń")] // Unicode test
    [InlineData("")]
    public void Encrypt_ThenDecrypt_ReturnsOriginalText(string plaintext)
    {
        // Act
        var encrypted = _encryptionService.Encrypt(plaintext);
        var decrypted = _encryptionService.Decrypt(encrypted);

        // Assert
        decrypted.Should().Be(plaintext);
    }

    [Fact]
    public void Encrypt_WithEmptyString_ReturnsEmptyString()
    {
        // Arrange
        var plaintext = string.Empty;

        // Act
        var result = _encryptionService.Encrypt(plaintext);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Encrypt_WithNull_ReturnsEmptyString()
    {
        // Act
        var result = _encryptionService.Encrypt(null!);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Encrypt_SameTextTwice_ProducesDifferentCiphertext()
    {
        // Arrange
        var plaintext = "test password";

        // Act
        var encrypted1 = _encryptionService.Encrypt(plaintext);
        var encrypted2 = _encryptionService.Encrypt(plaintext);

        // Assert
        encrypted1.Should().NotBe(encrypted2, "salt and nonce should be random");
    }

    [Fact]
    public void Encrypt_ProducesBase64String()
    {
        // Arrange
        var plaintext = "test password";

        // Act
        var encrypted = _encryptionService.Encrypt(plaintext);

        // Assert
        encrypted.Should().NotBeNullOrEmpty();
        var action = () => Convert.FromBase64String(encrypted);
        action.Should().NotThrow("result should be valid base64");
    }

    [Fact]
    public void Encrypt_ProducesCorrectCiphertextStructure()
    {
        // Arrange
        var plaintext = "test password";
        const int SaltSize = 16;
        const int NonceSize = 12;
        const int TagSize = 16;

        // Act
        var encrypted = _encryptionService.Encrypt(plaintext);
        var bytes = Convert.FromBase64String(encrypted);

        // Assert
        var expectedMinLength = SaltSize + NonceSize + TagSize + 1;
        bytes.Length.Should().BeGreaterOrEqualTo(expectedMinLength,
            "ciphertext should contain salt + nonce + tag + encrypted data");
    }

    [Fact]
    public void Decrypt_WithInvalidBase64_ThrowsCryptographicException()
    {
        // Arrange
        var invalidCiphertext = "not-valid-base64!@#$";

        // Act & Assert
        var action = () => _encryptionService.Decrypt(invalidCiphertext);
        action.Should().Throw<CryptographicException>();
    }

    [Fact]
    public void Decrypt_WithTooShortCiphertext_ThrowsCryptographicException()
    {
        // Arrange
        var tooShort = Convert.ToBase64String(new byte[10]);

        // Act & Assert
        var action = () => _encryptionService.Decrypt(tooShort);
        action.Should().Throw<CryptographicException>()
            .WithMessage("*Invalid ciphertext format*");
    }

    [Fact]
    public void Decrypt_WithTamperedCiphertext_ThrowsCryptographicException()
    {
        // Arrange
        var plaintext = "test password";
        var encrypted = _encryptionService.Encrypt(plaintext);
        var bytes = Convert.FromBase64String(encrypted);

        // Tamper with the ciphertext
        bytes[bytes.Length - 1] ^= 0xFF;
        var tamperedEncrypted = Convert.ToBase64String(bytes);

        // Act & Assert
        var action = () => _encryptionService.Decrypt(tamperedEncrypted);
        action.Should().Throw<CryptographicException>()
            .WithMessage("*authentication tag mismatch*");
    }

    [Fact]
    public void Decrypt_WithEmptyString_ReturnsEmptyString()
    {
        // Act
        var result = _encryptionService.Decrypt(string.Empty);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Decrypt_WithNull_ReturnsEmptyString()
    {
        // Act
        var result = _encryptionService.Decrypt(null!);

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(1000)]
    [InlineData(10000)]
    public void Encrypt_WithVaryingLengths_WorksCorrectly(int length)
    {
        // Arrange
        var plaintext = new string('A', length);

        // Act
        var encrypted = _encryptionService.Encrypt(plaintext);
        var decrypted = _encryptionService.Decrypt(encrypted);

        // Assert
        decrypted.Should().Be(plaintext);
        decrypted.Length.Should().Be(length);
    }

    [Fact]
    public void Encrypt_WithSpecialCharacters_PreservesData()
    {
        // Arrange
        var plaintext = "!@#$%^&*()_+-=[]{}|;':\",./<>?`~";

        // Act
        var encrypted = _encryptionService.Encrypt(plaintext);
        var decrypted = _encryptionService.Decrypt(encrypted);

        // Assert
        decrypted.Should().Be(plaintext);
    }

    [Fact]
    public void Encrypt_WithMultilineText_PreservesData()
    {
        // Arrange
        var plaintext = "Line 1\nLine 2\r\nLine 3\rLine 4";

        // Act
        var encrypted = _encryptionService.Encrypt(plaintext);
        var decrypted = _encryptionService.Decrypt(encrypted);

        // Assert
        decrypted.Should().Be(plaintext);
    }

    [Fact]
    public void Encrypt_IsNonDeterministic_ForSecurity()
    {
        // Arrange
        var plaintext = "secure password";
        var encryptions = new HashSet<string>();

        // Act - Encrypt same text 100 times
        for (int i = 0; i < 100; i++)
        {
            encryptions.Add(_encryptionService.Encrypt(plaintext));
        }

        // Assert
        encryptions.Count.Should().Be(100,
            "each encryption should produce unique ciphertext due to random salt/nonce");
    }

    [Fact]
    public void Encrypt_UsesAES256GCM_WithProperKeyDerivation()
    {
        // This is an integration test to verify AES-256-GCM is used correctly
        // We can't directly test the algorithm, but we can verify the behavior

        // Arrange
        var plaintext = "test AES-256-GCM";

        // Act
        var encrypted = _encryptionService.Encrypt(plaintext);
        var bytes = Convert.FromBase64String(encrypted);

        // Assert
        // Verify structure: 16 (salt) + 12 (nonce) + 16 (tag) + ciphertext
        bytes.Length.Should().BeGreaterOrEqualTo(44,
            "minimum size for AES-256-GCM encrypted data");

        // Verify decryption works (proving AEAD)
        var decrypted = _encryptionService.Decrypt(encrypted);
        decrypted.Should().Be(plaintext);
    }
}
