[Setup]
AppId=VoxInk
AppName=VoxInk
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\VoxInk
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.26100
OutputBaseFilename=VoxInk-v{#AppVersion}-Setup-x64
SetupIconFile=..\src\VoxInk\Assets\VoxInk.ico
UninstallDisplayIcon={app}\VoxInk.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{userprograms}\VoxInk"; Filename: "{app}\VoxInk.exe"

[Run]
Filename: "{app}\VoxInk.exe"; Description: "Launch VoxInk"; Flags: nowait postinstall skipifsilent

[Messages]
ReadyLabel1=Setup will install VoxInk. If needed, it will use WinGet to download and install .NET 10 and Windows App Runtime 2 from Microsoft. Windows may request administrator approval.

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Command: String;
begin
  if (Step = usUninstall) and RegQueryStringValue(HKCU, RunKey, 'VoxInk', Command) and
      (CompareText(Command, ExpandConstant('"{app}\VoxInk.exe"')) = 0) then
    RegDeleteValue(HKCU, RunKey, 'VoxInk');
end;

function Installed(CheckCommand: String): Boolean;
var
  Code: Integer;
begin
  Result := Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -Command "if (' + CheckCommand + ') { exit 0 }; exit 1"',
    '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0);
end;

function EnsureRuntime(Id, CheckCommand: String): String;
var
  Code: Integer;
  Winget: String;
begin
  Result := '';
  if Installed(CheckCommand) then exit;
  Winget := ExpandConstant('{localappdata}\Microsoft\WindowsApps\winget.exe');
  WizardForm.PreparingLabel.Caption := 'Installing ' + Id + '...';
  if not Exec(Winget, 'install --id ' + Id + ' --exact --source winget --architecture x64 ' +
      '--silent --disable-interactivity --accept-source-agreements --accept-package-agreements',
      '', SW_HIDE, ewWaitUntilTerminated, Code) then
  begin
    Result := 'Cannot start WinGet. Install or update App Installer, or use the portable ZIP.';
    exit;
  end;
  if not Installed(CheckCommand) then
    Result := Format('Could not verify %s (WinGet code %d). Check your connection and permissions, install the runtime manually and retry, or use the portable ZIP.', [Id, Code]);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := EnsureRuntime('Microsoft.DotNet.Runtime.10',
    '(& (Join-Path $env:ProgramFiles ''dotnet\dotnet.exe'') --list-runtimes) -match ''^Microsoft\.NETCore\.App 10\.0\.\d+ ''');
  if Result = '' then
    Result := EnsureRuntime('Microsoft.WindowsAppRuntime.2',
      'Get-AppxPackage -Name Microsoft.WindowsAppRuntime.2 | Where-Object { $_.Architecture -eq ''X64'' -and [version]$_.Version -ge [version]''2.4.0.0'' -and $_.PublisherId -eq ''8wekyb3d8bbwe'' }');
end;
