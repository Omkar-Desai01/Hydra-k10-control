# Builds Hydra Control with the C# compiler that is part of Windows. Nothing to install.
#   .\build.ps1            builds dist\HydraControl.exe
#   .\build.ps1 -Package   also makes the release zip and its checksum
param([switch]$Package)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw 'The .NET Framework 4 compiler was not found. It is part of 64-bit Windows 10 and 11.' }
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$exe = Join-Path $dist 'HydraControl.exe'
$sources = (Get-ChildItem (Join-Path $root 'src') -Recurse -Filter *.cs).FullName
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /main:Hydra.Program "/out:$exe" `
    "/win32icon:$root\src\app.ico" "/win32manifest:$root\src\app.manifest" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll $sources
if ($LASTEXITCODE) { throw 'Build failed.' }
$version = (Get-Item $exe).VersionInfo.ProductVersion.Trim()
Write-Host "Built $exe (version $version)"

if ($Package) {
    $zip = Join-Path $dist "HydraControl-v$version-win-x64.zip"
    Compress-Archive -Force -DestinationPath $zip -Path $exe, (Join-Path $root 'LICENSE'), (Join-Path $root 'docs\USER-GUIDE.md')
    $lines = foreach ($f in $zip, $exe) { '{0}  {1}' -f (Get-FileHash $f -Algorithm SHA256).Hash.ToLower(), (Split-Path $f -Leaf) }
    [IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'), ($lines -join "`n") + "`n")
    Write-Host "Packaged $zip"
}
