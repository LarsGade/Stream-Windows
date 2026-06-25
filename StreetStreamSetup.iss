#define AppName "StreetStream"
#define AppVersion "1.0.0"
#define Publisher "Lars Gade"
#define SourceDir "dist\\win-x64"
#define WizardImage "dist\\installer-assets\\opstart-installer.bmp"

[Setup]
AppId={{8F2483FA-8D8A-48C0-9C9C-55B6F6C1F5D4}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#Publisher}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=no
OutputDir=dist\setup
OutputBaseFilename=StreetStream-Setup
#ifexist "ikon.ico"
SetupIconFile=ikon.ico
#endif
WizardImageFile={#WizardImage}
WizardSmallImageFile={#WizardImage}
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
UsePreviousAppDir=yes
UninstallDisplayIcon={app}\StreetStream.exe

[Languages]
Name: "danish"; MessagesFile: "compiler:Languages\Danish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startmenuicon"; Description: "Opret Startmenu-ikon"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce; Languages: danish
Name: "startmenuicon"; Description: "Create Start Menu icon"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce; Languages: english

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\StreetStream.exe"; WorkingDir: "{app}"; Tasks: desktopicon
Name: "{group}\{#AppName}"; Filename: "{app}\StreetStream.exe"; WorkingDir: "{app}"; Tasks: startmenuicon

[Run]
Filename: "{app}\StreetStream.exe"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
