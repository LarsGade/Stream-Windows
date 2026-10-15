#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\dist\win-x64"
#endif

[Setup]
AppId={{D5B17D67-5D8D-4E1B-95CB-3E05E7F62431}
AppName=Stream
AppVersion={#AppVersion}
AppPublisher=Lars Gade
DefaultDirName={autopf}\Stream
DefaultGroupName=Stream
DisableProgramGroupPage=no
OutputDir=..\dist\installer
OutputBaseFilename=Stream-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern dark
WizardImageBackColor=#101827
WizardSmallImageBackColor=#101827
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\Stream.exe
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "danish"; MessagesFile: "compiler:Languages\Danish.isl"

[Tasks]
Name: "startmenu"; Description: "Opret genvej i Startmenuen"; Flags: checkedonce
Name: "desktopicon"; Description: "Opret genvej på skrivebordet"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Stream"; Filename: "{app}\Stream.exe"; Tasks: startmenu
Name: "{autodesktop}\Stream"; Filename: "{app}\Stream.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Stream.exe"; Description: "Start Stream"; Flags: nowait postinstall skipifsilent
