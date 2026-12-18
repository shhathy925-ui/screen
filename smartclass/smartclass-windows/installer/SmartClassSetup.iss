; SMARTCLASS Windows Smartboard — Production Inno Setup 6 Installer Script
; Produces: SMARTCLASS_Setup.exe (Self-Contained 64-bit Windows 10 & Windows 11)
; Zero external dependencies (.NET 8 Runtime, WPF, SQLite, PDFium, QRCoder all bundled)

#define MyAppName "SMARTCLASS"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "SMARTCLASS Education Systems"
#define MyAppExeName "SMARTCLASS.exe"
#define PublishDir "..\publish\win-x64"

[Setup]
AppId={{8D4F6A2B-7E91-4B8F-9C3A-5A1F8E224C10}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=SMARTCLASS_Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
; Windows 10 (1809+) and Windows 11 64-bit only
MinVersion=10.0.17763
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
ShowLanguageDialog=yes

[Languages]
Name: "arabic"; MessagesFile: "Languages\Arabic.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
english.CreateDesktopIcon=Create a desktop shortcut
english.ConfigureFirewallTask=Configure Windows Firewall for offline local classroom network (Recommended)
english.LaunchSmartClass=Launch SMARTCLASS now
english.UninstallSmartClass=Uninstall SMARTCLASS

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkablealone
Name: "firewall"; Description: "{cm:ConfigureFirewallTask}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Bundle entire self-contained 64-bit .NET 8 + WPF + SQLite + PDFium output
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Bundle offline network setup & cleanup scripts
Source: "configure-firewall.ps1"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "uninstall-firewall.ps1"; DestDir: "{app}\scripts"; Flags: ignoreversion

[Icons]
; Start Menu shortcut
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\{cm:UninstallSmartClass}"; Filename: "{uninstallexe}"
; Desktop shortcut (created automatically when desktopicon task is selected — checked by default)
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
; Configure local offline LAN/Hotspot URLACL and Firewall rules silently during installation
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\scripts\configure-firewall.ps1"""; Tasks: firewall; Flags: runhidden waituntilterminated
; Option to launch SMARTCLASS immediately after installation completes
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchSmartClass}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Cleanly remove SMARTCLASS local firewall and URLACL entries on uninstall
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\scripts\uninstall-firewall.ps1"""; RunOnceId: "SmartClassFirewallCleanup"; Flags: runhidden waituntilterminated
