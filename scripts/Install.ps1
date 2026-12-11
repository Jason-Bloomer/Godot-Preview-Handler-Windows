#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Installs and registers the Godot Scene & Resource Preview Handler (.tscn, .tres) for Windows Explorer.
#>
param(
    [string]$BinDir = $PSScriptRoot
)

$ErrorActionPreference = "Stop"

$Clsid = "{A4D8F2E1-7C3B-4E9A-9D1F-5B6C8E2A3F10}"
$PreviewHandlerIid = "{8895b1c6-b41f-4c1c-a562-0d564250836f}"
$PrevHostAppId64 = "{6d2b5079-2f0b-48dd-ab7f-97cec514d30b}"
$DisplayName = "Godot Scene & Resource Preview Handler"

$Candidates = @(
    (Join-Path $BinDir "GodotPreviewHandler.comhost.dll"),
    (Join-Path $BinDir "bin\GodotPreviewHandler.comhost.dll"),
    (Join-Path $BinDir "src\GodotPreviewHandler\bin\x64\Release\net8.0-windows\GodotPreviewHandler.comhost.dll"),
    (Join-Path $BinDir "src\GodotPreviewHandler\bin\Release\net8.0-windows\GodotPreviewHandler.comhost.dll")
)

$ComHostDll = $Candidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $ComHostDll) {
    Write-Host "ERROR: Could not find GodotPreviewHandler.comhost.dll." -ForegroundColor Red
    Write-Host "Make sure you downloaded a built release ZIP or ran 'dotnet build -c Release -p:Platform=x64'." -ForegroundColor Yellow
    exit 1
}

Write-Host "Found COM Host DLL: $ComHostDll" -ForegroundColor Cyan

Write-Host "Registering COM server..." -ForegroundColor Cyan
$regProc = Start-Process -FilePath "regsvr32.exe" -ArgumentList "/s `"$ComHostDll`"" -Wait -PassThru
if ($regProc.ExitCode -ne 0) {
    throw "regsvr32 failed with exit code $($regProc.ExitCode)."
}

$ClsidKey = "Registry::HKEY_CLASSES_ROOT\CLSID\$Clsid"
New-Item -Path $ClsidKey -Force | Out-Null
Set-ItemProperty -Path $ClsidKey -Name "(Default)" -Value $DisplayName
Set-ItemProperty -Path $ClsidKey -Name "DisplayName" -Value $DisplayName
Set-ItemProperty -Path $ClsidKey -Name "AppID" -Value $PrevHostAppId64

$PreviewHandlersKey = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\PreviewHandlers"
New-Item -Path $PreviewHandlersKey -Force | Out-Null
Set-ItemProperty -Path $PreviewHandlersKey -Name $Clsid -Value $DisplayName

foreach ($ext in @(".tscn", ".tres")) {
    $ExtShellexKey = "Registry::HKEY_CLASSES_ROOT\$ext\shellex\$PreviewHandlerIid"
    New-Item -Path $ExtShellexKey -Force | Out-Null
    Set-ItemProperty -Path $ExtShellexKey -Name "(Default)" -Value $Clsid
    Write-Host "Associated $ext with Godot Preview Handler." -ForegroundColor Green
}

Write-Host ""
Write-Host "SUCCESS! Godot Preview Handler is installed." -ForegroundColor Green
Write-Host "Open Windows Explorer, press Alt+P to enable the Preview Pane, and click any .tscn or .tres file!" -ForegroundColor Cyan
