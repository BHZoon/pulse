[Setup]
AppId=PulseCodexMonitor
AppName=Pulse
AppVersion=1.2.0
DefaultDirName={autopf}\Pulse
PrivilegesRequired=admin
ArchitecturesInstallIn64BitMode=x64compatible arm64
UsePreviousAppDir=no
DisableDirPage=yes
MinVersion=10.0
SetupIconFile=Pulse.ico
UninstallDisplayIcon={app}\Pulse.exe
OutputDir=..\dist
OutputBaseFilename=Pulse-Setup-1.2.0-ProgramFiles
WizardStyle=modern
DisableWelcomePage=no
DisableProgramGroupPage=yes
CloseApplications=yes
[Messages]
WelcomeLabel2=Monitor Codex usage and active agents on this PC.%n%nPulse uses your own Codex account. Open the desktop app with Codex or install the Codex CLI before signing in. Pulse installs in Program Files. Each Windows user keeps their own Codex settings.
[Tasks]
Name: desktop; Description: "Create a desktop shortcut"; Flags: unchecked
[Files]
Source: "Pulse.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "Guide.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "Pulse.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "*.cs"; DestDir: "{app}\Source"; Flags: ignoreversion
Source: "Pulse.iss"; DestDir: "{app}\Source"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Pulse Monitor"; Filename: "{app}\Pulse.exe"
Name: "{userdesktop}\Pulse Monitor"; Filename: "{app}\Pulse.exe"; Tasks: desktop
[Run]
Filename: "{app}\Pulse.exe"; Description: "Open Pulse"; Flags: postinstall nowait skipifsilent
Filename: "{app}\Guide.txt"; Description: "Read the sign-in guide"; Flags: postinstall shellexec unchecked skipifsilent
