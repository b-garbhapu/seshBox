; seshBox installer (per-user, no admin rights required)
; Build: ISCC.exe installer.iss   (run from the tools folder)
; Requires: a published exe at ..\bin\Release\net8.0-windows\win-x64\publish\SeshBox.exe
;           (dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true)

#define AppName "seshBox"
#define AppVersion "0.1.0"
#define AppExe "SeshBox.exe"
#define PublishDir "..\bin\Release\net8.0-windows\win-x64\publish"

[Setup]
AppId={{8C7A2E64-9B1F-4D5A-A3E8-5E60B1C2F7D4}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=bhara
DefaultDirName={localappdata}\Programs\{#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=seshBox-setup
SetupIconFile=..\Assets\seshbox.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Files]
Source: "{#PublishDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Run]
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Remove the install folder; user data (logins, settings) in %APPDATA%/%LOCALAPPDATA%\seshBox
; is intentionally left behind so a reinstall restores the user's setup.
Type: filesandordirs; Name: "{app}"
