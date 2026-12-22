param([switch]$WithPresentMon)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("/r:$fw\System.Runtime.dll","/r:$fw\System.Runtime.WindowsRuntime.dll","/r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll") + @('Foundation','Graphics','Storage','System','UI').ForEach({"/r:$env:windir\System32\WinMetadata\Windows.$_.winmd"})
New-Item -ItemType Directory -Force build | Out-Null
$flags='/nologo','/platform:x64','/warnaserror+','/optimize+','/codepage:65001','/resource:Profiles.txt,Profiles.txt','/resource:Header.jpg,Header.jpg','/main:LocalTest'
$sources='LocalTest.cs','HudContours.cs','FrameCapture.cs','MissionPatch.cs','Lighting.cs','Launcher.cs','VulkanSetup.cs','Hud.cs','GameSession.cs'
& "$fw\csc.exe" @flags @refs /out:build\LocalTest-check.exe @sources
if ($LASTEXITCODE) {throw 'Test build failed'}
& .\build\LocalTest-check.exe --self-test
if ($LASTEXITCODE) {throw 'Local self-test failed'}
& "$fw\csc.exe" @flags @refs /win32manifest:launcher.manifest /out:build\Yager-Testmodus.exe @sources
if ($LASTEXITCODE) {throw 'Local test build failed'}
& "$fw\csc.exe" @flags @refs /define:HUD_LIGHT_ONLY /win32manifest:launcher.manifest /out:build\Yager-HUD-Licht.exe @sources
if ($LASTEXITCODE) {throw 'HUD and lighting test build failed'}
if ($WithPresentMon) {
    $file='PresentMon-2.3.1-x64.exe'
    $path=Join-Path $PSScriptRoot "build\$file"
    $digest='364E5D98D4D134BD54DD25C22ED2CA2F4883F8BC3ED6502BEE0C151E3436D30C'
    if (!(Test-Path -LiteralPath $path)) {
        $tmp="$path.$([guid]::NewGuid()).download"
        try {
            Invoke-WebRequest -UseBasicParsing -Uri "https://github.com/GameTechDev/PresentMon/releases/download/v2.3.1/$file" -OutFile $tmp
            if ((Get-FileHash $tmp).Hash -ne $digest) {throw 'Unexpected PresentMon hash'}
            Move-Item -LiteralPath $tmp -Destination $path
        } finally {if (Test-Path -LiteralPath $tmp) {Remove-Item -LiteralPath $tmp}}
    }
    if ((Get-FileHash $path).Hash -ne $digest) {throw 'Unexpected PresentMon hash'}
}
