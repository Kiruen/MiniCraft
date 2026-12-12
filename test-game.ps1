param(
    [ValidateSet('Debug', 'Release')] [string] $Configuration = 'Release',
    [ValidateRange(1, 600)] [int] $TimeoutSeconds = 75,
    [string] $PackageDirectory
)

$ErrorActionPreference = 'Stop'
if (!$PackageDirectory) {
    $PackageDirectory = "$PSScriptRoot\artifacts\package-test\$Configuration"
    & "$PSScriptRoot\package.ps1" -Configuration $Configuration -OutputDirectory $PackageDirectory
}
$runtime = (Resolve-Path -LiteralPath $PackageDirectory).Path
$testMap = Join-Path $runtime 'saves\map0.nbt'
$hashBefore = (Get-FileHash -LiteralPath $testMap).Hash
$log = Join-Path "$PSScriptRoot\artifacts" ("game-smoke-{0}.log" -f [Guid]::NewGuid().ToString('N'))
$game = Start-Process "$runtime\MiniCraft.exe" -WorkingDirectory $env:TEMP `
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
if ((Get-FileHash -LiteralPath $testMap).Hash -ne $hashBefore) {
    throw 'Smoke test unexpectedly modified the packaged world.'
}
Write-Host 'PASS portable launch from an unrelated working directory, packaged save hash unchanged'
