#include "logging.h"

// Definicje kategorii logowania

// Główna kategoria - włączona domyślnie
Q_LOGGING_CATEGORY(qrgen, "qrgenerator", QtInfoMsg)

// Moduły specyficzne - domyślnie włączone na poziomie INFO
Q_LOGGING_CATEGORY(qrgen_wifi, "qrgenerator.wifi", QtInfoMsg)
Q_LOGGING_CATEGORY(qrgen_camera, "qrgenerator.camera", QtInfoMsg)
Q_LOGGING_CATEGORY(qrgen_qr, "qrgenerator.qr", QtInfoMsg)
Q_LOGGING_CATEGORY(qrgen_crypto, "qrgenerator.crypto", QtInfoMsg)
Q_LOGGING_CATEGORY(qrgen_validation, "qrgenerator.validation", QtInfoMsg)
Q_LOGGING_CATEGORY(qrgen_ui, "qrgenerator.ui", QtInfoMsg)
