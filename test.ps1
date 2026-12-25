# Runs the tests. Lighting is always tested on a simulated keyboard; nothing is sent to a real one.
#   .\test.ps1          core and window tests
#   .\test.ps1 -Core    core tests only (used by GitHub Actions)
#   .\test.ps1 -Keys    also the key rule tests. These simulate key presses: do not type meanwhile
param([switch]$Core, [switch]$Keys)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force $out | Out-Null
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$sources = (Get-ChildItem (Join-Path $root 'src'), (Join-Path $root 'tests') -Recurse -Filter *.cs).FullName
& $csc /nologo /target:exe /platform:x64 /codepage:65001 /main:Hydra.Test "/out:$out\HydraTest.exe" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll $sources
if ($LASTEXITCODE) { throw 'Build failed.' }
$parts = @('core')
if (-not $Core) { $parts += 'ui' }
if ($Keys) { $parts += 'stress', 'keys' }
$failed = @()
foreach ($part in $parts) {
    Write-Host "`n== $part"
    & "$out\HydraTest.exe" $out (Join-Path $root 'tests\fixtures\settings.bin') $part
    if ($LASTEXITCODE) { $failed += $part }
}
if ($failed) { throw "Failed: $($failed -join ', ')" }
Write-Host "`nAll tests passed."
