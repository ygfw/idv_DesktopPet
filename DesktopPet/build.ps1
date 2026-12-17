param([switch]$LucaPreview, [switch]$CheckBuild)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$out = Join-Path $here 'build'
if ($CheckBuild) { $out = Join-Path $out "check" }
if ($CheckBuild -and $LucaPreview) { $out = Join-Path $out "1.8-ui" }
if ($LucaPreview) {
    $out = Join-Path $out 'LucaAI'
    $sourcesFlag = '/define:LUCA_PREVIEW'
}
New-Item -ItemType Directory -Force -Path $out | Out-Null
$sources = Get-ChildItem (Join-Path $here 'src\*.cs') | ForEach-Object { $_.FullName }
& "$fw\csc.exe" /nologo "/win32icon:$here\Workshop.ico" $sourcesFlag /codepage:65001 /optimize+ /target:winexe `
  "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\WindowsBase.dll" `
  /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Net.Http.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
  "/out:$out\DesktopPet.exe" $sources
if ($LASTEXITCODE) { throw 'Compilation failed' }
$bin = Join-Path $here 'model\model.bin'
if ($LucaPreview) {
    $bin = Join-Path $here '..\..\src\luca.bin'
    if (!(Test-Path $bin)) {throw 'Missing local legacy luca.bin'}
}
if (Test-Path $bin) { Copy-Item $bin (Join-Path $out 'model.bin') -Force }
Write-Host "built $out\DesktopPet.exe"
