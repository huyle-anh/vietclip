[Setup]
AppId=VietClip.ENVI
AppName=VietClip
AppVersion=1.0.0
DefaultDirName={localappdata}\Programs\VietClip
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=dist
OutputBaseFilename=VietClip-Setup-x64
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\VietClip.exe
WizardStyle=modern

[Files]
Source: "dist\VietClip\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{userprograms}\VietClip"; Filename: "{app}\VietClip.exe"

[Run]
Filename: "{app}\VietClip.exe"; Description: "VietClip"; Flags: nowait postinstall skipifsilent
