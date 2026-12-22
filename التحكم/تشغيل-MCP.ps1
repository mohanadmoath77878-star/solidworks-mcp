param(
    [ValidateSet("Check", "Build", "Verify", "OpenFolder")]
    [string]$Action = "Check"
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$PathFile = Join-Path $RepoRoot 'MCP\مسار المشروع.txt'

if (-not (Test-Path -LiteralPath $PathFile)) { throw "Missing path file: $PathFile" }
$line = Get-Content -LiteralPath $PathFile | Where-Object { $_ -match '^PROJECT_PATH=' } | Select-Object -First 1
if (-not $line) { throw 'PROJECT_PATH entry was not found.' }
$ProjectPath = ($line -replace '^PROJECT_PATH=', '').Trim()
if ([string]::IsNullOrWhiteSpace($ProjectPath) -or $ProjectPath -match 'YOUR_USER|PATH_TO_PROJECT') { throw 'Edit MCP\مسار المشروع.txt and set a real PROJECT_PATH first.' }
if (-not (Test-Path -LiteralPath $ProjectPath -PathType Container)) { throw "Project folder does not exist: $ProjectPath" }

switch ($Action) {
    'Check' {
        Write-Host "Project: $ProjectPath"
        foreach ($name in @('Program.cs', 'build.ps1', 'verify_live.ps1')) {
            $p = Join-Path $ProjectPath $name
            Write-Host (('{0}: {1}' -f $name, (Test-Path -LiteralPath $p)))
        }
        $exe = Get-ChildItem -LiteralPath $ProjectPath -Filter 'SolidWorksMcp.exe' -File -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($exe) { Write-Host "EXE: $($exe.FullName)" } else { Write-Host 'EXE: not found' }
    }
    'Build' {
        $script = Join-Path $ProjectPath 'build.ps1'
        if (-not (Test-Path -LiteralPath $script -PathType Leaf)) { throw 'build.ps1 not found. This repository is an extension package, not the complete server project.' }
        Push-Location $ProjectPath
        try { & $script; if (-not $?) { throw 'Build script reported failure.' } } finally { Pop-Location }
    }
    'Verify' {
        $script = Join-Path $ProjectPath 'verify_live.ps1'
        if (-not (Test-Path -LiteralPath $script -PathType Leaf)) { throw 'verify_live.ps1 not found in the original server project.' }
        Push-Location $ProjectPath
        try { & $script; if (-not $?) { throw 'Verification script reported failure.' } } finally { Pop-Location }
    }
    'OpenFolder' { Start-Process explorer.exe -ArgumentList @($ProjectPath) }
}