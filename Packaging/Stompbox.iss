; Stompbox's Windows installer (Inno Setup 6), built by the Package workflow, which passes:
;   AppVersion  the version (<Version> in StompboxUI/Directory.Build.props)
;   SourceDir   the assembled folder: the application in Stompbox\, the remote in StompboxRemote\, the plugin's bundles
;               in clap\ and vst3\
;   OutputDir   where the installer goes

#ifndef AppVersion
  #error AppVersion isn't defined: pass /DAppVersion=<version> (the Package workflow does).
#endif

[Setup]
AppId={{14D05C65-D3D0-4B59-9852-75D9E7FFCFBA}
AppName=Stompbox
AppVersion={#AppVersion}
AppPublisher=Mike Oliphant
AppPublisherURL=https://github.com/mikeoliphant/Stompbox
AppSupportURL=https://github.com/mikeoliphant/Stompbox/issues
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DefaultDirName={autopf}\Stompbox
DefaultGroupName=Stompbox
DisableProgramGroupPage=yes
; For everyone (needs administrator rights) or just the current user, as chosen.
PrivilegesRequiredOverridesAllowed=dialog
; The applications' icon
SetupIconFile=..\StompboxUI\StompboxImages\Icon.ico
UninstallDisplayIcon={app}\Stompbox\StompboxHost.exe
UninstallDisplayName=Stompbox
LicenseFile=..\LICENSE.md
Compression=lzma2
SolidCompression=yes
OutputDir={#OutputDir}
OutputBaseFilename=Stompbox-{#AppVersion}-setup
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "plugins"; Description: "The Stompbox plugin for DAWs (CLAP and VST3; needs the .NET 10 Desktop Runtime)"; GroupDescription: "Plugins:"

[Files]
Source: "{#SourceDir}\Stompbox\*"; DestDir: "{app}\Stompbox"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#SourceDir}\StompboxRemote\*"; DestDir: "{app}\StompboxRemote"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#SourceDir}\LICENSE.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion recursesubdirs createallsubdirs
; The plugin goes where DAWs look for it: Common Files\CLAP and Common Files\VST3, in Program Files for everyone, or
; in %LOCALAPPDATA%\Programs\Common for the current user ({autocf64} is whichever the installation is).
Source: "{#SourceDir}\clap\*"; DestDir: "{autocf64}\CLAP"; Flags: ignoreversion recursesubdirs createallsubdirs; Tasks: plugins
Source: "{#SourceDir}\vst3\*"; DestDir: "{autocf64}\VST3"; Flags: ignoreversion recursesubdirs createallsubdirs; Tasks: plugins

[Icons]
Name: "{group}\Stompbox"; Filename: "{app}\Stompbox\StompboxHost.exe"; WorkingDir: "{app}\Stompbox"
Name: "{group}\Stompbox Remote"; Filename: "{app}\StompboxRemote\StompboxRemote.exe"; WorkingDir: "{app}\StompboxRemote"
Name: "{group}\Uninstall Stompbox"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Stompbox"; Filename: "{app}\Stompbox\StompboxHost.exe"; WorkingDir: "{app}\Stompbox"; Tasks: desktopicon

[Run]
Filename: "{app}\Stompbox\StompboxHost.exe"; Description: "Start Stompbox"; Flags: postinstall nowait skipifsilent
