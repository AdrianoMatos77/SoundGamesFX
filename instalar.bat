@echo off
echo Instalando o SDK do .NET 10...
winget install --id Microsoft.DotNet.SDK.10 -e --accept-package-agreements --accept-source-agreements
echo Instalando o Inno Setup 6...
winget install --id JRSoftware.InnoSetup -e --accept-package-agreements --accept-source-agreements
echo Feche esta janela e depois execute compilar.bat
pause
