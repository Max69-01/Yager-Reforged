[CmdletBinding()]
param(
    [string]$Game = 'C:\MagiPacks\Yager',
    [string]$Archive = "$env:USERPROFILE\Downloads\dxvk-3.2.1.tar.gz",
    [string]$Root = "$env:USERPROFILE\AppData\Local\Temp\Yager-Reforged-321"
)
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $Root) { throw 'Choose a new, empty destination (-Root). Existing tests are preserved.' }
$expected = '18798917339c189a6b310f7f72a52fb85bbffc3b2c947b7934b5d271e522405c'
if ((Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash -ne $expected) { throw 'Unexpected DXVK archive. Stopping.' }
$files = 'yager_sse.exe','binkw32.dll','config.ysc'
$assets = @{Data='*.yrf'; Music='*.xwb'; Movies='*.bik'}
foreach ($file in $files) { Get-Item -LiteralPath (Join-Path $Game $file) | Out-Null }
foreach ($folder in $assets.Keys) {
    if (!(Get-ChildItem -LiteralPath (Join-Path $Game $folder) -File -Filter $assets[$folder])) { throw "Missing $folder" }
}
foreach ($mode in 'Original','Vulkan') {
    $out = Join-Path $Root $mode
    New-Item -ItemType Directory -Path $out | Out-Null
    foreach ($file in $files) { Copy-Item -LiteralPath (Join-Path $Game $file) -Destination $out }
    foreach ($folder in $assets.Keys) {
        $target = Join-Path $out $folder
        New-Item -ItemType Directory -Path $target | Out-Null
        Get-ChildItem -LiteralPath (Join-Path $Game $folder) -File -Filter $assets[$folder] | Copy-Item -Destination $target
    }
}
$vk = Join-Path $Root Vulkan
tar.exe -xf $Archive -C $vk --strip-components 2 dxvk-3.2.1/x32/d3d8.dll dxvk-3.2.1/x32/d3d9.dll
if ($LASTEXITCODE) { throw 'DXVK extraction failed' }
foreach ($dll in 'd3d8.dll','d3d9.dll') { Get-Item -LiteralPath (Join-Path $vk $dll) | Out-Null }
Write-Output "Ready: $Root"

