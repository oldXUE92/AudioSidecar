$ErrorActionPreference = 'Stop'

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe not found (need .NET Framework 4.x)" }

$root = $PSScriptRoot
$src = @(Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName })
$refs = @('/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')

$outDir = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

# Product (GUI, no console window)
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/resource:$root\app.ico,app.ico" "/win32icon:$root\app.ico" "/out:$outDir\AudioSidecar.exe" @refs @src
if ($LASTEXITCODE -ne 0) { throw "build failed (app)" }

# Verify helper (console) for device enumeration checks
$verifySrc = @(
    (Join-Path $root 'tools\VerifyDevices.cs'),
    (Join-Path $root 'src\Interop.cs'),
    (Join-Path $root 'src\DeviceManager.cs')
)
& $csc /nologo /target:exe /platform:anycpu "/out:$outDir\verify.exe" @refs @verifySrc
if ($LASTEXITCODE -ne 0) { throw "build failed (verify)" }

# Mirror engine self-test helper (console): verify_mirror.exe <targetDeviceId>
$verifyMirrorSrc = @(
    (Join-Path $root 'tools\VerifyMirror.cs'),
    (Join-Path $root 'src\Interop.cs'),
    (Join-Path $root 'src\DeviceManager.cs'),
    (Join-Path $root 'src\Wasapi.cs'),
    (Join-Path $root 'src\SampleConverter.cs'),
    (Join-Path $root 'src\MirrorEngine.cs'),
    (Join-Path $root 'src\Loc.cs')
)
& $csc /nologo /target:exe /platform:anycpu "/out:$outDir\verify_mirror.exe" @refs @verifyMirrorSrc
if ($LASTEXITCODE -ne 0) { throw "build failed (verify_mirror)" }

Write-Host "OK: $outDir\AudioSidecar.exe , $outDir\verify.exe , $outDir\verify_mirror.exe"
