[CmdletBinding()]
param(
    [string]$FrostyDir,
    [string]$PresentMon,
    [string]$FrameworkDir = (Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'),
    [string]$DotNet = 'dotnet',
    [switch]$TestOnly
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$dist = Join-Path $PSScriptRoot 'artifacts'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
if (!(Test-Path "$FrameworkDir\mscorlib.dll")) { throw 'Install the .NET Framework 4.8 Developer Pack or pass -FrameworkDir.' }
$sdk = & $DotNet --list-sdks | Where-Object { $_ -match '^8\.0\.\d+ \[' } | Select-Object -Last 1
if (!$sdk -or $sdk -notmatch '^(\S+) \[(.+)\]$') { throw 'Install the .NET 8 SDK.' }
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$base = @('/nologo','/noconfig','/nostdlib','/platform:x64','/optimize+','/deterministic','/codepage:65001')
foreach ($lib in 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms') {
    $base += "/reference:$FrameworkDir\$lib.dll"
}
function Build-TelemetryTarget([string]$name,[string[]]$options) {
    & $DotNet $csc @base "/out:$dist\$name" @options
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed for $name" }
}
Push-Location $PSScriptRoot
try {
    Build-TelemetryTarget 'VerifyRates.exe' @('tests\VerifyRates.cs','src\Overlay\FrameCapture.cs')
    Build-TelemetryTarget 'VerifyPreferences.exe' @('tests\VerifyPreferences.cs','src\OverlayPreferences.cs')
    foreach ($test in 'VerifyRates','VerifyPreferences') {
        & "$dist\$test.exe"
        if ($LASTEXITCODE -ne 0) { throw "$test failed" }
    }
    if ($TestOnly) { return }
    $pm = "$dist\PresentMon.exe"
    $expected = 'B2A706BC6AD475749E3B7E3409263AA1E6906D45BDCF993F6DBC0F660188F1AF'
    if (!$PresentMon) {
        if (!(Test-Path $pm)) {
            $url = 'https://github.com/GameTechDev/PresentMon/releases/download/v2.6.0/PresentMon-2.6.0-x64.exe'
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $pm
        }
        $PresentMon = $pm
    }
    if ((Get-FileHash -LiteralPath $PresentMon -Algorithm SHA256).Hash -ne $expected) { throw 'Expected Intel PresentMon 2.6.0 x64. Check the file and remove any incomplete download.' }
    if ((Resolve-Path -LiteralPath $PresentMon).Path -ne $pm) { Copy-Item -LiteralPath $PresentMon -Destination $pm }
    Copy-Item 'third-party\PresentMon-LICENSE.txt' $dist
    $overlay = 'Battlefront II Telemetry.exe'
    Build-TelemetryTarget $overlay @('/target:winexe','src\Overlay\RadeonHotspot.cs','src\Overlay\FrameCapture.cs','src\Overlay\Overlay.cs','src\OverlayPreferences.cs','src\Overlay\LayeredSurface.cs','src\Overlay\TelemetryCard.cs','src\Overlay\TelemetrySettings.cs','src\Overlay\QuickAppearance.cs','src\Overlay\FrostyAppearance.cs')
    if ($FrostyDir) {
        $plugin = @('/target:library','src\OverlayPreferences.cs','src\Plugin\*.cs','/resource:src\Plugin\TelemetrySettingsDialog.js,TelemetrySettingsDialog')
        foreach ($lib in 'PresentationCore','PresentationFramework','WindowsBase','System.Xaml','System.Web.Extensions') {
            $plugin += "/reference:$FrameworkDir\$lib.dll"
        }
        foreach ($lib in 'FrostyCore','FrostySdk','Microsoft.Web.WebView2.Core','Microsoft.Web.WebView2.Wpf') {
            $plugin += "/reference:$FrostyDir\$lib.dll"
        }
        foreach ($resource in $overlay,'PresentMon.exe','PresentMon-LICENSE.txt') {
            $plugin += "/resource:$dist\$resource,$resource"
        }
        Build-TelemetryTarget 'AmdTelemetryPlugin.dll' $plugin
    }
    Write-Host "Built in $dist"
} finally { Pop-Location }
