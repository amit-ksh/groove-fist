param([string]$Godot = $env:GODOT_BIN)
# Runs every tests/Godot/*Test.tscn headless. Set GODOT_BIN or pass -Godot with the Godot 4.3 .NET console executable.
# Godot logs to stderr; 'Stop' would turn every log line into a terminating error in Windows PowerShell.
$ErrorActionPreference = 'Continue'
if (-not $Godot) { $Godot = 'C:\Godot_v4.3-stable_mono_win64\Godot_v4.3-stable_mono_win64_console.exe' }
Push-Location (Split-Path $PSScriptRoot)
try {
    dotnet build RoninRumble.csproj --nologo -v q
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $failed = 0
    # Every scene starts from an empty save and default settings of its own, never the player's files.
    $saveDir = Join-Path ([IO.Path]::GetTempPath()) 'ronin-rumble-tests'
    New-Item -ItemType Directory -Force $saveDir | Out-Null
    foreach ($scene in Get-ChildItem tests/Godot -Filter '*Test.tscn') {
        $save = Join-Path $saveDir "$($scene.BaseName).json"
        $settings = Join-Path $saveDir "$($scene.BaseName).settings.json"
        Remove-Item $save, $settings -ErrorAction SilentlyContinue
        $output = & $Godot --headless --path . --fixed-fps 60 "tests/Godot/$($scene.Name)" -- "save=$($save -replace '\\', '/')" "settings=$($settings -replace '\\', '/')" 2>&1 | ForEach-Object { "$_" } | Out-String
        # The dummy renderer's mesh_get_surface_count error is a known headless artifact (.junie/learnings.md).
        $errors = $output -split "`n" | Where-Object { $_ -match 'ERROR|SCRIPT ERROR' -and $_ -notmatch 'Parameter "m" is null' }
        if ($LASTEXITCODE -ne 0 -or $errors -or $output -notmatch 'PASS:') {
            $failed++
            Write-Host "FAIL $($scene.BaseName)" -ForegroundColor Red
            Write-Host $output
        } else {
            Write-Host "PASS $($scene.BaseName)" -ForegroundColor Green
        }
    }
    exit $failed
} finally {
    Pop-Location
}
