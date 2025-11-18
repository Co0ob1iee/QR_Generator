# Aktualizacja Szyfrowania do AES-256

## Status Obecny

Obecna implementacja wykorzystuje **ulepszoną wersję XOR cipher** z następującymi elementami:
- Losowy salt (16 bajtów) dla każdego hasła
- PBKDF2-podobne wyprowadzanie klucza (1000 rund SHA-256)
- Master key bazowany na `QSysInfo::machineUniqueId()`

**Poziom bezpieczeństwa:** DOBRY dla użytku lokalnego, NIEWYSTARCZAJĄCY dla produkcji

---

## Dlaczego AES-256?

### Problemy z obecnym rozwiązaniem:
1. **XOR jest deterministyczny** - przy znanym plaintexcie można odzyskać klucz
2. **Brak standardowego formatu** - trudny w audycie bezpieczeństwa
3. **Brak zgodności ze standardami** - nie spełnia wymogów FIPS 140-2

### Zalety AES-256:
1. ✅ **Standard przemysłowy** - używany przez banki i wojsko
2. ✅ **Dobrze przetestowany** - lata audytów bezpieczeństwa
3. ✅ **Zgodność z FIPS** - certyfikowany algorytm
4. ✅ **Hardware acceleration** - wsparcie CPU (AES-NI)
5. ✅ **Biblioteki gotowe** - OpenSSL, QCA, Botan

---

## Opcje Implementacji

### Opcja 1: OpenSSL (Zalecana)
**Opis:** Najpopularniejsza biblioteka kryptograficzna

**Zalety:**
- Bardzo dojrzała (20+ lat rozwoju)
- Dostępna prawie wszędzie
- Dokumentacja i przykłady
- Wsparcie dla AES-256-GCM (authenticated encryption)

**Wady:**
- API w stylu C (trudniejsze w użyciu)
- Duża biblioteka (~3MB)

**Instalacja:**
```bash
# Ubuntu/Debian
sudo apt install libssl-dev

# Arch Linux
sudo pacman -S openssl

# Fedora
sudo dnf install openssl-devel
```

**Przykład implementacji:**
```cpp
#include <openssl/evp.h>
#include <openssl/rand.h>
#include <openssl/sha.h>

QString encryptPasswordAES(const QString& password, const QByteArray& masterKey) {
    // Wygeneruj losowy salt i IV
    unsigned char salt[16];
    unsigned char iv[16];
    RAND_bytes(salt, sizeof(salt));
    RAND_bytes(iv, sizeof(iv));

    // Wyprowadź klucz używając PBKDF2
    unsigned char key[32]; // 256 bits
    PKCS5_PBKDF2_HMAC(
        masterKey.constData(), masterKey.size(),
        salt, sizeof(salt),
        10000, // iteracje
        EVP_sha256(),
        32, key
    );

    // Zaszyfruj używając AES-256-GCM
    EVP_CIPHER_CTX* ctx = EVP_CIPHER_CTX_new();
    EVP_EncryptInit_ex(ctx, EVP_aes_256_gcm(), NULL, key, iv);

    QByteArray plaintext = password.toUtf8();
    unsigned char ciphertext[1024];
    int len, ciphertext_len;

    EVP_EncryptUpdate(ctx, ciphertext, &len,
                      (unsigned char*)plaintext.constData(),
                      plaintext.size());
    ciphertext_len = len;

    EVP_EncryptFinal_ex(ctx, ciphertext + len, &len);
    ciphertext_len += len;

    // Pobierz tag uwierzytelniający (GCM)
    unsigned char tag[16];
    EVP_CIPHER_CTX_ctrl(ctx, EVP_CTRL_GCM_GET_TAG, 16, tag);

    EVP_CIPHER_CTX_free(ctx);

    // Zwróć salt + IV + ciphertext + tag jako base64
    QByteArray result;
    result.append((char*)salt, sizeof(salt));
    result.append((char*)iv, sizeof(iv));
    result.append((char*)ciphertext, ciphertext_len);
    result.append((char*)tag, sizeof(tag));

    return result.toBase64();
}
```

---

### Opcja 2: QCA (Qt Cryptographic Architecture)
**Opis:** Natywna biblioteka Qt dla kryptografii

**Zalety:**
- Integracja z Qt
- API w stylu Qt (łatwiejsze)
- Mniejsza krzywa uczenia dla developerów Qt

**Wady:**
- Mniejsza społeczność
- Wymaga dodatkowego pakietu
- Backend może używać OpenSSL (dodatkowa warstwa)

**Instalacja:**
```bash
# Ubuntu/Debian
sudo apt install libqca-qt6-dev libqca-qt6-plugins

# Arch Linux
sudo pacman -S qca-qt6

# Fedora
sudo dnf install qca-qt6-devel
```

**Przykład implementacji:**
```cpp
#include <QtCrypto>

QString encryptPasswordQCA(const QString& password, const QByteArray& masterKey) {
    QCA::Initializer init;

    // Wyprowadź klucz używając PBKDF2
    QCA::SecureArray salt = QCA::Random::randomArray(16);
    QCA::PBKDF2 pbkdf2("sha256");
    QCA::SymmetricKey key = pbkdf2.makeKey(
        QCA::SecureArray(masterKey),
        QCA::InitializationVector(salt),
        32, // 256 bits
        10000 // iteracje
    );

    // Zaszyfruj używając AES-256-CBC
    QCA::InitializationVector iv(16);
    QCA::Cipher cipher("aes256", QCA::Cipher::CBC,
                       QCA::Cipher::DefaultPadding,
                       QCA::Encode, key, iv);

    QCA::SecureArray encrypted = cipher.process(
        QCA::SecureArray(password.toUtf8())
    );

    // Zwróć salt + IV + ciphertext jako base64
    QByteArray result;
    result.append(salt.toByteArray());
    result.append(iv.toByteArray());
    result.append(encrypted.toByteArray());

    return result.toBase64();
}
```

---

### Opcja 3: Botan
**Opis:** Nowoczesna biblioteka kryptograficzna w C++

**Zalety:**
- Czysty C++ (nowoczesne API)
- Bardzo bezpieczna
- Dobrze dokumentowana

**Wady:**
- Mniej popularna niż OpenSSL
- Większy rozmiar
- Rzadsza w repozytoriach dystrybucji

**Instalacja:**
```bash
# Zazwyczaj trzeba kompilować ze źródeł
git clone https://github.com/randombit/botan.git
cd botan
./configure.py --prefix=/usr/local
make
sudo make install
```

---

## Plan Migracji

### Faza 1: Przygotowanie (1-2 dni)
1. ✅ Dodaj testy dla obecnej implementacji
2. ⬜ Wybierz bibliotekę (zalecane: OpenSSL)
3. ⬜ Zainstaluj zależności
4. ⬜ Przeczytaj dokumentację

### Faza 2: Implementacja (2-3 dni)
1. ⬜ Utwórz nowe metody `encryptPasswordAES()` i `decryptPasswordAES()`
2. ⬜ Zaimplementuj logikę szyfrowania
3. ⬜ Dodaj testy dla nowej implementacji
4. ⬜ Weryfikuj zgodność z testami

### Faza 3: Migracja Danych (1 dzień)
1. ⬜ Stwórz narzędzie do migracji starych haseł
2. ⬜ Dodaj wersjonowanie formatu danych (np. `version: 2` w JSON)
3. ⬜ Automatyczne wykrywanie starego formatu

**Przykład migracji:**
```cpp
QString QRGenerator::decryptPassword(const QString& encrypted) {
    // Wykryj wersję formatu
    QByteArray data = QByteArray::fromBase64(encrypted.toUtf8());

    if (data.size() < 17) {
        // Stary format (brak wersji)
        return decryptPasswordLegacy(encrypted);
    }

    // Nowy format: [version:1byte][data]
    quint8 version = data[0];

    switch (version) {
        case 1:
            return decryptPasswordLegacy(encrypted);
        case 2:
            return decryptPasswordAES(encrypted);
        default:
            qCWarning(qrgen_crypto) << "Nieznana wersja szyfrowania:" << version;
            return QString();
    }
}
```

### Faza 4: Testowanie (2 dni)
1. ⬜ Testy jednostkowe
2. ⬜ Testy integracyjne
3. ⬜ Testy migracji
4. ⬜ Code review

### Faza 5: Wdrożenie (1 dzień)
1. ⬜ Update dokumentacji
2. ⬜ Release notes
3. ⬜ Migracja w tle dla użytkowników

**Łączny czas: 6-9 dni**

---

## CMakeLists.txt - Konfiguracja

### Dla OpenSSL:
```cmake
# Znajdź OpenSSL
find_package(OpenSSL REQUIRED)

# Linkuj z OpenSSL
target_link_libraries(qrgenerator
    # ... inne biblioteki ...
    OpenSSL::SSL
    OpenSSL::Crypto
)

# Dodaj definicję
target_compile_definitions(qrgenerator PRIVATE USE_OPENSSL_AES)
```

### Dla QCA:
```cmake
# Znajdź QCA
find_package(Qca-qt6 REQUIRED)

# Linkuj z QCA
target_link_libraries(qrgenerator
    # ... inne biblioteki ...
    qca-qt6
)

# Dodaj definicję
target_compile_definitions(qrgenerator PRIVATE USE_QCA_AES)
```

---

## Testowanie Bezpieczeństwa

Po implementacji AES-256, zalecane testy:

1. **Testy kryptograficzne:**
   ```bash
   # Użyj narzędzi jak cryptsetup do weryfikacji
   openssl enc -d -aes-256-cbc -in encrypted.bin -out decrypted.txt
   ```

2. **Testy penetracyjne:**
   - Próba odzyskania klucza z known plaintext
   - Analiza timing attacks
   - Testy side-channel attacks

3. **Code audit:**
   - Brak hardcoded secrets
   - Prawidłowe użycie CSPRNG (Cryptographically Secure PRNG)
   - Właściwe czyszczenie kluczy z pamięci

---

## Bezpieczeństwo Klucza Master

**WAŻNE:** Klucz master powinien być przechowywany bezpiecznie!

### Opcje:
1. **System keyring** (Zalecane dla desktopów)
   - Linux: `libsecret` (GNOME Keyring, KWallet)
   - Przykład: `qtkeychain` library

2. **Derived from user password**
   - Użytkownik podaje hasło przy starcie
   - PBKDF2 z wysoką liczbą iteracji (100,000+)

3. **TPM (Trusted Platform Module)**
   - Hardware security module
   - Wymaga wsparcia platformy

---

## Dodatkowe Zasoby

### Dokumentacja:
- OpenSSL: https://www.openssl.org/docs/
- QCA: https://api.kde.org/qca/html/
- Botan: https://botan.randombit.net/handbook/

### Tutoriale:
- [OpenSSL AES-256-GCM](https://wiki.openssl.org/index.php/EVP_Authenticated_Encryption_and_Decryption)
- [Qt Cryptographic Architecture](https://userbase.kde.org/KDE_Utils/Qt_Cryptographic_Architecture)

### Książki:
- "Practical Cryptography" - Niels Ferguson & Bruce Schneier
- "Applied Cryptography" - Bruce Schneier

---

## Podsumowanie

**Obecna implementacja:** DOBRA dla użytku lokalnego
**Zalecane ulepszenie:** OpenSSL AES-256-GCM
**Czas implementacji:** ~1-2 tygodnie
**Poziom trudności:** Średni

**Czy warto?**
- ✅ TAK dla aplikacji produkcyjnych
- ✅ TAK jeśli przechowujesz wrażliwe dane
- ✅ TAK jeśli planujesz dystrybucję
- ⚠️ OPCJONALNIE dla użytku osobistego

---

*Dokument utworzony: 2025-11-18*
*Autor: Zespół QR Generator*
