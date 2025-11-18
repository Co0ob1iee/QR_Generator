#ifndef LOGGING_H
#define LOGGING_H

#include <QLoggingCategory>

// Kategorie logowania dla różnych modułów aplikacji

// Główna kategoria
Q_DECLARE_LOGGING_CATEGORY(qrgen)

// Moduły specyficzne
Q_DECLARE_LOGGING_CATEGORY(qrgen_wifi)
Q_DECLARE_LOGGING_CATEGORY(qrgen_camera)
Q_DECLARE_LOGGING_CATEGORY(qrgen_qr)
Q_DECLARE_LOGGING_CATEGORY(qrgen_crypto)
Q_DECLARE_LOGGING_CATEGORY(qrgen_validation)
Q_DECLARE_LOGGING_CATEGORY(qrgen_ui)

#endif // LOGGING_H
