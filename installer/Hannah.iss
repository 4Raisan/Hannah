#define MyAppName "Hannah"
#define MyAppVersion "1.2.0"
#define MyAppPublisher "Hannah"
#define MyAppExeName "Hannah.exe"

[Setup]
AppId={{B3D61A5F-6C4E-4287-9F1A-7C2E4108A912}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
#ifdef Mini
PrivilegesRequired=admin
MinVersion=10.0.19041
#else
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
#endif
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\Release
#ifdef Mini
OutputBaseFilename=Hannah-{#MyAppVersion}-Windows-x64-Setup-Mini
#else
OutputBaseFilename=Hannah-{#MyAppVersion}-Windows-x64-Setup
#endif
SetupIconFile=..\assets\Hannah.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
#ifdef Mini
Source: "Ensure-Dependencies.ps1"; Flags: dontcopy
Source: "..\obj\release-staging\mini\Hannah.exe"; DestDir: "{app}"; Flags: ignoreversion
#else
Source: "..\obj\release-staging\portable\Hannah.exe"; DestDir: "{app}"; Flags: ignoreversion
#endif

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

#ifdef Mini
#include "Mini.iss"
#endif
