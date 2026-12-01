@echo off
setlocal
cd /d "%~dp0"

echo ================================================
echo   CENTRAL DE OS - PUBLICACAO WINDOWS x64
echo ================================================
echo.

dotnet --version >nul 2>&1
if errorlevel 1 (
  echo ERRO: .NET 8 SDK nao encontrado.
  echo Instale o .NET 8 SDK e execute este arquivo novamente.
  pause
  exit /b 1
)

if exist "publish\win-x64" rmdir /s /q "publish\win-x64"

dotnet restore
if errorlevel 1 goto :error

dotnet publish SistemaOS.csproj -c Release -r win-x64 --self-contained true -o "publish\win-x64" ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:PublishTrimmed=false ^
  -p:DebugType=None ^
  -p:DebugSymbols=false
if errorlevel 1 goto :error

echo.
echo PUBLICADO COM SUCESSO:
echo %cd%\publish\win-x64\SistemaOS.exe
echo.
start "" "%cd%\publish\win-x64"
pause
exit /b 0

:error
echo.
echo Ocorreu um erro durante a publicacao.
pause
exit /b 1
