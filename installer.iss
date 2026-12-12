[Setup]
AppName=Service Desk
AppVersion=1.0
AppPublisher=Берека Віктор Миколайович
DefaultDirName={autopf}\ServiceDesk
DefaultGroupName=Service Desk
OutputDir=Output
OutputBaseFilename=ServiceDesk_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\ServiceDesk.exe
PrivilegesRequired=admin

[Languages]
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "ServiceDesk\bin\Release\net9.0-windows\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "ServiceDesk\database.sql"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Service Desk"; Filename: "{app}\ServiceDesk.exe"
Name: "{autodesktop}\Service Desk"; Filename: "{app}\ServiceDesk.exe"; Tasks: desktopicon
Name: "{group}\{cm:UninstallProgram,Service Desk}"; Filename: "{uninstallexe}"