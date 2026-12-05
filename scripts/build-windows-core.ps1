param([switch]$Run, [string]$DataDirectory, [switch]$ReplayM0, [switch]$VerifyM1, [string]$StandaloneOutput)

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
$previousTelemetryOptOut = $env:DOTNET_CLI_TELEMETRY_OPTOUT
$appArguments = @()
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
    Push-Location (Join-Path $root 'clients/windows/Notes')
    try {
        if ($StandaloneOutput) {
            dotnet build -c Debug -p:Platform=$platform -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true --self-contained -o $StandaloneOutput
        }
        elseif ($Run) { dotnet run -c Debug -p:Platform=$platform -p:WinAppRunDevTools=off -- @appArguments }
        else { dotnet build -p:Platform=$platform }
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
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $previousTelemetryOptOut
    Pop-Location
}
