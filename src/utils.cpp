#include "qrgenerator.h"

// Implementacja pozostałych metod

void QRGenerator::saveQRImage()
{
    if (m_currentQR.isNull()) {
        showError("Brak kodu QR do zapisania");
        return;
    }
    
    QString fileName = QFileDialog::getSaveFileName(this,
        "Zapisz kod QR",
        QStandardPaths::writableLocation(QStandardPaths::PicturesLocation) + "/qr_code.png",
        "Pliki PNG (*.png)");
    
    if (!fileName.isEmpty()) {
        if (m_currentQR.save(fileName, "PNG")) {
            showInfo("Kod QR został zapisany jako: " + QFileInfo(fileName).fileName());
        } else {
            showError("Nie można zapisać pliku");
        }
    }
}

void QRGenerator::copyToClipboard()
{
    QClipboard* clipboard = QApplication::clipboard();
    
    // Sprawdź aktywną zakładkę i skopiuj odpowiednie dane
    int currentTab = m_tabWidget->currentIndex();
    QString textToCopy;
    
    switch (currentTab) {
        case 0: // URL
            textToCopy = m_urlEdit->text();
            break;
        case 1: // Tekst
            textToCopy = m_textEdit->toPlainText();
            break;
        case 2: // Kontakt
            textToCopy = generateVCard();
            break;
        case 3: // WiFi
            textToCopy = generateWiFiString();
            break;
        default:
            textToCopy = "Brak danych do skopiowania";
    }
    
    if (!textToCopy.isEmpty()) {
        clipboard->setText(textToCopy);
        showInfo("Skopiowano do schowka");
    }
}

void QRGenerator::clearQR()
{
    m_qrLabel->clear();
    m_qrLabel->setText("Kod QR pojawi się tutaj");
    m_currentQR = QPixmap();
}

void QRGenerator::copyResult()
{
    QString selectedText = m_resultTextEdit->textCursor().selectedText();
    
    if (selectedText.isEmpty()) {
        selectedText = m_resultTextEdit->toPlainText();
    }
    
    if (!selectedText.isEmpty()) {
        QApplication::clipboard()->setText(selectedText);
        showInfo("Wynik skopiowany do schowka");
    }
}

void QRGenerator::showError(const QString& message)
{
    QMessageBox::critical(this, "Błąd", message);
}

void QRGenerator::showInfo(const QString& message)
{
    QMessageBox::information(this, "Informacja", message);
}

// Metody walidacji danych wejściowych

bool QRGenerator::isValidUrl(const QString& url) const
{
    if (url.isEmpty()) {
        return false;
    }

    // Wzorzec regex dla URL (uproszczony)
    QRegularExpression urlRegex(
        "^(https?:\\/\\/)?"                     // Protokół (opcjonalny)
        "((([a-z\\d]([a-z\\d-]*[a-z\\d])*)\\.)+[a-z]{2,}|" // Domena
        "((\\d{1,3}\\.){3}\\d{1,3}))"           // LUB adres IP
        "(\\:\\d+)?(\\/[-a-z\\d%_.~+]*)*"       // Port i ścieżka
        "(\\?[;&a-z\\d%_.~+=-]*)?"              // Query string
        "(\\#[-a-z\\d_]*)?$",                   // Fragment
        QRegularExpression::CaseInsensitiveOption
    );

    return urlRegex.match(url).hasMatch();
}

bool QRGenerator::isValidEmail(const QString& email) const
{
    if (email.isEmpty()) {
        return true; // Pusty email jest opcjonalny
    }

    // Wzorzec regex dla email (RFC 5322 uproszczony)
    QRegularExpression emailRegex(
        "^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\\.[a-zA-Z]{2,}$"
    );

    return emailRegex.match(email).hasMatch();
}

bool QRGenerator::isValidPhone(const QString& phone) const
{
    if (phone.isEmpty()) {
        return true; // Pusty telefon jest opcjonalny
    }

    // Wzorzec regex dla numeru telefonu (międzynarodowy format)
    // Akceptuje: +48123456789, +48 123 456 789, (48) 123-456-789, etc.
    QRegularExpression phoneRegex(
        "^[+]?[(]?[0-9]{1,4}[)]?[-\\s\\.]?[(]?[0-9]{1,4}[)]?[-\\s\\.]?[0-9]{1,9}$"
    );

    return phoneRegex.match(phone).hasMatch();
}

// Metoda pomocnicza - createQRImage (opcjonalna - może być używana w przyszłości)
QPixmap QRGenerator::createQRImage(const QString& data, int size)
{
    // Ta metoda może być używana do tworzenia QR o określonym rozmiarze
    try {
        // Użycie smart pointera dla automatycznego zarządzania pamięcią
        auto qrCode = std::unique_ptr<QRcode, decltype(&QRcode_free)>(
            QRcode_encodeString(data.toUtf8().constData(),
                              0, QR_ECLEVEL_M, QR_MODE_8, 1),
            QRcode_free
        );

        if (!qrCode) {
            return QPixmap();
        }

        int qrSize = qrCode->width;
        int scale = size / qrSize;
        if (scale < 1) scale = 1;

        int border = 4;
        int imageSize = (qrSize + 2 * border) * scale;

        QImage qrImage(imageSize, imageSize, QImage::Format_RGB32);
        qrImage.fill(Qt::white);

        for (int y = 0; y < qrSize; y++) {
            for (int x = 0; x < qrSize; x++) {
                if (qrCode->data[y * qrSize + x] & 1) {
                    for (int dy = 0; dy < scale; dy++) {
                        for (int dx = 0; dx < scale; dx++) {
                            int px = (x + border) * scale + dx;
                            int py = (y + border) * scale + dy;
                            if (px < imageSize && py < imageSize) {
                                qrImage.setPixel(px, py, qRgb(0, 0, 0));
                            }
                        }
                    }
                }
            }
        }

        // Pamięć jest automatycznie zwalniana przez unique_ptr
        return QPixmap::fromImage(qrImage);

    } catch (...) {
        return QPixmap();
    }
}


