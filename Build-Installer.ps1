# Builds the TT5 installer (.msi).
# Run from PowerShell:  .\Build-Installer.ps1
# Close Smartpoint first (the plugin build copies into %AppData%\Travelport\Smartpoint\Custom).

$ErrorActionPreference = 'Stop'

$root  = $PSScriptRoot
$sln   = Join-Path $root 'TravelTech.Itinerary5'
$inst  = Join-Path $sln  'TravelTech.Installer'
$ui    = Join-Path $sln  'TravelTech.UI\TravelTech.UI.csproj'
$plug  = Join-Path $sln  'TravelTech.Smartpoint\Sample.SmartpointPlugin\TravelTech.Smartpoint.csproj'
$acts  = Join-Path $sln  'TravelTech.InstallerActions\TravelTech.InstallerActions.csproj'

# MSBuild (needed for the .NET Framework 4.8 plugin and installer-actions projects)
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild not found. Install Visual Studio with the .NET desktop workload.' }

Write-Host '1/5 Cleaning staging folders...'
foreach ($d in 'publish','SmartpointPlugin','InstallerActions') {
    $p = Join-Path $inst $d
    if (Test-Path $p) { Remove-Item $p -Recurse -Force }
    New-Item -ItemType Directory -Path $p | Out-Null
}

Write-Host '2/5 Publishing TT5 UI (self-contained, win-x64)...'
dotnet publish $ui -c Release -r win-x64 --self-contained true -o (Join-Path $inst 'publish')
if ($LASTEXITCODE -ne 0) { throw 'UI publish failed.' }

Write-Host '3/5 Building Smartpoint plugin (Release)...'
& $msbuild $plug /restore /p:Configuration=Release /v:minimal
if ($LASTEXITCODE -ne 0) { throw 'Plugin build failed.' }
$plugOut = Join-Path (Split-Path $plug) 'bin\Release'
# Copy the plugin and its own DLLs, but never Travelport's (Smartpoint already has them).
Get-ChildItem $plugOut -Filter *.dll | Where-Object { $_.Name -notlike 'Travelport.*' } |
    Copy-Item -Destination (Join-Path $inst 'SmartpointPlugin')
if (-not (Test-Path (Join-Path $inst 'SmartpointPlugin\Sample.SmartpointPlugin.dll'))) { throw 'Sample.SmartpointPlugin.dll missing.' }

Write-Host '4/5 Building InstallerActions (Release)...'
& $msbuild $acts /p:Configuration=Release /v:minimal
if ($LASTEXITCODE -ne 0) { throw 'InstallerActions build failed.' }
$actOut = Join-Path (Split-Path $acts) 'bin\Release'
Copy-Item (Join-Path $actOut 'TravelTech.InstallerActions.exe') (Join-Path $inst 'InstallerActions')
if (Test-Path (Join-Path $actOut 'TravelTech.InstallerActions.exe.config')) {
    Copy-Item (Join-Path $actOut 'TravelTech.InstallerActions.exe.config') (Join-Path $inst 'InstallerActions')
}

Write-Host '5/5 Building MSI...'
dotnet build (Join-Path $inst 'TravelTech.Installer.wixproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'MSI build failed.' }

$msi = Get-ChildItem (Join-Path $inst 'bin') -Recurse -Filter *.msi | Sort-Object LastWriteTime -Descending | Select-Object -First 1
Write-Host ''
Write-Host "Done: $($msi.FullName)" -ForegroundColor Green
Get-FileHash $msi.FullName -Algorithm SHA256 | Format-Table Hash -HideTableHeaders
