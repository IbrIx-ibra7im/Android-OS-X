<#
.SYNOPSIS
    Builds Android emulator.exe (native single-file WPF app) and optionally generates update.json.
#>
param(
    [string]$OutDir = "dist",
    [switch]$GenerateManifest,
    [string]$MinimumSupportedVersion = "1.0.0",
    [bool]$ForceUpdate = $true,
    [string]$Title = "",
    [string]$Description = "",
    [string[]]$ReleaseNotes = @()
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
if (-not [System.IO.Path]::IsPathRooted($OutDir)) {
    $OutDir = Join-Path $root $OutDir
}
$fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fx "csc.exe"
$version = (Get-Content (Join-Path $root "version.txt") -Raw).Trim()

if ($version -notmatch '^\d+\.\d+\.\d+$') {
    throw "version.txt must contain a semantic version in major.minor.patch format."
}

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

if (-not (Test-Path $OutDir)) {
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
}

$exePath = Join-Path $OutDir "Android emulator.exe"
$icoPath = Join-Path $root "assets\emulator-play.ico"
$logoPath = Join-Path $root "assets\ibrix-logo.png"
$generatedVersionSource = Join-Path $env:TEMP ("Android-emulator-5554-version-" + [guid]::NewGuid().ToString("N") + ".cs")
$assemblyVersion = "$version.0"
$versionSourceText = @"
using System.Reflection;

[assembly: AssemblyVersion("$assemblyVersion")]
[assembly: AssemblyFileVersion("$assemblyVersion")]

namespace AndroidOsX
{
    internal static class BuildVersion
    {
        internal const string CurrentVersion = "$version";
    }
}
"@
[System.IO.File]::WriteAllText($generatedVersionSource, $versionSourceText, (New-Object System.Text.UTF8Encoding($false)))

$sources = @(
    (Join-Path $root "src\AppTheme.cs"),
    (Join-Path $root "src\UpdateConfig.cs"),
    (Join-Path $root "src\UpdateModels.cs"),
    (Join-Path $root "src\UpdateService.cs"),
    (Join-Path $root "src\NotificationService.cs"),
    (Join-Path $root "src\UpdateDownloader.cs"),
    (Join-Path $root "src\UpdateDialog.cs"),
    (Join-Path $root "src\UpdateScreen.cs"),
    (Join-Path $root "src\ControlPanels.cs"),
    (Join-Path $root "src\Program.cs"),
    $generatedVersionSource
)

$refs = @(
    "/r:$fx\WPF\PresentationFramework.dll",
    "/r:$fx\WPF\PresentationCore.dll",
    "/r:$fx\WPF\WindowsBase.dll",
    "/r:$fx\System.Xaml.dll",
    "/r:$fx\System.Web.Extensions.dll",
    "/r:$fx\System.Windows.Forms.dll",
    "/r:$fx\System.Drawing.dll"
)

& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /out:"$exePath" `
    /win32icon:"$icoPath" `
    /resource:"$icoPath,emulator-play.ico" `
    /resource:"$logoPath,ibrix-logo.png" `
    $refs `
    $sources

$compileExitCode = $LASTEXITCODE
Remove-Item -LiteralPath $generatedVersionSource -Force

if ($compileExitCode -ne 0) {
    throw "Compilation failed with exit code $compileExitCode"
}

$sha256 = (Get-FileHash -Path $exePath -Algorithm SHA256).Hash.ToLowerInvariant()
$sizeBytes = (Get-Item $exePath).Length
Write-Host "Built: $exePath ($sizeBytes bytes)"
Write-Host "SHA-256: $sha256"

if ($GenerateManifest) {
    $cfgText = Get-Content (Join-Path $root "src\UpdateConfig.cs") -Raw
    $ver = $version
    $verCode = [int]([regex]::Match($cfgText, 'CurrentVersionCode\s*=\s*(\d+)')).Groups[1].Value
    $owner = ([regex]::Match($cfgText, 'DefaultGithubOwner\s*=\s*"([^"]+)"')).Groups[1].Value
    $repo = ([regex]::Match($cfgText, 'DefaultRepository\s*=\s*"([^"]+)"')).Groups[1].Value

    if ([string]::IsNullOrWhiteSpace($Title)) { $Title = "Android emulator-5554 v$ver" }
    if ([string]::IsNullOrWhiteSpace($Description)) { $Description = "Release v$ver of Android emulator-5554." }
    if ($ReleaseNotes.Count -eq 0) { $ReleaseNotes = @("Performance improvements and bug fixes.") }

    $manifest = [ordered]@{
        version = $ver
        versionCode = $verCode
        minimumSupportedVersion = $MinimumSupportedVersion
        forceUpdate = $ForceUpdate
        title = $Title
        description = $Description
        releaseNotes = $ReleaseNotes
        windowsUrl = "https://github.com/$owner/$repo/releases/download/v$ver/Android%20emulator.exe"
        windowsSha256 = $sha256
    }

    $manifestPath = Join-Path $OutDir "update.json"
    $jsonText = $manifest | ConvertTo-Json -Depth 5
    [System.IO.File]::WriteAllText($manifestPath, $jsonText, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Manifest: $manifestPath"
}
