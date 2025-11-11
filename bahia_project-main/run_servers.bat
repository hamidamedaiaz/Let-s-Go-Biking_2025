@echo off
:: Vérifier si le script est exécuté en tant qu'administrateur
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo Ce script doit être exécuté avec des droits administratifs.
    pause
    exit /b
)

:: Démarrer ActiveMQ
echo Démarrage d'ActiveMQ...
cd /d C:/ActiveMQ/bin
start "ActiveMQ" cmd /c "activemq start"

:: Démarrer l'application backend
echo Démarrage de l'application backend...
cd /d %~dp0release/c#
start "MapProject" cmd /c "MapProject.exe"

:: Indiquer que tout est en cours d'exécution
echo Tout est prêt. ActiveMQ, le backend et l'interface utilisateur sont en cours d'exécution.
pause
