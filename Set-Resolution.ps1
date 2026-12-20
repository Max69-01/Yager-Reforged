[CmdletBinding()]
param(
    [string]$Game = "$env:USERPROFILE\AppData\Local\Temp\Yager-Reforged-321\Vulkan",
    [ValidatePattern('^[0-9]+$')] [string]$Profile = '101',
    [ValidateRange(640,16384)] [int]$Width = 2560,
    [ValidateRange(480,16384)] [int]$Height = 1440
)
$ErrorActionPreference = 'Stop'
if (Get-Process -Name yager_sse,yager -ErrorAction SilentlyContinue) { throw 'Close Yager first.' }
$paths = @('config.ysc',"savegames\$Profile\$Profile.ysc")
$encoding = [Text.Encoding]::GetEncoding(28591)
$changes = foreach ($file in $paths) {
    $path = (Resolve-Path -LiteralPath (Join-Path $Game $file)).Path
    $before = [IO.File]::ReadAllText($path,$encoding)
    $after = $before
    foreach ($axis in 'X','Y') {
        $size = if ($axis -eq 'X') { $Width } else { $Height }
        $pattern = "(?m)^(set CFG_GFX_RES$axis[ \t]+)[0-9]+(?=[ \t]*\r?$)"
        if ([regex]::Matches($after,$pattern).Count -ne 1) { throw "Unexpected resolution in $file" }
        $after = [regex]::Replace($after,$pattern,'${1}' + $size)
    }
    if ($after -cne $before) {
        [pscustomobject]@{Path=$path; Text=$after; Old=$before}
    }
}
$suffix = '.bak-' + (Get-Date -Format yyyyMMdd-HHmmssfff)
foreach ($change in $changes) { [IO.File]::Copy($change.Path,$change.Path+$suffix) }
try {
    foreach ($change in $changes) {
        [IO.File]::WriteAllText($change.Path,$change.Text,$encoding)
        if ([IO.File]::ReadAllText($change.Path,$encoding) -cne $change.Text) { throw 'Verification failed' }
        Write-Output "Updated $($change.Path) / backup $suffix"
    }
} catch {
    foreach ($change in $changes) { [IO.File]::Copy($change.Path+$suffix,$change.Path,$true) }
    throw
}
