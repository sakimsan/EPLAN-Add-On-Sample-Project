<#
.SYNOPSIS
    Baut das Add-in und kopiert es für EPLAN in den Installationsordner (zum Testen ohne MSI).

.DESCRIPTION
    Führt die Unit-Tests aus, veröffentlicht Eplan.EplAddin.*.dll mit ihren Abhängigkeiten und kopiert sie nach

        <InstallRoot>\AddIn\   (Standard: %LOCALAPPDATA%\EPLAN Consulting Sample, derselbe Ordner wie das MSI "nur für mich")

    EPLAN sperrt die Add-in-DLL, solange es läuft. Deshalb wird das Add-in nie aus dem Build-Ordner geladen, und zum
    Kopieren muss EPLAN geschlossen sein; -RestartEplan schließt EPLAN, kopiert und startet es wieder.

    Der Zielordner wird gespiegelt (Dateien, die die neue Version nicht mehr hat, werden entfernt). Das Skript verweigert
    daher einen Ordner, in dem ein anderes EPLAN-Add-in liegt.

    Beim ersten Mal muss das Add-in in EPLAN registriert werden: -Register startet EPLAN dafür (EPLAN geschlossen),
    oder in EPLAN: Datei > Extras > Schnittstellen > API-Add-ins > Laden. EPLAN lädt es danach bei jedem Start.

.PARAMETER Configuration
    Build-Konfiguration (Debug oder Release).

.PARAMETER InstallRoot
    Zielordner.

.PARAMETER RestartEplan
    Schließt ein laufendes EPLAN (wie ein Klick auf sein Schließen-Kreuz), kopiert und startet EPLAN wieder. Schließt
    EPLAN nicht innerhalb von zwei Minuten (z. B. weil ein Dialog offen ist), bricht das Skript ab und EPLAN läuft weiter.

.PARAMETER Register
    Startet EPLAN nach dem Kopieren mit der Registrierung des Add-ins (einmalig nötig; EPLAN muss geschlossen sein).

.PARAMETER SkipTests
    Die Unit-Tests vorher nicht ausführen.

.PARAMETER EplanBinDir
    EPLAN-Bin-Ordner für Build und Start (Standard: die neueste installierte EPLAN-Version).

.PARAMETER EplanVariant
    EPLAN-Variante, die gestartet wird.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -Register
    Erstes Mal: bauen, kopieren, EPLAN starten und das Add-in registrieren.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -RestartEplan
    Neue Version testen, während EPLAN mit dem Add-in läuft.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release',
    [string] $InstallRoot = (Join-Path $env:LOCALAPPDATA 'EPLAN Consulting Sample'),
    [switch] $RestartEplan,
    [switch] $Register,
    [switch] $SkipTests,
    [string] $EplanBinDir,
    [string] $EplanVariant = 'Electric P8'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$assembly = 'Eplan.EplAddin.Consulting.Sample.dll'
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root "artifacts\publish\$Configuration\AddIn"
$addInDir = Join-Path $InstallRoot 'AddIn'
$addIn = Join-Path $addInDir $assembly

# The newest EPLAN 2027+ Bin folder, unless one was given (the same choice as Directory.Build.props).
if (-not $EplanBinDir) {
    $programFiles = if ($env:ProgramW6432) { $env:ProgramW6432 } else { $env:ProgramFiles }
    $newest = Get-ChildItem (Join-Path $programFiles 'EPLAN\Platform') -Directory -ErrorAction SilentlyContinue |
        Where-Object { Test-Path (Join-Path $_.FullName 'Bin\EPLAN.exe') } |
        Sort-Object { $v = $null; if ([version]::TryParse($_.Name, [ref] $v)) { $v } else { [version] '0.0' } } |
        Select-Object -Last 1
    if ($newest) { $EplanBinDir = Join-Path $newest.FullName 'Bin' }
}
$eplanExe = if ($EplanBinDir) { Join-Path $EplanBinDir 'EPLAN.exe' } else { $null }
$buildProperties = @()
if ($EplanBinDir) { $buildProperties += "-p:EplanBinDir=$EplanBinDir" }

# Mirroring removes and replaces files: never do it in a folder that belongs to another add-in.
if (Test-Path $addInDir) {
    $foreign = Get-ChildItem $addInDir -Filter 'Eplan.EplAddin.*.dll' | Where-Object Name -ne $assembly
    if ($foreign) {
        throw "In $addInDir liegt ein anderes EPLAN-Add-in ($($foreign.Name -join ', ')). Wählen Sie einen eigenen Ordner mit -InstallRoot."
    }
}

if (-not $SkipTests) {
    Write-Host 'Unit-Tests laufen ...' -ForegroundColor Cyan
    & dotnet test --solution (Join-Path $root 'Consulting.Sample.slnx') -c $Configuration --nologo @buildProperties
    if ($LASTEXITCODE -ne 0) { throw 'Unit-Tests fehlgeschlagen; es wurde nichts kopiert.' }
}

Write-Host "Veröffentliche das Add-in ($Configuration) ..." -ForegroundColor Cyan
& dotnet publish (Join-Path $root 'src\Consulting.Sample.AddIn\Consulting.Sample.AddIn.csproj') -c $Configuration -o $publish --nologo -v minimal @buildProperties
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish ist fehlgeschlagen (siehe Ausgabe oben).' }

$eplan = @(Get-Process -Name EPLAN -ErrorAction SilentlyContinue)
if ($Register -and $eplan.Count -gt 0 -and -not $RestartEplan) {
    throw 'EPLAN läuft. Zum Registrieren muss EPLAN geschlossen sein (oder zusätzlich -RestartEplan angeben).'
}
if ($RestartEplan -and $eplan.Count -gt 0) {
    Write-Host 'Schließe EPLAN ...' -ForegroundColor Cyan
    $eplan | ForEach-Object { $_.CloseMainWindow() | Out-Null }
    $eplan | Wait-Process -Timeout 120 -ErrorAction SilentlyContinue
    # Never kill EPLAN: open projects are databases, and EPLAN may be waiting for an answer in a dialog.
    if ($eplan | Where-Object { -not $_.HasExited }) {
        throw 'EPLAN hat sich nicht innerhalb von zwei Minuten geschlossen (vielleicht ist ein Dialog offen). Schließen Sie EPLAN und starten Sie das Skript erneut.'
    }
}

Write-Host "Kopiere nach $addInDir ..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $addInDir | Out-Null
# robocopy only rewrites changed files; exit codes below 8 mean success.
& robocopy $publish $addInDir /MIR /NJH /NJS /NFL /NDL /NP /R:2 /W:1 | Out-Null
if ($LASTEXITCODE -ge 8) {
    throw "Kopieren fehlgeschlagen (robocopy $LASTEXITCODE). Hat EPLAN das Add-in geladen? Dann mit -RestartEplan erneut starten."
}
$global:LASTEXITCODE = 0

if ($Register -or ($RestartEplan -and $eplan.Count -gt 0)) {
    if (-not $eplanExe -or -not (Test-Path $eplanExe)) { throw 'EPLAN.exe nicht gefunden. Geben Sie -EplanBinDir an.' }
    $arguments = "/Variant:`"$EplanVariant`""
    if ($Register) { $arguments += " EplApiModuleActionNet /register:`"$addIn`"" }
    Write-Host "Starte EPLAN$(if ($Register) { ' und registriere das Add-in' }) ..." -ForegroundColor Cyan
    Start-Process -FilePath $eplanExe -ArgumentList $arguments
}

Write-Host "Fertig: $addIn" -ForegroundColor Green
if (-not $Register) {
    Write-Host 'Erstes Mal? Dann einmal mit -Register starten (EPLAN geschlossen), damit EPLAN das Add-in lädt.'
}
