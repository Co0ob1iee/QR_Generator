# Internacjonalizacja (i18n) - QR Generator

## Przegląd

QR Generator obsługuje wielojęzyczność poprzez system tłumaczeń Qt. Obecnie dostępne języki:
- 🇵🇱 Polski (domyślny)
- 🇬🇧 Angielski

---

## Dla Użytkowników

### Zmiana Języka

Język jest automatycznie wykrywany z ustawień systemowych. Aby wymusić konkretny język:

```bash
# Angielski
LANG=en_US.UTF-8 ./qr-generator

# Polski
LANG=pl_PL.UTF-8 ./qr-generator
```

### Dodanie Nowego Języka

Jeśli chcesz dodać tłumaczenie dla swojego języka, zobacz sekcję "Dla Tłumaczy" poniżej.

---

## Dla Deweloperów

### Przygotowanie Kodu do Tłumaczenia

Wszystkie stringi widoczne dla użytkownika powinny być owinięte w `tr()`:

```cpp
// ❌ ZŁE - hardcoded string
setWindowTitle("Generator Kodów QR");
showError("Błąd podczas otwierania pliku");

// ✅ DOBRE - z tr()
setWindowTitle(tr("QR Code Generator"));
showError(tr("Error opening file"));
```

### Kontekst Tłumaczeń

Użyj `tr()` wewnątrz klasy QObject lub określ kontekst ręcznie:

```cpp
// W klasie dziedziczącej po QObject
class MyWidget : public QWidget {
    Q_OBJECT
public:
    MyWidget() {
        setTitle(tr("My Title"));  // Kontekst: MyWidget
    }
};

// Poza klasą QObject
QString text = QCoreApplication::translate("MainContext", "Hello World");
```

### Dynamiczne Tłumaczenia

Dla stringów z parametrami:

```cpp
// Jeden parametr
showInfo(tr("File saved as: %1").arg(filename));

// Wiele parametrów
showError(tr("Cannot open %1: %2").arg(filename).arg(errorMsg));

// Liczba mnoga (plural)
tr("%n network(s) loaded", "", count);
```

### Komentarze dla Tłumaczy

Dodaj kontekst dla nieoczywistych tłumaczeń:

```cpp
//: Tooltip dla przycisku
m_button->setToolTip(tr("Click to save"));

//~ Krótka forma, max 10 znaków
m_shortLabel->setText(tr("OK"));
```

---

## Dla Tłumaczy

### Workflow Tłumaczenia

1. **Ekstrakcja stringów** (lupdate)
2. **Tłumaczenie** (Qt Linguist lub edytor)
3. **Kompilacja** (lrelease)

### Krok 1: Ekstrakcja Stringów

```bash
cd /path/to/QR_Generator
lupdate . -ts translations/qrgenerator_pl.ts
```

Lub dla wszystkich języków:

```bash
lupdate . -ts translations/qrgenerator_pl.ts translations/qrgenerator_en.ts
```

### Krok 2: Edycja Tłumaczeń

#### Opcja A: Qt Linguist (Zalecane)

Qt Linguist to graficzne narzędzie do tłumaczeń:

```bash
# Instalacja
sudo apt install qt6-tools-dev-tools  # Ubuntu/Debian
sudo pacman -S qt6-tools               # Arch Linux

# Uruchomienie
linguist translations/qrgenerator_pl.ts
```

**Interfejs Qt Linguist:**
- Lewy panel: Lista stringów do przetłumaczenia
- Środek: Oryginalny tekst
- Dół: Pole tłumaczenia
- Prawy panel: Sugestie i słownik

**Status tłumaczeń:**
- 🟢 **Finished:** Przetłumaczone i zatwierdzone
- 🟡 **Unfinished:** Przetłumaczone ale niezatwierdzone
- 🔴 **Obsolete:** Nieużywane (można usunąć)
- ⚪ **Empty:** Do przetłumaczenia

#### Opcja B: Ręczna Edycja XML

Plik `.ts` to XML, można edytować ręcznie:

```xml
<message>
    <source>QR Code Generator</source>
    <translation>Generator Kodów QR</translation>
</message>

<message>
    <source>Cannot open camera</source>
    <translation>Nie można otworzyć kamery</translation>
</message>
```

### Krok 3: Kompilacja Tłumaczeń

Konwertuj `.ts` do `.qm` (binarny format Qt):

```bash
lrelease translations/qrgenerator_pl.ts
```

Lub automatycznie podczas budowania (CMake robi to za Ciebie).

---

## Struktura Plików Tłumaczeń

### Format .ts (XML)

```xml
<?xml version="1.0" encoding="utf-8"?>
<!DOCTYPE TS>
<TS version="2.1" language="pl_PL">
<context>
    <name>QRGenerator</name>
    <message>
        <location filename="src/qrgenerator.cpp" line="7"/>
        <source>QR Code Generator - C++ Qt</source>
        <translation>Generator Kodów QR - C++ Qt</translation>
    </message>
    <message>
        <location filename="src/utils.cpp" line="80"/>
        <source>Error</source>
        <translation>Błąd</translation>
    </message>
</context>
</TS>
```

**Pola:**
- `<source>`: Oryginalny tekst (angielski)
- `<translation>`: Przetłumaczony tekst
- `<location>`: Lokalizacja w kodzie (automatycznie)
- `<context>`: Kontekst (nazwa klasy)

---

## Wsparcie dla Nowych Języków

### Dodanie Nowego Języka (np. Niemiecki)

1. **Utwórz plik tłumaczenia:**
```bash
touch translations/qrgenerator_de.ts
```

2. **Dodaj do CMakeLists.txt:**
```cmake
set(TS_FILES
    translations/qrgenerator_pl.ts
    translations/qrgenerator_en.ts
    translations/qrgenerator_de.ts  # Nowy
)
```

3. **Wygeneruj szablon:**
```bash
lupdate . -ts translations/qrgenerator_de.ts
```

4. **Przetłumacz w Qt Linguist:**
```bash
linguist translations/qrgenerator_de.ts
```

5. **Skompiluj i przetestuj:**
```bash
mkdir build && cd build
cmake .. && make
LANG=de_DE.UTF-8 ./bin/qr-generator
```

---

## Testowanie Tłumaczeń

### Test Lokalnie

```bash
# Angielski
LANG=en_US.UTF-8 ./qr-generator

# Polski
LANG=pl_PL.UTF-8 ./qr-generator

# Niemiecki (jeśli dodany)
LANG=de_DE.UTF-8 ./qr-generator
```

### Test w Qt Creator

1. Otwórz projekt w Qt Creator
2. Przejdź do "Projects" → "Run"
3. W "Environment" dodaj zmienną: `LANG=en_US.UTF-8`
4. Uruchom aplikację

### Test Automatyczny

Dodaj test do weryfikacji tłumaczeń:

```cpp
void TestI18n::testTranslations() {
    QTranslator translator;
    bool loaded = translator.load(":/translations/qrgenerator_pl.qm");

    QVERIFY2(loaded, "Nie można wczytać polskiego tłumaczenia");

    QCoreApplication::installTranslator(&translator);

    // Sprawdź przykładowe tłumaczenie
    QString text = QCoreApplication::translate("QRGenerator", "Error");
    QCOMPARE(text, "Błąd");
}
```

---

## Najlepsze Praktyki

### 1. Używaj Kontekstu

```cpp
// Różne konteksty dla tego samego słowa
class FileDialog : public QDialog {
    // "Open" jako akcja
    button->setText(tr("Open"));
};

class StatusBar : public QWidget {
    // "Open" jako status
    label->setText(tr("Open"));
};
```

### 2. Unikaj Konkatenacji

```cpp
// ❌ ZŁE - trudne do przetłumaczenia
QString msg = tr("You have ") + QString::number(count) + tr(" messages");

// ✅ DOBRE
QString msg = tr("You have %1 message(s)", "", count).arg(count);
```

### 3. Liczba Mnoga

```cpp
// ❌ ZŁE
QString text = count == 1 ? tr("1 file") : tr("%1 files").arg(count);

// ✅ DOBRE - obsługuje różne formy w różnych językach
QString text = tr("%n file(s)", "", count);
```

W pliku .ts:
```xml
<message numerus="yes">
    <source>%n file(s)</source>
    <translation>
        <numerusform>%n plik</numerusform>
        <numerusform>%n pliki</numerusform>
        <numerusform>%n plików</numerusform>
    </translation>
</message>
```

### 4. Kontekst dla Skrótów Klawiaturowych

```cpp
// Skróty NIE powinny być tłumaczone
m_action->setShortcut(QKeySequence::Open);  // Ctrl+O

// Ale tooltip tak
m_action->setToolTip(tr("Open file (Ctrl+O)"));
```

---

## Zasoby Embedded (Qt Resource System)

Dla dystrybucji, można embedować tłumaczenia w executable:

### 1. Utwórz plik zasobów `resources.qrc`:

```xml
<RCC>
    <qresource prefix="/translations">
        <file>translations/qrgenerator_pl.qm</file>
        <file>translations/qrgenerator_en.qm</file>
    </qresource>
</RCC>
```

### 2. Dodaj do CMakeLists.txt:

```cmake
qt6_add_resources(RESOURCES resources.qrc)
add_executable(qrgenerator ${SOURCES} ${RESOURCES})
```

### 3. Wczytaj w main.cpp:

```cpp
int main(int argc, char *argv[]) {
    QApplication app(argc, argv);

    QTranslator translator;
    QString locale = QLocale::system().name();

    if (translator.load(":/translations/qrgenerator_" + locale + ".qm")) {
        app.installTranslator(&translator);
    }

    // ...
}
```

---

## Narzędzia i Edytory

### Qt Linguist
- **Opis:** Oficjalne narzędzie Qt
- **URL:** https://doc.qt.io/qt-6/linguist-manual.html
- **Zalety:** Integracja z Qt, sugestie, słownik

### Poedit
- **Opis:** Popularny edytor PO/TS
- **URL:** https://poedit.net/
- **Zalety:** Ładniejszy interfejs, wspiera wiele formatów

### Weblate
- **Opis:** Platforma do kolaboracyjnego tłumaczenia
- **URL:** https://weblate.org/
- **Zalety:** Online, wiele osób, integracja z Git

---

## FAQ

### Q: Czy mogę mieszać języki w jednej aplikacji?
**A:** Tak, można dynamicznie zmieniać translator:
```cpp
void changeLanguage(const QString& locale) {
    static QTranslator* translator = nullptr;

    if (translator) {
        qApp->removeTranslator(translator);
        delete translator;
    }

    translator = new QTranslator(qApp);
    translator->load("qrgenerator_" + locale + ".qm");
    qApp->installTranslator(translator);

    // Odśwież UI
    ui->retranslateUi(this);
}
```

### Q: Co z tłumaczeniem znaków specjalnych?
**A:** Zachowaj HTML/markdown:
```cpp
// Zachowaj tagi HTML
tr("<b>Error:</b> Cannot save file");

// Zachowaj \n
tr("Line 1\nLine 2");
```

### Q: Jak przetłumaczyć dynamiczne stringi?
**A:** Użyj kontekstu:
```cpp
QStringList items = {"Apple", "Banana", "Cherry"};

for (const QString& item : items) {
    QString translated = QCoreApplication::translate("Fruits", item.toUtf8());
    // ...
}
```

### Q: Czy tłumaczenia wpływają na wydajność?
**A:** Minimalnie. Pliki `.qm` są zoptymalizowane i ładowane do pamięci.

---

## Przykłady z QR Generator

### Tytuł okna:
```cpp
// src/qrgenerator.cpp:7
setWindowTitle(tr("QR Code Generator - C++ Qt"));
```

### Komunikaty błędów:
```cpp
// src/utils.cpp
void QRGenerator::showError(const QString& message) {
    QMessageBox::critical(this, tr("Error"), message);
}
```

### Zakładki:
```cpp
// src/ui_setup.cpp
m_tabWidget->addTab(urlWidget, tr("URL"));
m_tabWidget->addTab(textWidget, tr("Text"));
m_tabWidget->addTab(contactWidget, tr("Contact"));
m_tabWidget->addTab(wifiWidget, tr("WiFi"));
m_tabWidget->addTab(readerWidget, tr("QR Reader"));
```

---

## Checklist dla Nowego Wydania

Przed wydaniem sprawdź:

- [ ] Wszystkie stringi owinięte w `tr()`
- [ ] `lupdate` uruchomione dla wszystkich języków
- [ ] Wszystkie tłumaczenia ukończone (100%)
- [ ] Testy w różnych językach przeszły
- [ ] `.qm` pliki wygenerowane
- [ ] Dokumentacja zaktualizowana

---

## Dodatkowe Zasoby

- **Qt i18n Documentation:** https://doc.qt.io/qt-6/internationalization.html
- **Qt Linguist Manual:** https://doc.qt.io/qt-6/linguist-manual.html
- **Plurals w różnych językach:** https://www.unicode.org/cldr/charts/latest/supplemental/language_plural_rules.html

---

*Dokument utworzony: 2025-11-18*
*Wersja: 1.0*
*Kontrybutorzy mile widziani!*
