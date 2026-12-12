param(
    [ValidateSet('Debug', 'Release')] [string] $Configuration = 'Release',
    [ValidateRange(1, 600)] [int] $TimeoutSeconds = 45
)

$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\build.ps1" $Configuration

$build = "$PSScriptRoot\artifacts\game\$Configuration"
$playtest = "$PSScriptRoot\artifacts\playtest"
if (Test-Path "$playtest\Asset\Map\map0.nbt") {
    $runtime = "$playtest\runtime\smoke\$Configuration"
    New-Item -ItemType Directory -Force $runtime | Out-Null
    Copy-Item "$build\*" $runtime
} else {
    $runtime = $build
}

$log = Join-Path "$PSScriptRoot\artifacts" ("game-smoke-{0}.log" -f [Guid]::NewGuid().ToString('N'))
$game = Start-Process "$runtime\MiniCraft.Core.exe" -WorkingDirectory $runtime `
    -ArgumentList @('--smoke', 'map0', ('"{0}"' -f $log)) -PassThru
if (!$game.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -InputObject $game -ErrorAction SilentlyContinue
    throw "Game smoke test timed out after ${TimeoutSeconds}s. Log path: $log"
}

if (Test-Path $log) {
    Get-Content -LiteralPath $log
} else {
    throw "Game exited with code $($game.ExitCode) without writing a smoke report."
}
if ($game.ExitCode -ne 0) {
    throw "Game smoke test failed. Log: $log"
}
