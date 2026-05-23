@echo off
set SERVICE_NAME=EIDLink

echo Uninstalling %SERVICE_NAME%...

sc stop %SERVICE_NAME%
sc delete %SERVICE_NAME%

echo Service uninstallation complete.
pause