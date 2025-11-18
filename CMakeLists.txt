cmake_minimum_required(VERSION 3.16)
project(QRGenerator VERSION 1.0.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# Opcje kompilacji
option(BUILD_TESTS "Build unit tests" ON)
option(ENABLE_I18N "Enable internationalization" ON)

# Znajdź wymagane pakiety
find_package(Qt6 REQUIRED COMPONENTS Core Widgets Gui LinguistTools)
find_package(PkgConfig REQUIRED)
find_package(OpenCV REQUIRED COMPONENTS core imgproc imgcodecs objdetect videoio)

# Sprawdź dostępność libqrencode
pkg_check_modules(QRENCODE REQUIRED libqrencode)

# Aktywuj Qt MOC (Meta Object Compiler)
set(CMAKE_AUTOMOC ON)

# Włącz CTest dla testów jednostkowych
if(BUILD_TESTS)
    enable_testing()
    find_package(Qt6 REQUIRED COMPONENTS Test)
endif()

# Katalogi z plikami nagłówkowymi
include_directories(include)

# Lista plików źródłowych
set(SOURCES
    src/main.cpp
    src/qrgenerator.cpp
    src/ui_setup.cpp
    src/qr_generation.cpp
    src/wifi_handler.cpp
    src/qr_reader.cpp
    src/utils.cpp
    src/logging.cpp
)

# Lista plików nagłówkowych
set(HEADERS
    include/qrgenerator.h
    include/logging.h
)

# Stwórz wykonywany plik
add_executable(qrgenerator ${SOURCES} ${HEADERS})

# Linkuj z bibliotekami
target_link_libraries(qrgenerator 
    Qt6::Core 
    Qt6::Widgets 
    Qt6::Gui
    ${OpenCV_LIBS}
    ${QRENCODE_LIBRARIES}
)

# Dodaj katalogi z nagłówkami
target_include_directories(qrgenerator PRIVATE 
    ${QRENCODE_INCLUDE_DIRS}
    ${OpenCV_INCLUDE_DIRS}
    include/
)

# Dodaj flagi kompilacji
target_compile_options(qrgenerator PRIVATE ${QRENCODE_CFLAGS_OTHER})

# Ustaw właściwości kompilacji
set_target_properties(qrgenerator PROPERTIES
    OUTPUT_NAME "qr-generator"
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin"
)

# Instalacja
install(TARGETS qrgenerator 
    RUNTIME DESTINATION bin
)

# Opcjonalnie - zainstaluj ikonę desktop (jeśli zostanie stworzona)
if(EXISTS "${CMAKE_SOURCE_DIR}/resources/qrgenerator.desktop")
    install(FILES resources/qrgenerator.desktop
        DESTINATION share/applications
    )
endif()

if(EXISTS "${CMAKE_SOURCE_DIR}/resources/qrgenerator.png")
    install(FILES resources/qrgenerator.png
        DESTINATION share/icons/hicolor/256x256/apps
    )
endif()

# Internacjonalizacja (i18n)
if(ENABLE_I18N)
    set(TS_FILES
        translations/qrgenerator_pl.ts
        translations/qrgenerator_en.ts
    )

    qt6_add_translation(QM_FILES ${TS_FILES})

    add_custom_target(translations ALL DEPENDS ${QM_FILES})

    install(FILES ${QM_FILES}
        DESTINATION share/qrgenerator/translations
    )
endif()

# Testy jednostkowe
if(BUILD_TESTS)
    # Wspólna biblioteka z kodem aplikacji (bez main.cpp)
    set(LIB_SOURCES
        src/qrgenerator.cpp
        src/ui_setup.cpp
        src/qr_generation.cpp
        src/wifi_handler.cpp
        src/qr_reader.cpp
        src/utils.cpp
        src/logging.cpp
    )

    add_library(qrgenerator_lib STATIC ${LIB_SOURCES} ${HEADERS})

    target_link_libraries(qrgenerator_lib PUBLIC
        Qt6::Core
        Qt6::Widgets
        Qt6::Gui
        ${OpenCV_LIBS}
        ${QRENCODE_LIBRARIES}
    )

    target_include_directories(qrgenerator_lib PUBLIC
        ${QRENCODE_INCLUDE_DIRS}
        ${OpenCV_INCLUDE_DIRS}
        include/
    )

    target_compile_options(qrgenerator_lib PRIVATE ${QRENCODE_CFLAGS_OTHER})

    # Test walidacji
    add_executable(test_validation tests/test_validation.cpp)
    target_link_libraries(test_validation PRIVATE qrgenerator_lib Qt6::Test)
    add_test(NAME ValidationTests COMMAND test_validation)

    # Test szyfrowania
    add_executable(test_encryption tests/test_encryption.cpp)
    target_link_libraries(test_encryption PRIVATE qrgenerator_lib Qt6::Test)
    add_test(NAME EncryptionTests COMMAND test_encryption)

    # Główna aplikacja linkowana z biblioteką
    add_executable(qrgenerator_with_tests src/main.cpp)
    target_link_libraries(qrgenerator_with_tests PRIVATE qrgenerator_lib)
    set_target_properties(qrgenerator_with_tests PROPERTIES
        OUTPUT_NAME "qr-generator-test"
        RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin"
    )
endif()
