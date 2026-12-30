param(
    [Parameter(Mandatory)][ValidatePattern('^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$', Options='None')]
    [string]$Tag
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location "$PSScriptRoot/.."
$version = $Tag.Substring(1)
$work = Join-Path $PWD "obj/release-$([guid]::NewGuid())"
$release = Join-Path $work 'release'
New-Item -ItemType Directory -Path $release | Out-Null

dotnet build VoxInk.slnx -c Release "-p:Version=$version"
dotnet run --project tests/VoxInk.Tests -c Release --no-build

$portable = "$work/portable"
$lean = "$work/lean"
dotnet publish src/VoxInk -c Release --no-build "-p:Version=$version" -o $portable
# Separate WinUI intermediates so neither build can reuse the other's bootstrap code.
dotnet publish src/VoxInk -c Release "-p:Version=$version" --artifacts-path "$work/build" `
    --no-self-contained -p:WindowsAppSDKSelfContained=false -o $lean
foreach ($out in $portable, $lean) {
    foreach ($dll in 'DirectML.dll','onnxruntime.dll') {
        if ((Test-Path "$out/$dll") -or (Select-String -Path "$out/VoxInk.deps.json" -SimpleMatch "/$dll`"" -Quiet)) {
            throw "Unexpected Windows ML dependency in $out -- $dll"
        }
    }
    Copy-Item LICENSE $out
    $exe = Get-Item "$out/VoxInk.exe"
    if ($exe.VersionInfo.ProductVersion.Split('+')[0] -ne $version) { throw 'Incorrect product version' }
    foreach ($file in 'VoxInk.dll','VoxInk.pri','VoxInk.ico','VoxInk.runtimeconfig.json','App.xbf','Views/MainWindow.xbf','Views/SettingsView.xbf','zh-Hans/VoxInk.resources.dll') {
        if (!(Test-Path "$out/$file")) { throw "Missing $out/$file" }
    }
}
foreach ($file in 'coreclr.dll','Microsoft.ui.xaml.dll') {
    if (!(Test-Path "$portable/$file") -or (Test-Path "$lean/$file")) { throw "Unexpected runtime layout for $file" }
}
if (!(Test-Path "$lean/Microsoft.WindowsAppRuntime.Bootstrap.dll")) { throw 'Missing Windows App SDK bootstrapper' }

$zip = "VoxInk-$Tag-win-x64.zip"
$setup = "VoxInk-$Tag-Setup-x64.exe"
tar.exe -a -cf "$release/$zip" --exclude=*.pdb -C $portable .

# Use a verified portable compiler without changing the runner's installed tools.
$compiler = "$work/innosetup.exe"
Invoke-WebRequest https://github.com/jrsoftware/issrc/releases/download/is-6_7_3/innosetup-6.7.3.exe -OutFile $compiler
if ((Get-FileHash $compiler).Hash -ne '9c73c3bae7ed48d44112a0f48e66742c00090bdb5bef71d9d3c056c66e97b732') {
    throw 'Inno Setup SHA-256 mismatch'
}
$inno = "$work\inno"
$process = Start-Process $compiler -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /PORTABLE=1 /CURRENTUSER /DIR=`"$inno`"" -Wait -PassThru -WindowStyle Hidden
if ($process.ExitCode -ne 0) { throw "Inno Setup extraction failed: $($process.ExitCode)" }
& "$inno/ISCC.exe" /Q "/DAppVersion=$version" "/DPublishDir=$lean" "/O$release" packaging/VoxInk.iss

foreach ($file in $zip, $setup) {
    $hash = (Get-FileHash "$release/$file" -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $file" | Set-Content "$release/$file.sha256" -Encoding ascii
}
Write-Host "Release files: $release"
if ($env:GITHUB_OUTPUT) { "release=$release" >> $env:GITHUB_OUTPUT }
