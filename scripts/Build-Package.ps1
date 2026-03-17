param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $PSScriptRoot
$releaseRoot = Join-Path $projectRoot "release"
$portableRoot = Join-Path $releaseRoot "portable"
$installerDir = Join-Path $releaseRoot "installer"
$publishRoot = Join-Path $releaseRoot "publish"
$legacyAppDir = Join-Path $releaseRoot "app"
$installerScript = Join-Path $projectRoot "installer\\LumaShift.iss"
$readmePath = Join-Path $releaseRoot "README.md"
$changelogPath = Join-Path $releaseRoot "CHANGELOG.md"
$githubReleasePath = $null

function Get-ProjectMetadata {
    param([string]$ProjectFilePath)

    [xml]$projectXml = Get-Content -Raw $ProjectFilePath
    $propertyGroups = @($projectXml.Project.PropertyGroup)

    $metadata = @{
        AppDisplayName = "LumaShift"
        AppExecutableName = "LumaShift"
        AppPublisher = "Lawle Labs"
        AppVersion = ""
        AppDescription = "Fast system-wide display scene switching for gaming and visibility adjustments."
        InstallerIconPath = "Assets\\Installer.ico"
        RuntimeIconPngPath = "Assets\\LumaShiftMark.png"
    }

    foreach ($group in $propertyGroups) {
        foreach ($key in @($metadata.Keys)) {
            $value = $group.$key
            if ($null -ne $value -and -not [string]::IsNullOrWhiteSpace($value)) {
                if ($value -is [System.Array]) {
                    $value = $value[0]
                }

                if ($value -is [System.Xml.XmlElement]) {
                    $value = $value.InnerText
                }

                $metadata[$key] = [string]$value
            }
        }
    }

    return $metadata
}

function Get-AppVersionInfo {
    param([string]$AppVersion)

    if ($AppVersion -match '^\d+\.\d+\.\d+\.\d+$') {
        return $AppVersion
    }

    if ($AppVersion -match '^\d+\.\d+\.\d+$') {
        return "$AppVersion.0"
    }

    if ($AppVersion -match '^\d+\.\d+$') {
        return "$AppVersion.0.0"
    }

    throw "AppVersion '$AppVersion' is not in a supported numeric format."
}

function Reset-Directory {
    param([string]$Path)

    if (Test-Path $Path) {
        Remove-Item $Path -Recurse -Force
    }

    New-Item -ItemType Directory -Path $Path | Out-Null
}

function Remove-MatchingChildren {
    param(
        [string]$RootPath,
        [string]$Filter,
        [string[]]$ExcludeNames = @()
    )

    if (-not (Test-Path $RootPath)) {
        return
    }

    Get-ChildItem -Path $RootPath -Filter $Filter -Force | Where-Object { $ExcludeNames -notcontains $_.Name } | ForEach-Object {
        Remove-Item $_.FullName -Recurse -Force
    }
}

function Get-InnoSetupCompiler {
    $command = Get-Command iscc -ErrorAction SilentlyContinue
    if ($null -ne $command) {
        return $command.Source
    }

    $knownPaths = @(
        (Join-Path $env:LOCALAPPDATA "Programs\\Inno Setup 6\\ISCC.exe"),
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe"
    )

    foreach ($path in $knownPaths) {
        if (Test-Path $path) {
            return $path
        }
    }

    return $null
}

$projectFile = Join-Path $projectRoot "NvidiaQuickSwapper.csproj"
$metadata = Get-ProjectMetadata -ProjectFilePath $projectFile
if ([string]::IsNullOrWhiteSpace($metadata.AppVersion)) {
    throw "AppVersion must be defined in $projectFile."
}

$appExeName = "{0}.exe" -f $metadata.AppExecutableName
$installerBaseName = "{0}-Setup-{1}" -f $metadata.AppDisplayName, $metadata.AppVersion
$portableName = "{0}-Portable-{1}" -f $metadata.AppDisplayName, $metadata.AppVersion
$publishName = "{0}-Publish-{1}-{2}" -f $metadata.AppDisplayName, $metadata.AppVersion, $Runtime
$portableDir = Join-Path $portableRoot $portableName
$publishDir = Join-Path $publishRoot $publishName
$appVersionInfo = Get-AppVersionInfo -AppVersion $metadata.AppVersion
$githubReleasePath = Join-Path $releaseRoot ("GITHUB-RELEASE-{0}.md" -f $metadata.AppVersion)
$releaseDate = Get-Date -Format "yyyy-MM-dd"

Remove-MatchingChildren -RootPath $portableRoot -Filter ("{0}-Portable-*" -f $metadata.AppDisplayName) -ExcludeNames @($portableName)
Remove-MatchingChildren -RootPath $publishRoot -Filter ("{0}-Publish-*" -f $metadata.AppDisplayName) -ExcludeNames @($publishName)
Remove-MatchingChildren -RootPath $releaseRoot -Filter "GITHUB-RELEASE-*.md" -ExcludeNames @((Split-Path -Leaf $githubReleasePath))

Reset-Directory -Path $publishDir
Reset-Directory -Path $portableDir
Reset-Directory -Path $installerDir
if (Test-Path $legacyAppDir) {
    Remove-Item $legacyAppDir -Recurse -Force
}
if (Test-Path (Join-Path $publishRoot $Runtime)) {
    Remove-Item (Join-Path $publishRoot $Runtime) -Recurse -Force
}

Write-Host "Publishing $Runtime $Configuration build to $publishDir..."
dotnet publish $projectFile `
  -c $Configuration `
  -r $Runtime `
  --self-contained true `
  -p:PublishSingleFile=false `
  -p:PublishTrimmed=false `
  -p:PublishProfile=win-x64-selfcontained `
  -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

Write-Host "Staging portable app files to $portableDir..."
Copy-Item (Join-Path $publishDir "*") $portableDir -Recurse -Force

$isccPath = Get-InnoSetupCompiler
if ($null -eq $isccPath) {
    Write-Host "Publish complete. Inno Setup Compiler (iscc) was not found, so the installer was not built."
    Write-Host "Installer script ready at: $installerScript"
}
else {
    Write-Host "Building installer..."
    & $isccPath `
        "/DMyAppName=$($metadata.AppDisplayName)" `
        "/DMyAppVersion=$($metadata.AppVersion)" `
        "/DMyAppVersionInfo=$appVersionInfo" `
        "/DMyAppPublisher=$($metadata.AppPublisher)" `
        "/DMyAppDescription=$($metadata.AppDescription)" `
        "/DMyAppExeName=$appExeName" `
        "/DMyAppSourceDir=$portableDir" `
        "/DMyOutputDir=$installerDir" `
        "/DMyOutputBaseFilename=$installerBaseName" `
        $installerScript
    if ($LASTEXITCODE -ne 0) {
        throw "Inno Setup build failed with exit code $LASTEXITCODE."
    }
    Write-Host "Installer build complete."
}

$readme = @"
# Release Checklist

## Files to distribute

- Installer: `release\installer\$installerBaseName.exe`
- Portable: `release\portable\$portableName\`
- Publish output: `release\publish\$publishName\`

Upload the installer `.exe` for normal users. The portable folder is only for users who explicitly want a non-installed build.

## Rebuild

Run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build-Package.ps1
```

## Verify install

1. Run the installer from `release\installer`.
2. Confirm `LumaShift` appears in Start Menu and Apps & Features.
3. If desktop shortcut is selected, confirm it appears and launches.
4. Launch from Start Menu, Desktop shortcut, and install folder.
5. Confirm hotkeys, capture, and status strip still behave normally.
6. Uninstall and confirm installed files are removed while `%LocalAppData%\NvidiaQuickSwapper` remains.
"@

Set-Content -Path $readmePath -Value $readme

$changelog = @"
# Changelog

## $($metadata.AppVersion) - $releaseDate

- Added a self-contained `win-x64` publish profile for standalone distribution.
- Added a repeatable packaging script that builds publish, portable, and installer outputs.
- Added an Inno Setup installer with install directory selection, Start Menu entry, optional desktop shortcut, and uninstall registration.
- Added configurable app metadata for product name, publisher, description, version, and installer icon.
"@

Set-Content -Path $changelogPath -Value $changelog

$githubRelease = @"
# $($metadata.AppDisplayName) Editor $($metadata.AppVersion)

$($metadata.AppDescription)

## Key features

- Fast editor-driven display adjustment presets for gaming and visibility tweaks.
- Self-contained Windows build for systems without a preinstalled .NET runtime.
- Installer build with Start Menu entry, optional desktop shortcut, and uninstall support.
- Portable build for running without installation.

## Installation

1. Download `$installerBaseName.exe`.
2. Run the installer and choose an install location.
3. Optionally enable the desktop shortcut during setup.
4. Launch $($metadata.AppDisplayName) from Start Menu or the installed folder.

## Portable use

1. Open `release\portable\$portableName\`.
2. Run `$appExeName`.
3. Keep the folder contents together if you move it to another location.
"@

Set-Content -Path $githubReleasePath -Value $githubRelease

Write-Host "Release output ready:"
Write-Host "  Portable: $portableDir"
Write-Host "  Publish: $publishDir"
Write-Host "  Installer: $installerDir"
