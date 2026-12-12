param(
    [ValidateSet('Debug', 'Release')] [string] $Configuration = 'Release',
    [string] $OutputDirectory = "$PSScriptRoot\artifacts\portable\MiniCraft",
    [string] $SaveSource = "$PSScriptRoot\Asset\Map"
)

$ErrorActionPreference = 'Stop'
$sourceAssets = Join-Path $PSScriptRoot 'Asset'
$runtimeFiles = & git -C $PSScriptRoot ls-files -- 'Asset/Config' 'Asset/Glyph' 'Asset/Texture/Entity' `
    'Asset/Texture/Environment/sky.png' 'Asset/Texture/cloth.png' 'Asset/Compound'
if ($LASTEXITCODE -or !$runtimeFiles) { throw 'Unable to list the tracked runtime assets.' }
foreach ($file in $runtimeFiles) {
    if (!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $file) -PathType Leaf)) {
        throw "Required asset is missing from the working tree: $file"
    }
}

$maps = @(Get-ChildItem -LiteralPath $SaveSource -File -Filter '*.nbt' | Where-Object Length -gt 0)
if (!$maps.Count) { throw "No playable NBT save found in $SaveSource" }
& "$PSScriptRoot\build.ps1" $Configuration

$destination = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$build = Join-Path $PSScriptRoot "artifacts\game\$Configuration"
$libraries = Join-Path $destination 'libraries'
$saves = Join-Path $destination 'saves'
New-Item -ItemType Directory -Force -Path $libraries, $saves | Out-Null
Copy-Item -LiteralPath (Join-Path $build 'MiniCraft.Core.exe') -Destination (Join-Path $destination 'MiniCraft.exe')
Copy-Item -LiteralPath (Join-Path $build 'MiniCraft.Core.exe.config') -Destination (Join-Path $destination 'MiniCraft.exe.config')
foreach ($library in Get-ChildItem -LiteralPath $build -Filter '*.dll' -File) {
    Copy-Item -LiteralPath $library.FullName -Destination $libraries
}

foreach ($file in $runtimeFiles) {
    $relative = $file.Substring('Asset/'.Length)
    if ($relative.StartsWith('Compound/')) {
        $target = Join-Path $saves ('structures/' + $relative.Substring('Compound/'.Length))
        if (Test-Path -LiteralPath $target) { continue }
    } else {
        $target = Join-Path $destination ("assets/" + $relative)
    }
    New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $target
}

foreach ($map in $maps) {
    $target = Join-Path $saves $map.Name
    if (!(Test-Path -LiteralPath $target)) {
        Copy-Item -LiteralPath $map.FullName -Destination $target
    }
}

Write-Host "Portable game: $destination"
