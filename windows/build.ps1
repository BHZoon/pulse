#requires -Version 7.3
param([switch]$Installer)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Push-Location $PSScriptRoot
try {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $compiler /nologo /target:winexe /win32icon:Pulse.ico /r:System.Web.Extensions.dll /r:System.Security.dll /out:Pulse.exe *.cs
    if ($Installer) { ISCC.exe Pulse.iss }
} finally { Pop-Location }
