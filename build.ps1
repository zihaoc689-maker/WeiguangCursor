param([string]$Test="", [string]$Destination="", [switch]$DebugBuild)
Set-StrictMode -Version Latest
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$compiler = Get-ChildItem "C:\Program Files\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe","C:\Program Files (x86)\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe" -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
if (!$compiler) { throw "Roslyn compiler in Visual Studio Build Tools 2022 or newer is required" }
$runtime=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $runtime 'WPF'
$refs=@('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Xaml','System.Xml','System.Web.Extensions','System.Runtime.Serialization','System.IO.Compression','System.IO.Compression.FileSystem','Microsoft.CSharp') | ForEach-Object { "/reference:$runtime\$_.dll" }
$refs+=@('WindowsBase','PresentationCore','PresentationFramework','System.Windows.Presentation','UIAutomationTypes','UIAutomationProvider','UIAutomationClient') | ForEach-Object { "/reference:$wpf\$_.dll" }
$flags=@('/nologo','/noconfig','/nostdlib+','/langversion:latest','/platform:anycpu','/codepage:65001','/deterministic+','/utf8output','/win32manifest:app.manifest','/warn:4')
if ($DebugBuild) {$flags+='/debug:portable'} else {$flags+='/optimize+'}
$files=@(Get-ChildItem -LiteralPath 'src' -Filter '*.cs' | Select-Object -ExpandProperty FullName)
if(Test-Path -LiteralPath 'assets\Glow.ico') { $flags+='/win32icon:assets\Glow.ico'; $flags+='/resource:assets\Glow.ico,Glow.ico' }
if(Test-Path -LiteralPath 'assets\Theme.xaml') { $flags+='/resource:assets\Theme.xaml,Theme.xaml' }
Get-ChildItem -LiteralPath 'assets\scroll' -File | Sort-Object Name | ForEach-Object {
    $flags+="/resource:assets\scroll\$($_.Name),Scroll.$($_.Name)"
}
if ($Test) {
  if ($Test -notmatch '^[a-zA-Z0-9]+$') {throw 'Invalid test name'}
  $flags+=@('/target:exe',"/main:Glow.$Test",'/define:TEST')
  if ($Test -in @("UiTest","ModernUiTest","WebUiTest","LayoutTest")) { $flags+='/define:UI_TEST' }
  if ($Test -in @("ModernUiTest","WebUiTest","LayoutTest")) { $files+="tests\UiTest.cs" }
  if ($Test -eq "WebIntegrationTest") { $flags+='/define:WEB_DESKTOP_TEST,DESKTOP_TEST'; $files+="tests\LaunchTest.cs" }
  if ($Test -eq "DesktopTest") { $flags+='/define:DESKTOP_TEST' }
  $files+="tests\$Test.cs"
  if (!$Destination) {$Destination="bin\$Test.exe"}
} else {
  $flags+=@('/target:winexe','/main:Glow.Program')
  if (!$Destination) {$Destination="bin\Weiguang.exe"}
}
$Destination=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot $Destination))
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Destination)) | Out-Null
& $compiler @flags @refs "/out:$Destination" @files
if($LASTEXITCODE -ne 0) {throw "Compilation failed ($LASTEXITCODE)"}
Write-Host "Built $Destination"
