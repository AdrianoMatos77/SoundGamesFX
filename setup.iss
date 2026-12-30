[Setup]
AppName=Sound Games FX
AppVersion=1.0
AppPublisher=Adriano Matos
DisableDirPage=yes
InfoBeforeFile=creditos.txt
CloseApplications=force
MinVersion=10.0
SetupIconFile=app.ico
UninstallDisplayIcon={app}\SoundGamesFX.exe
DefaultDirName={autopf}\Sound Games FX
DefaultGroupName=Sound Games FX
OutputDir=instalador
OutputBaseFilename=SoundGamesFX_setup
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os

[InstallDelete]
Type: filesandordirs; Name: "{app}\driver"

[Dirs]
Name: "{app}\APO"; Attribs: hidden

[Files]
Source: "deps\EqualizerAPO-src-1.4.2.zip"; DestDir: "{app}\APO\fonte"; Flags: ignoreversion
Source: "deps\EqualizerAPO-x64-1.4.2.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall; Check: NeedApo
Source: "deps\EqualizerAPO-licenca.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Sound Games FX"; Filename: "{app}\SoundGamesFX.exe"
Name: "{autodesktop}\Sound Games FX"; Filename: "{app}\SoundGamesFX.exe"

[Registry]
; inicia com o Windows ja depois do primeiro reinicio
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "SoundGamesFX"; ValueData: """{app}\SoundGamesFX.exe"" --autostart"; Check: FirstInstall
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "SoundGamesFX"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{tmp}\EqualizerAPO-x64-1.4.2.exe"; Parameters: "/S"; StatusMsg: "Instalando o componente de audio..."; Flags: waituntilterminated; Check: NeedApo; BeforeInstall: PrepararApo; AfterInstall: OcultarApo
Filename: "{app}\SoundGamesFX.exe"; Description: "Abrir o Sound Games FX"; Flags: postinstall nowait skipifsilent runasoriginaluser
; reabre o programa depois de uma atualizacao automatica
Filename: "{app}\SoundGamesFX.exe"; Flags: nowait runasoriginaluser; Check: WizardSilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/f /im SoundGamesFX.exe"; Flags: runhidden; RunOnceId: "FecharApp"

[Code]
const
  ApoChave = 'SOFTWARE\EqualizerAPO';
  ApoDesinstalar = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\EqualizerAPO';

var
  ApoFaltava: Boolean;

// o desinstalador do APO deixa valores no registro, por isso confere o arquivo
function ApoInstalado(): Boolean;
var
  Pasta: String;
begin
  Result := RegQueryStringValue(HKLM64, ApoChave, 'InstallPath', Pasta) and FileExists(Pasta + '\EqualizerAPO.dll');
end;

function InitializeSetup(): Boolean;
begin
  ApoFaltava := not ApoInstalado();
  Result := True;
end;

function NeedApo(): Boolean;
begin
  Result := ApoFaltava;
end;

function FirstInstall(): Boolean;
begin
  Result := not FileExists(ExpandConstant('{userappdata}\SoundGamesFX\config2.json'));
end;

function NeedRestart(): Boolean;
begin
  Result := ApoFaltava and ApoInstalado();
end;

// o instalador do APO le a pasta de destino do registro (ignora o parametro /D)
procedure PrepararApo();
begin
  RegWriteStringValue(HKLM64, ApoChave, 'InstallPath', ExpandConstant('{app}\APO'));
  RegDeleteValue(HKLM64, ApoChave, 'ConfigPath');
end;

// tira atalhos, atualizador e a entrada em Aplicativos instalados
procedure OcultarApo();
var
  Nome: String;
  Codigo: Integer;
begin
  if not ApoInstalado() then
  begin
    MsgBox('O componente de audio nao foi instalado. Rode o instalador novamente.', mbError, MB_OK);
    exit;
  end;
  Exec(ExpandConstant('{app}\APO\UpdateChecker.exe'), '-u', ExpandConstant('{app}\APO'), SW_HIDE, ewWaitUntilTerminated, Codigo);
  if RegQueryStringValue(HKLM64, ApoChave, 'Start Menu Folder', Nome) and (Nome <> '') then
  begin
    DelTree(ExpandConstant('{userprograms}\') + Nome, True, True, True);
    DelTree(ExpandConstant('{commonprograms}\') + Nome, True, True, True);
  end;
  RegWriteDWordValue(HKLM64, ApoDesinstalar, 'SystemComponent', 1);
end;

var
  RemoveuApo: Boolean;

// ao desinstalar, remove tambem o Equalizer APO
procedure RemoverApo();
var
  Pasta: String;
  Codigo: Integer;
begin
  if not RegQueryStringValue(HKLM64, 'SOFTWARE\EqualizerAPO', 'InstallPath', Pasta) then
    exit;
  // _?= faz o desinstalador esperar terminar; precisa ser o ultimo parametro, sem aspas
  if Exec(Pasta + '\Uninstall.exe', '/S _?=' + Pasta, '', SW_HIDE, ewWaitUntilTerminated, Codigo) then
  begin
    RemoveuApo := True;
    DelTree(Pasta + '\config', True, True, True);
    DeleteFile(Pasta + '\Uninstall.exe');
    DelTree(Pasta + '\*.reg', False, True, False);
    RegDeleteValue(HKLM64, ApoChave, 'InstallPath');
    RegDeleteValue(HKLM64, ApoChave, 'ConfigPath');
    RemoveDir(Pasta);
  end
  else
  begin
    if RegQueryStringValue(HKLM64, ApoChave, 'ConfigPath', Pasta) then
      DeleteFile(Pasta + '\soundgamesfx.txt');
    MsgBox('Nao foi possivel remover o Equalizer APO. Execute o Uninstall.exe da pasta do Equalizer APO.', mbError, MB_OK);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    RemoverApo();
end;

function UninstallNeedRestart(): Boolean;
begin
  Result := RemoveuApo;
end;
