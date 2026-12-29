; Script Inno Setup pour Parc Auto Manager
; À compiler avec Inno Setup 6 sur Windows

#define MyAppName "Parc Auto Manager"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Parc Auto Manager"
#define MyAppExeName "ParcAutoManager.Web.exe"

[Setup]
AppId={{A1B2C3D4-E5F6-7890-ABCD-EF1234567890}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputDir=..\output
OutputBaseFilename=ParcAutoManager-Setup
SetupIconFile=
Compression=lzma
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer une icône sur le bureau"; GroupDescription: "Icônes supplémentaires:"
Name: "firewall"; Description: "Créer une règle de pare-feu pour le port 8090"; GroupDescription: "Réseau:"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Dirs]
Name: "C:\ProgramData\ParcAutoManager"; Flags: uninsneveruninstall
Name: "C:\ProgramData\ParcAutoManager\photos"
Name: "C:\ProgramData\ParcAutoManager\backups"

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Name: "install_service"; Filename: "{app}\install-service.bat"; Flags: runhidden waituntilidle
Name: "start_app"; Filename: "{app}\ParcAutoManager.Web.exe"; Parameters: "--port 8090"; Flags: nowait skipifsilent; Description: "Lancer {#MyAppName}"; Flags: postinstall

[UninstallRun]
Name: "remove_service"; Filename: "{app}\remove-service.bat"; Flags: runhidden

[Code]
var
  PortPage: TInputQueryWizardPage;

function InitializeSetup: Boolean;
begin
  Result := True;
end;

procedure InitializeWizard;
begin
  PortPage := CreateInputQueryPage('Port de écoute',
    'Choisissez le port TCP sur lequel l''application sera accessible.',
    'Le port par défaut est 8090. Vérifiez qu''il est libre.',
    False, True);
  PortPage.Add('Port TCP:', False);
  PortPage.Values[0] := '8090';
end;

function NextButtonClick(CurPage: Integer): Boolean;
var
  Port: Integer;
begin
  Result := True;
  if CurPage = PortPage.ID then
  begin
    if not TryStrToInt(PortPage.Values[0], Port) then
    begin
      MsgBox('Le port doit être un nombre valide.', mbError, MB_OK);
      Result := False;
    end
    else if Port < 1024 or Port > 65535 then
    begin
      MsgBox('Le port doit être entre 1024 et 65535.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Port: String;
begin
  if CurStep = ssPostInstall then
  begin
    Port := PortPage.Values[0];
    // Écrire la configuration du port
    SaveStringToFile(ExpandConstant('{app}\appsettings.json'),
      '{"DataDirectory":"C:\\ProgramData\\ParcAutoManager","Urls":"http://*:' + Port + '"}', False);
  end;
end;
