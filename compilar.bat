@echo off
cd /d "%~dp0"
dotnet publish SoundGamesFX.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
if errorlevel 1 goto erro
set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
  echo Inno Setup 6 nao encontrado. O programa esta na pasta publish.
  pause
  exit /b 1
)
"%ISCC%" setup.iss
if errorlevel 1 goto erro
echo Pronto: instalador\SoundGamesFX_setup.exe
pause
exit /b 0
:erro
echo Falhou. Copie a mensagem acima e envie para o Claude.
pause
exit /b 1
