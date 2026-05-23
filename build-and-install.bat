@echo off
echo Building EID Link Service...

REM Clean previous builds
dotnet clean -c Release

REM Build for 64-bit Windows with all dependencies
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

if errorlevel 1 (
    echo Build failed!
    pause
    exit /b 1
)

REM Create publish directory if it doesn't exist
if not exist "bin\Release\net8.0-windows\win-x64\publish" mkdir "bin\Release\net8.0-windows\win-x64\publish"

echo Copying EID dependencies...
xcopy /Y /I /E "EIDDependancies\*" "bin\Release\net8.0-windows\win-x64\publish\"

REM Run the service installer
call install-debug-service.bat

echo Creating installer...

REM Check if Inno Setup is installed
if not exist "%PROGRAMFILES(X86)%\Inno Setup 6\ISCC.exe" (
    echo Error: Inno Setup 6 is not installed!
    echo Please download and install Inno Setup 6 from https://jrsoftware.org/isdl.php
    pause
    exit /b 1
)

REM Create installer directory if it doesn't exist
if not exist "installer" mkdir installer

REM Compile the installer
"%PROGRAMFILES(X86)%\Inno Setup 6\ISCC.exe" setup.iss

if errorlevel 1 (
    echo Failed to create installer!
    pause
    exit /b 1
)

echo Installer created successfully!
echo You can find the setup file in the 'installer' folder
pause