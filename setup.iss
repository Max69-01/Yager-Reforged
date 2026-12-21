[Setup]
AppId=YagerReforgedLauncher
AppName=Yager Reforged
AppVersion={#ReleaseVersion}
DefaultDirName={autopf}\Yager Reforged
PrivilegesRequired=admin
UsePreviousAppDir=no
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
OutputDir=dist
OutputBaseFilename=Yager-Reforged-{#ReleaseVersion}-Setup
WizardStyle=modern
UninstallDisplayIcon={app}\Yager-Reforged.exe
[Files]
Source: "build\Yager-Reforged.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "HUD.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "TEST.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "Prepare.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "Set-Resolution.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{commonprograms}\Yager Reforged"; Filename: "{app}\Yager-Reforged.exe"
