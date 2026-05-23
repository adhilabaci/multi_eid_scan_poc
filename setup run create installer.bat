@echo off
setlocal

REM Get current folder path (where this .bat is)
set "SOURCE_DIR=%~dp0"
set "DRIVE_LETTER=X:"

REM Map subst drive
subst %DRIVE_LETTER% "%SOURCE_DIR%"

REM Run Inno Setup with mapped path
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "%DRIVE_LETTER%\EIDLink_api_fork\setup.iss"

REM Clean up
subst %DRIVE_LETTER% /d

endlocal