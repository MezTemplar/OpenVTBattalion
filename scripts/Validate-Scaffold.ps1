[CmdletBinding()]
param(
    [string]$GodotPath = $env:GODOT4
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$game = Join-Path $root 'game'

if ([string]::IsNullOrWhiteSpace($GodotPath) -or -not (Test-Path -LiteralPath $GodotPath -PathType Leaf)) {
    throw 'Set GODOT4 to the Godot .NET console executable, or supply -GodotPath.'
}

& dotnet build (Join-Path $game 'OpenVTBattalion.csproj') --nologo
if ($LASTEXITCODE -ne 0) { throw 'C# build failed.' }

$importOutput = & $GodotPath --headless --editor --path $game --import --quit 2>&1
$importExit = $LASTEXITCODE
$importOutput | ForEach-Object { Write-Host $_ }
if ($importExit -ne 0 -or ($importOutput -match '(?i)(SCRIPT ERROR:|ERROR:)')) {
    throw 'Godot import failed; inspect the output above.'
}

$runOutput = & $GodotPath --headless --path $game --quit-after 5 2>&1
$runExit = $LASTEXITCODE
$runOutput | ForEach-Object { Write-Host $_ }
if ($runExit -ne 0 -or ($runOutput -match '(?i)(SCRIPT ERROR:|ERROR:)')) {
    throw 'Godot bootstrap failed; inspect the output above.'
}
if (-not ($runOutput -match 'OpenVTBattalion: bootstrap ready\.')) {
    throw 'The C# bootstrap marker was not emitted.'
}

Write-Host 'Scaffold validation passed. This is not a gameplay or multiplayer test.'
