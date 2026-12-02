@echo off
rem Genera ProbarSMTP.exe con el compilador de C# incluido en Windows (.NET Framework 4) y lo firma.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize /target:winexe /win32icon:icono.ico /out:ProbarSMTP.exe ProbarSMTP.cs Ventana.cs
if errorlevel 1 (echo. & echo ERROR al compilar & pause & exit /b 1)
echo ProbarSMTP.exe generado.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0firmar.ps1"
