#ifndef MyAppName
  #define MyAppName "LumaShift"
#endif
#ifndef MyAppVersion
  #define MyAppVersion "0.0.0"
#endif
#ifndef MyAppVersionInfo
  #define MyAppVersionInfo "0.0.0.0"
#endif
#ifndef MyAppPublisher
  #define MyAppPublisher "Lawle Labs"
#endif
#ifndef MyAppDescription
  #define MyAppDescription "Fast system-wide display scene switching for gaming and visibility adjustments."
#endif
#ifndef MyAppExeName
  #define MyAppExeName "LumaShift.exe"
#endif
#ifndef MyInstallerIcon
  #define MyInstallerIcon "..\\Assets\\Installer.ico"
#endif
#ifndef MyAppSourceDir
  #define MyAppSourceDir "..\\release\\portable\\LumaShift-Portable"
#endif
#ifndef MyOutputDir
  #define MyOutputDir "..\\release\\installer"
#endif
#ifndef MyOutputBaseFilename
  #define MyOutputBaseFilename "LumaShift-Setup"
#endif

[Setup]
AppId={{7E4A8682-B50E-4B61-B769-408A5150604C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/
AppSupportURL=https://github.com/
AppUpdatesURL=https://github.com/
AppComments={#MyAppDescription}
DefaultDirName={autopf}\LumaShift
DefaultGroupName=LumaShift
DisableProgramGroupPage=yes
OutputDir={#MyOutputDir}
OutputBaseFilename={#MyOutputBaseFilename}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#MyAppName}
VersionInfoVersion={#MyAppVersionInfo}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppDescription}
VersionInfoProductName={#MyAppName}
SetupIconFile={#MyInstallerIcon}
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop icon"; GroupDescription: "Additional icons:"

[Files]
Source: "{#MyAppSourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\LumaShift"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\LumaShift"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch LumaShift"; Flags: nowait postinstall skipifsilent
