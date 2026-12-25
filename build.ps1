#Requires -Version 7.2
param([switch]$SkipInstaller, [switch]$TestModel)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!$IsWindows -or (node -p "process.arch") -ne 'x64') { throw 'Use Windows and Node.js x64' }
$dist = Join-Path $PSScriptRoot 'dist'
$app = Join-Path $dist 'VietClip'
$engine = Join-Path $app 'engine'
if (Test-Path $app) { Remove-Item -LiteralPath $app -Recurse -Force }
node engine/test.mjs
if ($LASTEXITCODE) { throw 'Engine tests failed' }
dotnet publish VietClip/VietClip.csproj -c Release -r win-x64 --self-contained true -o $app -p:DebugType=None
if ($LASTEXITCODE) { throw 'Publish failed' }
New-Item $engine -ItemType Directory -Force | Out-Null
foreach ($file in 'package.json', 'core.mjs', 'worker.mjs') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "engine/$file") -Destination (Join-Path $engine $file)
}
Push-Location -LiteralPath $engine
try {
    Write-Host "Installing dependencies from $((Get-Item -LiteralPath './package.json').FullName)"
    npm.cmd install --omit=dev --no-fund --no-audit
    if ($LASTEXITCODE) { throw "npm install failed in $engine (exit $LASTEXITCODE)" }
    if (!(Test-Path -LiteralPath './node_modules/@huggingface/transformers/package.json' -PathType Leaf)) {
        throw "Missing @huggingface/transformers in $engine/node_modules"
    }
} finally {
    Pop-Location
}
Copy-Item (Get-Command node.exe).Source $engine
$nodeVersion = node -p "process.version"
Invoke-WebRequest "https://raw.githubusercontent.com/nodejs/node/$nodeVersion/LICENSE" -OutFile "$engine/NODE-LICENSE.txt"
if ($TestModel) {
    & "$engine/node.exe" engine/smoke.mjs $engine
    if ($LASTEXITCODE) { throw 'Translation test failed' }
}
Compress-Archive -Path $app -DestinationPath "$dist/VietClip-win-x64.zip" -Force
if (!$SkipInstaller) {
    $compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    if (!(Test-Path $compiler)) { $compiler = (Get-Command ISCC.exe).Source }
    & $compiler installer.iss
    if ($LASTEXITCODE) { throw 'Installer build failed' }
}
