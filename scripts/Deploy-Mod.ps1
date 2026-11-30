<#
.SYNOPSIS
    Deploys the built ShadowsAccess mod to the game's Mods folder.

.DESCRIPTION
    Copies the built ShadowsAccess.dll into the MelonLoader Mods folder of the game.
    Run Build-Mod.ps1 first. Screen-reader-friendly, plain-text output.

.PARAMETER Configuration
    Which build to deploy: Release (default) or Debug.

.PARAMETER GameDir
    Game install folder. Defaults to the Steam path for Shadows of New York.

.EXAMPLE
    .\scripts\Deploy-Mod.ps1
.EXAMPLE
    .\scripts\Deploy-Mod.ps1 -Configuration Debug
#>

param(
    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release",

    [string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\Vampire The Masquerade - Shadows of New York"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$dll = Join-Path $repoRoot "bin\$Configuration\net472\ShadowsAccess.dll"

if (-not (Test-Path $dll)) {
    Write-Host "ERROR: Built DLL not found at $dll. Run Build-Mod.ps1 first."
    exit 1
}

$modsDir = Join-Path $GameDir "Mods"
if (-not (Test-Path $modsDir)) {
    Write-Host "ERROR: Mods folder not found at $modsDir. Is MelonLoader installed?"
    exit 1
}

Copy-Item -Path $dll -Destination $modsDir -Force
Write-Host "DEPLOYED: ShadowsAccess.dll -> $modsDir"
