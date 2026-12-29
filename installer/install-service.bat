@echo off
REM Script d'installation du service Windows ParcAutoManager
REM À exécuter en tant qu'administrateur

set APPDIR=%~dp0
set SERVICE_NAME=ParcAutoManager
set EXE_PATH=%APPDIR%ParcAutoManager.Web.exe

echo Installation du service %SERVICE_NAME%...

REM Créer le répertoire de données
if not exist "C:\ProgramData\ParcAutoManager" mkdir "C:\ProgramData\ParcAutoManager"
if not exist "C:\ProgramData\ParcAutoManager\photos" mkdir "C:\ProgramData\ParcAutoManager\photos"
if not exist "C:\ProgramData\ParcAutoManager\backups" mkdir "C:\ProgramData\ParcAutoManager\backups"

REM Installer le service avec NSSM ou sc.exe
sc.exe create %SERVICE_NAME% binPath= "%EXE_PATH% --port 8090" start= auto DisplayName= "Parc Auto Manager"
if %errorlevel% neq 0 (
    echo Erreur lors de la création du service. Code: %errorlevel%
    exit /b %errorlevel%
)

REM Configurer la description et le démarrage
sc.exe description %SERVICE_NAME% "Gestion de parc automobile - Parc Auto Manager"
sc.exe failure %SERVICE_NAME% reset= 86400 actions= restart/60000/restart/60000

REM Démarrer le service
sc.exe start %SERVICE_NAME%

echo Service %SERVICE_NAME% installé et démarré.
echo Application accessible sur http://localhost:8090
pause
