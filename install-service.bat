@REM Installs the EID Link Service API as a Windows service.This file help to check the service is workoing correctly.
@echo off
setlocal EnableDelayedExpansion

set SERVICE_NAME=EIDLink
set DISPLAY_NAME=EID Link Service API
set DESCRIPTION="EID Card Reader and API Service"
set INSTALL_DIR=%~dp0bin\Release\net8.0-windows\win-x64\publish
set LOG_PATH=C:\ProgramData\EIDLinkService

echo Creating log directory...
if not exist "%LOG_PATH%" mkdir "%LOG_PATH%"

echo Setting permissions...
icacls "%INSTALL_DIR%" /grant "NT AUTHORITY\SYSTEM":(OI)(CI)F
icacls "%LOG_PATH%" /grant "NT AUTHORITY\SYSTEM":(OI)(CI)F
icacls "%INSTALL_DIR%" /grant "Users":R
icacls "%INSTALL_DIR%" /grant "Administrators":F

echo Removing existing service...
sc query %SERVICE_NAME% >nul 2>&1
if !errorLevel! equ 0 (
    sc stop %SERVICE_NAME%
    timeout /t 5 /nobreak >nul
    sc delete %SERVICE_NAME%
    timeout /t 5 /nobreak >nul
)

echo Creating service...
sc create %SERVICE_NAME% binPath= "%INSTALL_DIR%\api.exe" DisplayName= "%DISPLAY_NAME%" start= auto obj= LocalSystem
sc description %SERVICE_NAME% %DESCRIPTION%
sc config %SERVICE_NAME% type= own start= auto
sc failure %SERVICE_NAME% actions= restart/60000/restart/60000/restart/60000 reset= 86400

echo Setting up network...
netsh http delete urlacl url=http://+:5050/ >nul 2>&1
netsh http add urlacl url=http://+:5050/ user="Everyone"
netsh advfirewall firewall delete rule name="EID Link Service API" >nul 2>&1
netsh advfirewall firewall add rule name="EID Link Service API" dir=in action=allow protocol=TCP localport=5050 enable=yes

echo Enabling and starting service...
sc config %SERVICE_NAME% start= auto
timeout /t 2 /nobreak >nul
sc start %SERVICE_NAME%

echo Checking service status...
timeout /t 5 /nobreak >nul
sc query %SERVICE_NAME%

if errorlevel 1 (
    echo Service failed to start. Checking Windows Event Log...
    powershell -Command "Get-WinEvent -FilterHashtable @{LogName='Application';Level=2} -MaxEvents 3 | Format-List TimeCreated,Message"
)

pause