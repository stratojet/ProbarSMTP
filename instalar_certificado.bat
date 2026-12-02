@echo off
rem Hace que este PC confie en los programas firmados por "BENISOL S.L. (herramientas internas)".
rem Ejecutar con clic derecho > "Ejecutar como administrador". Necesita BENISOL_firma.cer en la misma carpeta.
cd /d "%~dp0"
net session >nul 2>&1
if errorlevel 1 (
  echo Este instalador necesita permisos de administrador.
  echo Haga clic derecho sobre el archivo y elija "Ejecutar como administrador".
  pause
  exit /b 1
)
certutil -f -addstore Root BENISOL_firma.cer
certutil -f -addstore TrustedPublisher BENISOL_firma.cer
echo.
echo Listo: este PC confia ahora en los programas firmados por BENISOL S.L.
pause
