#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Unregisters and removes the Godot Scene & Resource Preview Handler (.tscn, .tres).
#>
param(
    [string]$BinDir = $PSScriptRoot
)

$ErrorActionPreference = "SilentlyContinue"

$Clsid = "{A4D8F2E1-7C3B-4E9A-9D1F-5B6C8E2A3F10}"
$PreviewHandlerIid = "{8895b1c6-b41f-4c1c-a562-0d564250836f}"

foreach ($ext in @(".tscn", ".tres")) {
    $ExtShellexKey = "Registry::HKEY_CLASSES_ROOT\$ext\shellex\$PreviewHandlerIid"
    if (Test-Path $ExtShellexKey) {
        Remove-Item -Path $ExtShellexKey -Recurse -Force
        Write-Host "Removed preview association for $ext." -ForegroundColor Yellow
    }
}

$PreviewHandlersKey = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\PreviewHandlers"
if (Test-Path $PreviewHandlersKey) {
    Remove-ItemProperty -Path $PreviewHandlersKey -Name $Clsid -Force
}

$Candidates = @(
    (Join-Path $BinDir "GodotPreviewHandler.comhost.dll"),
    (Join-Path $BinDir "bin\GodotPreviewHandler.comhost.dll"),
    (Join-Path $BinDir "src\GodotPreviewHandler\bin\x64\Release\net8.0-windows\GodotPreviewHandler.comhost.dll")
)
$ComHostDll = $Candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($ComHostDll) {
    Start-Process -FilePath "regsvr32.exe" -ArgumentList "/u /s `"$ComHostDll`"" -Wait
}

$ClsidKey = "Registry::HKEY_CLASSES_ROOT\CLSID\$Clsid"
if (Test-Path $ClsidKey) {
    Remove-Item -Path $ClsidKey -Recurse -Force
}

Write-Host "Godot Preview Handler has been cleanly uninstalled." -ForegroundColor Green
