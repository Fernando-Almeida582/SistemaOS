#define MyAppName "Central de OS"
#define MyAppVersion "1.0.5"
#define MyAppPublisher "FHCAlmeida"
#define MyAppExeName "SistemaOS.exe"

[Setup]
AppId={{8B2C98AE-EC37-438F-A355-E5368281A001}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}

DefaultDirName={autopf}\SistemaOS
DefaultGroupName=Central de OS

OutputDir=installer
OutputBaseFilename=Central-de-OS_Setup_{#MyAppVersion}

Compression=lzma
SolidCompression=yes

PrivilegesRequired=admin

SetupIconFile=Assets\sistema_os_documento_engrenagem.ico

UninstallDisplayIcon={app}\SistemaOS.exe

WizardStyle=modern

[Languages]
Name: "brazilianportuguese"; \
MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; \
Description: "Criar atalho na Área de Trabalho"; \
GroupDescription: "Atalhos:"; \
Flags: unchecked

[Files]
Source: "publish\win-x64\*"; \
DestDir: "{app}"; \
Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]

Name: "{group}\Central de OS"; \
Filename: "{app}\SistemaOS.exe"

Name: "{autodesktop}\Central de OS"; \
Filename: "{app}\SistemaOS.exe"; \
Tasks: desktopicon

[Run]
Filename: "{app}\SistemaOS.exe"; \
Description: "Abrir Central de OS"; \
Flags: nowait postinstall skipifsilent
