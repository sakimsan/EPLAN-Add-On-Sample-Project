<#
.SYNOPSIS
    Prüft, ob auf diesem Computer alles für die Entwicklung des Add-ins vorhanden ist.

.DESCRIPTION
    Prüft und erklärt für jeden fehlenden Punkt, was zu tun ist:
      - .NET SDK 10 (baut das Add-in) und .NET 8 Desktop Runtime (führt die Tests aus)
      - EPLAN Platform 2027 oder neuer (liefert die API, gegen die gebaut wird)
      - Git mit Name und E-Mail-Adresse (für die Commits)
      - ob das Add-in schon für einen Kunden eingerichtet ist (tools\setup-addin.ps1)
    Ändert nichts am Computer. Exit-Code 0, wenn alles Nötige da ist, sonst 1.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\check-environment.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$script:missing = 0

function Write-Check([string] $state, [string] $text, [string] $hint) {
    $color = @{ 'OK' = 'Green'; 'FEHLT' = 'Red'; 'HINWEIS' = 'Yellow' }[$state]
    Write-Host ('[{0,-7}] ' -f $state) -ForegroundColor $color -NoNewline
    Write-Host $text
    if ($hint) { Write-Host "          $hint" -ForegroundColor DarkGray }
    if ($state -eq 'FEHLT') { $script:missing++ }
}

function Test-Command([string] $name) { [bool](Get-Command $name -ErrorAction SilentlyContinue) }

Write-Host ''
Write-Host 'Entwicklungsumgebung für EPLAN-Add-ins' -ForegroundColor Cyan
Write-Host ''

# --- .NET -----------------------------------------------------------------------------------------------------------
if (Test-Command 'dotnet') {
    # global.json pins the SDK band (rollForward latestFeature): the same major and minor version, at least as new.
    $wanted = [version] ((Get-Content (Join-Path $root 'global.json') -Raw | ConvertFrom-Json).sdk.version)
    $sdks = @(& dotnet --list-sdks 2>$null | ForEach-Object { $v = $null; if ([version]::TryParse(($_ -split ' ')[0], [ref] $v)) { $v } })
    $sdk = $sdks | Where-Object { $_.Major -eq $wanted.Major -and $_.Minor -eq $wanted.Minor -and $_ -ge $wanted } | Sort-Object | Select-Object -Last 1
    if ($sdk) { Write-Check 'OK' ".NET SDK $sdk" }
    else { Write-Check 'FEHLT' ".NET SDK $($wanted.Major) (mindestens $wanted)" "Installieren: winget install Microsoft.DotNet.SDK.$($wanted.Major)   (oder https://dotnet.microsoft.com/download)" }

    $desktop8 = @(& dotnet --list-runtimes 2>$null) | Where-Object { $_ -match '^Microsoft\.WindowsDesktop\.App 8\.' } | Select-Object -Last 1
    if ($desktop8) { Write-Check 'OK' (($desktop8 -split ' \[')[0]) }
    else { Write-Check 'FEHLT' '.NET 8 Desktop Runtime' 'Installieren: winget install Microsoft.DotNet.DesktopRuntime.8   (EPLAN 2027 bringt sie meist schon mit)' }
}
else {
    Write-Check 'FEHLT' '.NET SDK' 'Installieren: winget install Microsoft.DotNet.SDK.10   (danach VS Code neu starten)'
}

# --- EPLAN ----------------------------------------------------------------------------------------------------------
$programFiles = if ($env:ProgramW6432) { $env:ProgramW6432 } else { $env:ProgramFiles }
$platformRoot = Join-Path $programFiles 'EPLAN\Platform'
$platforms = @()
if (Test-Path $platformRoot) {
    $platforms = @(Get-ChildItem $platformRoot -Directory |
        Where-Object { Test-Path (Join-Path $_.FullName 'Bin\Eplan.EplApi.AFNetu.dll') } |
        ForEach-Object { $v = $null; if ([version]::TryParse($_.Name, [ref] $v)) { [pscustomobject]@{ Version = $v; Path = $_.FullName } } } |
        Sort-Object Version)
}
$supported = @($platforms | Where-Object { $_.Version.Major -ge 2027 })
if ($supported.Count -gt 0) {
    $newest = $supported[-1]
    Write-Check 'OK' "EPLAN Platform $($newest.Version) (gebaut wird gegen $($newest.Path)\Bin)"
    if ($supported.Count -gt 1) {
        Write-Check 'HINWEIS' "Mehrere EPLAN-Versionen installiert: $(($supported | ForEach-Object { $_.Version }) -join ', ')" 'Gebaut wird gegen die neueste. Eine andere: dotnet build -p:EplanBinDir="<Ordner>\Bin"'
    }
}
elseif ($platforms.Count -gt 0) {
    Write-Check 'FEHLT' "EPLAN Platform 2027 (gefunden: $(($platforms | ForEach-Object { $_.Version }) -join ', '))" 'Das Add-in nutzt die .NET-8-API von EPLAN 2027. Installieren Sie EPLAN 2027 oder neuer.'
}
else {
    Write-Check 'FEHLT' 'EPLAN Platform 2027' "Nicht gefunden unter $platformRoot. Ohne EPLAN kann das Add-in nicht gebaut werden."
}

# --- Git ------------------------------------------------------------------------------------------------------------
if (Test-Command 'git') {
    Write-Check 'OK' ((& git --version) -replace '^git version ', 'Git ')
    $name = (& git -C $root config user.name 2>$null)
    $email = (& git -C $root config user.email 2>$null)
    if ($name -and $email) { Write-Check 'OK' "Git-Autor: $name <$email>" }
    else {
        Write-Check 'FEHLT' 'Git-Autor (Name und E-Mail für die Commits)' 'Einmalig: git config --global user.name "Vorname Nachname"   und   git config --global user.email "name@eplan.de"'
    }
    if (-not (Test-Path (Join-Path $root '.git'))) {
        Write-Check 'HINWEIS' 'Dieser Ordner ist noch kein Git-Repository (z. B. als ZIP heruntergeladen).' 'tools\setup-addin.ps1 legt es beim Einrichten an.'
    }
}
else {
    Write-Check 'FEHLT' 'Git' 'Installieren: winget install Git.Git   (danach VS Code neu starten)'
}

# --- Claude Code ----------------------------------------------------------------------------------------------------
if (Test-Command 'claude') { Write-Check 'OK' 'Claude Code (Kommandozeile)' }
else { Write-Check 'HINWEIS' 'Claude Code nicht als Kommandozeile gefunden.' 'In VS Code genügt die Erweiterung "Claude Code". Siehe docs\01-erste-schritte.md.' }

# --- Add-in ---------------------------------------------------------------------------------------------------------
# The template's action name is split so that tools\setup-addin.ps1 does not replace it in this line.
$templateAction = 'Consulting' + 'Sample'
$addInInfo = Get-ChildItem (Join-Path $root 'src') -Recurse -Filter 'AddInInfo.cs' | Select-Object -First 1
if (-not $addInInfo) {
    Write-Check 'FEHLT' 'src\*\AddInInfo.cs nicht gefunden' 'Ist das der richtige Ordner?'
}
elseif (Select-String -Path $addInInfo.FullName -SimpleMatch "ActionName = `"$templateAction`"" -Quiet) {
    Write-Check 'HINWEIS' 'Das Add-in ist noch nicht für einen Kunden eingerichtet (Name "Sample").' 'In Claude Code: "Richte das Add-in für den Kunden <Kunde> ein."   oder: powershell -NoProfile -ExecutionPolicy Bypass -File tools\setup-addin.ps1 -Name <Kunde>'
}
else {
    $product = (Select-String -Path $addInInfo.FullName -Pattern 'ProductName = "([^"]+)"').Matches[0].Groups[1].Value
    Write-Check 'OK' "Add-in eingerichtet: $product"
}

Write-Host ''
if ($script:missing -gt 0) {
    Write-Host "$($script:missing) Punkt(e) fehlen. Bitte wie angegeben beheben und das Skript erneut starten." -ForegroundColor Red
    exit 1
}

Write-Host 'Alles bereit.' -ForegroundColor Green
exit 0
