param([switch]$Run, [string]$DataDirectory, [switch]$ReplayM0, [switch]$VerifyM1, [string]$StandaloneOutput,
    [switch]$NativeCanvas, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [string]$PackageOutput)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
# SQLCipher pulls openssl-src which needs a full Perl (MSYS perl bundled with Git
# misses core modules). Prepend the portable Strawberry Perl if present; see
# docs/technical-debt.md TD-015.
$portablePerl = Join-Path $env:LOCALAPPDATA 'NotesBuild/perl/perl/bin'
if (Test-Path $portablePerl) { $env:PATH = "$portablePerl;$env:PATH" }
# Nhận diện kiến trúc qua biến môi trường chuẩn Windows thay vì
# RuntimeInformation (thuộc tính này trả về null trên một số phiên PowerShell).
$architecture = switch ($env:PROCESSOR_ARCHITECTURE) {
    'AMD64' { 'x64' }
    'ARM64' { 'arm64' }
    'x86'   { 'x86' }
    default { throw "Unsupported Windows architecture $($env:PROCESSOR_ARCHITECTURE)" }
}
$triple = @{
    x64 = 'x86_64-pc-windows-msvc'
    arm64 = 'aarch64-pc-windows-msvc'
    x86 = 'i686-pc-windows-msvc'
}[$architecture]
if (!$triple) { throw "Unsupported Windows architecture $architecture" }
$platform = if ($architecture -eq 'arm64') { 'ARM64' } else { $architecture }
$previousDll = $env:M0CoreDll
$previousNativeDll = $env:NotesNativeCanvasDll
$previousTelemetryOptOut = $env:DOTNET_CLI_TELEMETRY_OPTOUT
$appArguments = @()
if ($NativeCanvas) {
    if ($architecture -ne 'x64') { throw 'The native editor preview requires an x64 build' }
    if (!$StandaloneOutput -and !$PackageOutput) { $StandaloneOutput = Join-Path $root 'target/windows-native-app' }
    if ($VerifyM1 -or $ReplayM0) { throw 'The native editor preview has its own acceptance mode' }
    $appArguments += '--native-library-canvas'
}
if ($PackageOutput) {
    if ($Run -or $StandaloneOutput) { throw 'PackageOutput is a separate build from Run and StandaloneOutput' }
    $PackageOutput = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($PackageOutput)
}
if ($StandaloneOutput) {
    if ($ReplayM0 -and !$Run) { throw 'ReplayM0 requires -Run with -StandaloneOutput' }
    $StandaloneOutput = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($StandaloneOutput)
}
if ($DataDirectory) {
    $absoluteDataDirectory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($DataDirectory)
    $appArguments += '--data-dir', $absoluteDataDirectory
}
if ($ReplayM0) { $appArguments += '--m0-replay' }
if ($VerifyM1) {
    if (!$Run -or !$DataDirectory -or $ReplayM0 -or (Test-Path -LiteralPath $absoluteDataDirectory)) {
        throw 'VerifyM1 requires -Run and -DataDirectory with a new directory'
    }
    $appArguments += '--verify-m1'
}

Push-Location $root
try {
    # The CLI can fail while looking up its telemetry device ID in restricted terminals.
    if (!$previousTelemetryOptOut) { $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1' }
    # The DLL must load on a clean Windows install before any VC runtime is installed.
    $staticCrt = "target.$triple.rustflags = ['-C', 'target-feature=+crt-static']"
    $previousPdbDirectory = $env:NOTES_OPENSSL_PDB_DIR
    try {
        $env:NOTES_OPENSSL_PDB_DIR = Join-Path $root "target/$triple/release/deps"
        cargo build --locked --release -p notes-ffi --lib --features c-editor --target $triple --target-dir target --config $staticCrt
        if ($LASTEXITCODE) { throw 'Rust build failed' }
    }
    finally { $env:NOTES_OPENSSL_PDB_DIR = $previousPdbDirectory }
    $env:M0CoreDll = Join-Path $root "target/$triple/release/notes_ffi.dll"
    if ($NativeCanvas) {
        $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
        $vsInstall = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
        if (!$vsInstall) { throw 'Install Visual Studio Build Tools with the C++ x64 tools and Windows SDK' }
        $vcvars = (Join-Path $vsInstall 'VC/Auxiliary/Build/vcvars64.bat').Replace('%', '%%')
        $source = (Join-Path $root 'clients/windows/Notes/Testing/NativeRichEditSelectionProbe.cpp').Replace('%', '%%')
        $nativeOutput = Join-Path $root "target/windows-native-bridge/$platform/$Configuration"
        New-Item -ItemType Directory -Force -Path $nativeOutput | Out-Null
        Push-Location $nativeOutput
        try {
            @"
@echo off
call "$vcvars"
if errorlevel 1 exit /b %errorlevel%
cl /nologo /LD /MT /DNOTES_EMBEDDED_PROBE /D_RICHEDIT_VER=0x0800 /EHsc /W4 /utf-8 /std:c++20 "$source" /Fe:NotesRichEditProbe.dll /link user32.lib oleaut32.lib ole32.lib comctl32.lib imm32.lib windowsapp.lib
exit /b %errorlevel%
"@ | Set-Content -Encoding oem build-native.cmd
            cmd.exe /d /c build-native.cmd
            if ($LASTEXITCODE) { throw 'Native Rich Edit bridge build failed' }
        }
        finally { Pop-Location }
        $env:NotesNativeCanvasDll = Join-Path $nativeOutput 'NotesRichEditProbe.dll'
    }
    Push-Location (Join-Path $root 'clients/windows/Notes')
    try {
        if ($StandaloneOutput) {
            dotnet build -c $Configuration -p:Platform=$platform -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true --self-contained -o $StandaloneOutput
        }
        elseif ($PackageOutput) {
            dotnet build -c $Configuration -p:Platform=$platform -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never "-p:AppxPackageDir=$PackageOutput/"
        }
        elseif ($Run) { dotnet run -c $Configuration -p:Platform=$platform -p:WinAppRunDevTools=off -- @appArguments }
        else { dotnet build -c $Configuration -p:Platform=$platform }
        if ($LASTEXITCODE) { throw 'WinUI build or launch failed' }

        if ($Run -and $StandaloneOutput) {
            $launch = @{
                FilePath = Join-Path $StandaloneOutput 'Notes.exe'
                WorkingDirectory = $StandaloneOutput
                Wait = $true
                PassThru = $true
            }
            if ($appArguments.Count) {
                # Start-Process joins arguments into one command line. Preserve paths with spaces.
                $launch.ArgumentList = @($appArguments | ForEach-Object { '"{0}"' -f ($_ -replace '(\\+)$', '$1$1') })
            }
            if ($VerifyM1) { $launch.WindowStyle = 'Hidden' }
            $process = Start-Process @launch
            if ($process.ExitCode) { throw "Notes.exe exited with code $($process.ExitCode)" }
        }
        if ($VerifyM1) {
            $report = Get-Content -Raw -LiteralPath (Join-Path $absoluteDataDirectory 'winui-acceptance.json') |
                ConvertFrom-Json
            $report.passed | ForEach-Object { Write-Output "PASS: $_" }
            if ($report.error) { throw $report.error }
        }
    }
    finally { Pop-Location }
}
finally {
    $env:M0CoreDll = $previousDll
    $env:NotesNativeCanvasDll = $previousNativeDll
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $previousTelemetryOptOut
    Pop-Location
}
