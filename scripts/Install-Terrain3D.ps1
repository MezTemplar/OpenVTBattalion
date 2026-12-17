[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$destination = Join-Path $root 'game\addons\terrain_3d'
$version = 'v1.1.0-stable'
$checksum = '51B78BC758F5759CBC8EAAAB14E5CF4E8661717E265FDD760F5ABF945F15B243'
$marker = Join-Path $destination '.openvt-release'
if (Test-Path -LiteralPath $destination) {
    if ((Test-Path -LiteralPath $marker) -and (Get-Content -LiteralPath $marker -Raw).Trim() -eq "$version $checksum") {
        Write-Host "Terrain3D $version is already installed."
        return
    }
    throw "An unrecognized Terrain3D installation exists at $destination. Move it aside before installing; it will not be overwritten."
}

$scratch = Join-Path ([System.IO.Path]::GetTempPath()) ("OpenVT-Terrain3D-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $archive = Join-Path $scratch 'terrain.zip'
    Invoke-WebRequest "https://github.com/TokisanGames/Terrain3D/releases/download/$version/Terrain3D_$version.zip" -OutFile $archive
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $checksum) {
        throw 'Terrain3D archive checksum mismatch; no addon was installed.'
    }
    $extracted = Join-Path $scratch 'extracted'
    Expand-Archive -LiteralPath $archive -DestinationPath $extracted
    $source = Join-Path $extracted 'addons\terrain_3d'
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    # Optional examples are not required by the editor plugin and have separate provenance.
    Get-ChildItem -LiteralPath $source | Where-Object { $_.Name -ne 'extras' } |
        Copy-Item -Destination $destination -Recurse
    Set-Content -LiteralPath $marker -Value "$version $checksum" -Encoding ASCII
    Write-Host "Installed Terrain3D $version with its C# bindings and LICENSE.txt. No demo or extras installed."
}
finally {
    Remove-Item -LiteralPath $scratch -Recurse -Force
}
