param([string]$App = "$PSScriptRoot/../target/windows-release/Notes.exe")

$ErrorActionPreference = 'Stop'
$appPath = (Resolve-Path -LiteralPath $App).Path
$data = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "Notes-$([guid]::NewGuid())")
$title = 'NoteAotCheck #aotcheck'
Write-Output "Test data: $data"

function Wait-ListItem($process, $selector, $pattern) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        if ($process.HasExited) { throw "Notes exited with code $($process.ExitCode)" }
        Start-Sleep -Milliseconds 300
        $tree = winapp ui inspect $selector -a $process.Id --depth 8 2>&1 | Out-String
        if (!$LASTEXITCODE -and $tree -match $pattern) { return }
    } while ($timer.Elapsed.TotalSeconds -lt 15)
    throw "Expected $pattern in $selector. Last tree: $tree"
}

foreach ($phase in 'create', 'reopen') {
    $appProcess = Start-Process -FilePath $appPath -ArgumentList "--data-dir `"$data`"" -PassThru
    try {
        if ($phase -eq 'create') {
            Wait-ListItem $appProcess NoteList 'NoteList List'
            winapp ui invoke NewNoteButton -a $appProcess.Id
            if ($LASTEXITCODE) { throw 'Cannot create note' }
            Wait-ListItem $appProcess NoteList 'Group "'
            winapp ui send-keys $title --verbatim --via post-message -a $appProcess.Id
            if ($LASTEXITCODE) { throw 'Cannot enter title' }
        }
        Wait-ListItem $appProcess NoteList "ListItem `"$title`""
        Wait-ListItem $appProcess TagList 'ListItem "#aotcheck \(1\)"'
        Wait-ListItem $appProcess Folders 'ListItem "'
        Write-Output "PASS $phase"
    }
    finally {
        if (!$appProcess.HasExited) {
            [void]$appProcess.CloseMainWindow()
            if (!$appProcess.WaitForExit(10000)) { throw 'Notes did not close' }
        }
    }
    if ($appProcess.ExitCode) { throw "Notes exited with code $($appProcess.ExitCode)" }
}
