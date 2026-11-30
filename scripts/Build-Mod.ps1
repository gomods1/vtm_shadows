<#
.SYNOPSIS
    Builds the ShadowsAccess mod.

.DESCRIPTION
    Runs `dotnet build` on ShadowsAccess.csproj in the given configuration and
    reports the produced DLL path. Screen-reader-friendly, plain-text output.
    Does NOT copy to the game — use Deploy-Mod.ps1 for that.

.PARAMETER Configuration
    Build configuration: Release (default) or Debug.

.EXAMPLE
    .\scripts\Build-Mod.ps1
.EXAMPLE
    .\scripts\Build-Mod.ps1 -Configuration Debug
#>

param(
    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

# Repo root = parent of this script's folder.
$repoRoot = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $repoRoot "ShadowsAccess.csproj"

if (-not (Test-Path $csproj)) {
    Write-Host "ERROR: ShadowsAccess.csproj not found at $csproj"
    exit 1
}

Write-Host "Building ShadowsAccess ($Configuration)..."
dotnet build $csproj -c $Configuration --nologo

if ($LASTEXITCODE -ne 0) {
    Write-Host "BUILD FAILED (exit $LASTEXITCODE)."
    exit $LASTEXITCODE
}

$dll = Join-Path $repoRoot "bin\$Configuration\net472\ShadowsAccess.dll"
if (Test-Path $dll) {
    Write-Host "BUILD OK. Output: $dll"
} else {
    Write-Host "BUILD reported success but DLL not found at $dll"
    exit 1
}
