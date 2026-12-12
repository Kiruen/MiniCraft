param([ValidateSet('Debug', 'Release')] [string] $Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = (Get-Command MSBuild.exe -ErrorAction SilentlyContinue).Source
if (!$msbuild -and (Test-Path $vswhere)) {
    $msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
}
if (!$msbuild) { throw 'Install MSBuild and .NET Framework 4.7.2 targeting pack.' }
& $msbuild "$PSScriptRoot\MiniCraft.sln" /nologo /v:minimal "/p:Configuration=$Configuration"
if ($LASTEXITCODE) { throw 'Build failed' }
& "$PSScriptRoot\artifacts\tests\$Configuration\Test.exe" "$PSScriptRoot\Asset\Map"
if ($LASTEXITCODE) { throw 'Tests failed' }
