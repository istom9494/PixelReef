# Builds the macOS packages of PixelReef (both Apple Silicon and Intel) from this Windows machine.
#   1) dotnet publish, self-contained, for osx-arm64 and osx-x64   -> Mac\publish\<rid>\
#   2) package.ps1 wraps each into PixelReef.app (Info.plist, icon) -> Mac\package\<arch>\
#   3) tools\zip.js zips the bundles with Unix permission bits     -> Mac\dist\*.zip
# Requirements: .NET 8 SDK (D:\dotnet by default), Node.js (for archiver), and the local proxy 127.0.0.1:7897 for NuGet/npm.
$ErrorActionPreference = 'Stop'
$root = 'D:\PixelReef\Mac'
$dotnet = if (Test-Path 'D:\dotnet\dotnet.exe') { 'D:\dotnet\dotnet.exe' } else { 'dotnet' }
$env:DOTNET_ROOT = Split-Path $dotnet
$env:NUGET_PACKAGES = Join-Path $env:DOTNET_ROOT 'nuget'
$env:DOTNET_NOLOGO = '1'; $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:HTTP_PROXY = 'http://127.0.0.1:7897'; $env:HTTPS_PROXY = 'http://127.0.0.1:7897'; $env:DOTNET_HTTP_PROXY = 'http://127.0.0.1:7897'

Write-Host '[1/3] Publishing for macOS...'
foreach ($rid in @('osx-arm64', 'osx-x64')) {
  & $dotnet publish (Join-Path $root 'PixelReefMac\PixelReef.csproj') -c Release -r $rid --self-contained true -p:PublishSingleFile=false -o (Join-Path $root ("publish\" + $rid))
  if ($LASTEXITCODE -ne 0) { throw "publish failed for $rid" }
}

Write-Host '[2/3] Assembling PixelReef.app bundles...'
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'package.ps1')

Write-Host '[3/3] Zipping...'
$tools = Join-Path $root 'tools'
if (-not (Test-Path (Join-Path $tools 'node_modules\archiver'))) {
  Push-Location $tools
  if (-not (Test-Path (Join-Path $tools 'package.json'))) { & npm init -y | Out-Null }
  & npm install archiver@7
  Pop-Location
}
New-Item -ItemType Directory -Path (Join-Path $root 'dist') -Force | Out-Null
Copy-Item (Join-Path $root 'README-Mac.txt') (Join-Path $root 'dist\安装说明.txt') -Force
& node (Join-Path $tools 'zip.js') (Join-Path $root 'package\arm64\PixelReef.app') (Join-Path $root 'dist\PixelReef-macOS-AppleSilicon.zip')
& node (Join-Path $tools 'zip.js') (Join-Path $root 'package\x64\PixelReef.app') (Join-Path $root 'dist\PixelReef-macOS-Intel.zip')
Get-ChildItem (Join-Path $root 'dist') | ForEach-Object { Write-Host ("  {0}  {1:N1} MB" -f $_.Name, ($_.Length / 1MB)) }
