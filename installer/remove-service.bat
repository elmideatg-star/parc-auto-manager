@echo off
REM Script de désinstallation du service Windows ParcAutoManager

set SERVICE_NAME=ParcAutoManager

echo Arret et suppression du service %SERVICE_NAME%...

sc.exe stop %SERVICE_NAME%
timeout /t 3 /nobreak > nul
sc.exe delete %SERVICE_NAME%

if %errorlevel% equ 0 (
    echo Service %SERVICE_NAME% supprimé.
) else (
    echo Erreur lors de la suppression du service. Code: %errorlevel%
)
pause
