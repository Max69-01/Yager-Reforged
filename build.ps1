param([string]$Version = '0.3.0', [switch]$Package)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version' }
Set-Location $PSScriptRoot
$cs = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$flags = '/nologo','/warnaserror+','/warn:4','/optimize+','/platform:x64','/resource:Header.jpg,Header.jpg','/codepage:65001'
New-Item -ItemType Directory -Force build | Out-Null
& $cs @flags /target:winexe /win32manifest:launcher.manifest /out:build\Yager-Reforged.exe Launcher.cs VulkanSetup.cs Hud.cs GameSession.cs
if ($LASTEXITCODE) {throw 'Compile failed'}
$installerSources = 'Lighting.cs','MissionPatch.cs','Maintenance.cs','/resource:Profiles.txt,Profiles.txt'
& $cs @flags /target:winexe /main:Maintenance /win32manifest:launcher.manifest /out:build\Yager-Maintenance.exe @installerSources Launcher.cs VulkanSetup.cs Hud.cs GameSession.cs
if ($LASTEXITCODE) {throw 'Maintenance compilation failed'}
& $cs @flags /target:exe /main:Tests /out:build\Tests.exe @installerSources Launcher.cs VulkanSetup.cs Hud.cs GameSession.cs Tests.cs
if ($LASTEXITCODE) {throw 'Test compilation failed'}
& .\build\Tests.exe $Version
if ($LASTEXITCODE) {throw 'Tests failed'}
if (!$Package) {return}
New-Item -ItemType Directory dist -ErrorAction Stop | Out-Null
$zip = "yager-reforged-$Version-windows-x64.zip"
$setup = "Yager-Reforged-$Version-Setup.exe"
Compress-Archive -Path build\Yager-Reforged.exe,build\Yager-Maintenance.exe,INSTALLATION.md,README.md,TEST.md,HUD.md,Prepare.ps1,Set-Resolution.ps1,CHANGELOG.md -DestinationPath "dist\$zip"
Expand-Archive "dist\$zip" -DestinationPath build\check
if ((Get-FileHash build\check\Yager-Reforged.exe).Hash -ne (Get-FileHash build\Yager-Reforged.exe).Hash -or (Get-ChildItem build\check -Recurse -File).Count -ne 9 -or (Get-FileHash build\check\Yager-Maintenance.exe).Hash -ne (Get-FileHash build\Yager-Maintenance.exe).Hash -or !(Test-Path build\check\HUD.md)) {throw 'Portable archive mismatch'}
$compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (!(Test-Path $compiler)) {$compiler=(Get-Command ISCC.exe).Source}
& $compiler "/DReleaseVersion=$Version" setup.iss
if ($LASTEXITCODE -or !(Test-Path "dist\$setup")) {throw 'Installer failed'}
$assets = foreach ($name in $zip,$setup) {
    [ordered]@{name=$name;sha256=(Get-FileHash "dist\$name").Hash.ToLowerInvariant();url="https://github.com/Max69-01/Yager-Reforged/releases/download/v$Version/$name"}
}
[ordered]@{version=$Version;platform='windows-x64';assets=$assets} | ConvertTo-Json -Depth 4 | Set-Content dist\update.json -Encoding ascii
$hashes = foreach ($name in $zip,$setup,'update.json') {
    (Get-FileHash "dist\$name").Hash.ToLowerInvariant()+'  '+$name
}
$hashes | Set-Content dist\SHA256SUMS.txt -Encoding ascii
