# Assembles PixelReef.app bundles for both macOS architectures from the published output.
# Run from PowerShell:  powershell -ExecutionPolicy Bypass -File D:\PixelReef\Mac\package.ps1
$ErrorActionPreference = 'Stop'
$root = 'D:\PixelReef\Mac'
$icons = Join-Path $env:LOCALAPPDATA 'Temp\reef-mac-render'
$version = '1.1.0'

# ---- icns: a container of PNG entries, one per classic icon size -----------------------------
function Build-Icns([string]$out) {
  $types = @(@('ic07',128), @('ic08',256), @('ic09',512), @('ic10',1024), @('ic11',64), @('ic12',32), @('ic13',32), @('ic14',16), @('ic04',16), @('ic05',32))
  $entries = New-Object System.Collections.Generic.List[byte[]]
  foreach ($t in $types) {
    $png = [System.IO.File]::ReadAllBytes((Join-Path $icons ("icon" + $t[1] + ".png")))
    $len = [BitConverter]::GetBytes([uint32]($png.Length + 8)); [Array]::Reverse($len)
    $type = [System.Text.Encoding]::ASCII.GetBytes($t[0])
    $entries.Add($type + $len + $png)
  }
  $total = 8; foreach ($e in $entries) { $total += $e.Length }
  $lenb = [BitConverter]::GetBytes([uint32]$total); [Array]::Reverse($lenb)
  $stream = New-Object System.IO.MemoryStream
  $stream.Write([System.Text.Encoding]::ASCII.GetBytes('icns'), 0, 4); $stream.Write($lenb, 0, 4)
  foreach ($e in $entries) { $stream.Write($e, 0, $e.Length) }
  [System.IO.File]::WriteAllBytes($out, $stream.ToArray())
}

$plist = @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>PixelReef</string>
  <key>CFBundleDisplayName</key><string>PixelReef</string>
  <key>CFBundleIdentifier</key><string>com.pixelreef.app</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleExecutable</key><string>PixelReef</string>
  <key>CFBundleIconFile</key><string>app</string>
  <key>LSMinimumSystemVersion</key><string>10.15</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSSupportsAutomaticGraphicsSwitching</key><true/>
  <key>LSUIElement</key><true/>
</dict>
</plist>
"@

foreach ($rid in @('osx-arm64', 'osx-x64')) {
  $arch = if ($rid -eq 'osx-arm64') { 'Apple Silicon' } else { 'Intel' }
  $folder = if ($rid -eq 'osx-arm64') { 'arm64' } else { 'x64' }
  $app = Join-Path $root ("package\" + $folder + "\PixelReef.app")
  if (Test-Path (Join-Path $root ("package\" + $folder))) { Remove-Item (Join-Path $root ("package\" + $folder)) -Recurse -Force }
  New-Item -ItemType Directory -Path (Join-Path $app 'Contents\MacOS') -Force | Out-Null
  New-Item -ItemType Directory -Path (Join-Path $app 'Contents\Resources') -Force | Out-Null
  Copy-Item (Join-Path $root ("publish\" + $rid + '\*')) (Join-Path $app 'Contents\MacOS') -Recurse
  # The runtime config and deps stay next to the binary inside the bundle.
  [System.IO.File]::WriteAllText((Join-Path $app 'Contents\Info.plist'), $plist)
  [System.IO.File]::WriteAllText((Join-Path $app 'Contents\PkgInfo'), "APPL????`n")
  Build-Icns (Join-Path $app 'Contents\Resources\app.icns')
  $size = (Get-ChildItem (Join-Path $app 'Contents\MacOS') -Recurse | Measure-Object Length -Sum).Sum / 1MB
  Write-Output ("{0}: {1}  ({2:N0} MB)" -f $arch, $app, $size)
}
