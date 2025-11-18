@echo off
REM Quick build script for Windows
REM Requires vcpkg to be installed and VCPKG_ROOT environment variable set

echo ========================================
echo QR Generator - Quick Build for Windows
echo ========================================
echo.

REM Check if VCPKG_ROOT is set
if not defined VCPKG_ROOT (
    echo ERROR: VCPKG_ROOT environment variable is not set!
    echo.
    echo Please install vcpkg and set VCPKG_ROOT:
    echo   1. git clone https://github.com/Microsoft/vcpkg.git C:\vcpkg
    echo   2. cd C:\vcpkg
    echo   3. bootstrap-vcpkg.bat
    echo   4. setx VCPKG_ROOT "C:\vcpkg"
    echo.
    pause
    exit /b 1
)

echo VCPKG_ROOT: %VCPKG_ROOT%
echo.

REM Ask user for build type
echo Select build configuration:
echo   1. Debug (with tests and logging)
echo   2. Release (optimized)
echo   3. Release without tests (for distribution)
echo.
set /p BUILD_CHOICE="Enter choice (1-3): "

if "%BUILD_CHOICE%"=="1" (
    set BUILD_TYPE=Debug
    set BUILD_DIR=build\windows-debug
    set BUILD_TESTS=ON
) else if "%BUILD_CHOICE%"=="2" (
    set BUILD_TYPE=Release
    set BUILD_DIR=build\windows-release
    set BUILD_TESTS=ON
) else if "%BUILD_CHOICE%"=="3" (
    set BUILD_TYPE=Release
    set BUILD_DIR=build\windows-release-no-tests
    set BUILD_TESTS=OFF
) else (
    echo Invalid choice!
    pause
    exit /b 1
)

echo.
echo Configuration: %BUILD_TYPE%
echo Build directory: %BUILD_DIR%
echo Tests: %BUILD_TESTS%
echo.

REM Create build directory
if not exist "%BUILD_DIR%" mkdir "%BUILD_DIR%"

cd "%BUILD_DIR%"

REM Configure CMake
echo [1/3] Configuring CMake...
cmake ..\.. ^
    -G "Visual Studio 16 2019" ^
    -A x64 ^
    -DCMAKE_TOOLCHAIN_FILE="%VCPKG_ROOT%/scripts/buildsystems/vcpkg.cmake" ^
    -DCMAKE_BUILD_TYPE=%BUILD_TYPE% ^
    -DBUILD_TESTS=%BUILD_TESTS% ^
    -DENABLE_I18N=ON

if errorlevel 1 (
    echo.
    echo ERROR: CMake configuration failed!
    cd ..\..
    pause
    exit /b 1
)

echo.
echo [2/3] Building project...
cmake --build . --config %BUILD_TYPE% --parallel

if errorlevel 1 (
    echo.
    echo ERROR: Build failed!
    cd ..\..
    pause
    exit /b 1
)

REM Run tests if enabled
if "%BUILD_TESTS%"=="ON" (
    echo.
    echo [3/3] Running tests...
    ctest -C %BUILD_TYPE% --output-on-failure

    if errorlevel 1 (
        echo.
        echo WARNING: Some tests failed!
    ) else (
        echo.
        echo All tests passed!
    )
) else (
    echo.
    echo [3/3] Tests disabled.
)

cd ..\..

echo.
echo ========================================
echo Build completed successfully!
echo ========================================
echo.
echo Executable location:
echo   %BUILD_DIR%\%BUILD_TYPE%\qr-generator.exe
echo.
echo Visual Studio solution:
echo   %BUILD_DIR%\QRGenerator.sln
echo.
echo To run the application:
echo   %BUILD_DIR%\%BUILD_TYPE%\qr-generator.exe
echo.
echo To run tests:
echo   cd %BUILD_DIR%
echo   ctest -C %BUILD_TYPE%
echo.

REM Ask if user wants to open in Visual Studio
set /p OPEN_VS="Open project in Visual Studio 2019? (y/n): "
if /i "%OPEN_VS%"=="y" (
    start "" "%BUILD_DIR%\QRGenerator.sln"
)

pause
