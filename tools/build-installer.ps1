<#
.SYNOPSIS
    Baut den MSI-Installer des Add-ins (EPLAN Consulting Sample).

.DESCRIPTION
    1. Prüft, dass das Add-in eingerichtet ist (tools\setup-addin.ps1): ein Installer mit den Namen und dem
       UpgradeCode der Vorlage würde beim Kunden andere Add-ins aus derselben Vorlage ersetzen.
    2. Führt die Unit-Tests aus (überspringen mit -SkipTests).
    3. Veröffentlicht in einen Staging-Ordner mit dem Layout der Installation:
           AddIn\   das Add-in, das EPLAN lädt (Eplan.EplAddin.*.dll und Consulting.*.Core.dll)
           Tools\   das Registrierungsprogramm Consulting.*.Register.exe
       Debug-Symbole und XML-Dokumentation werden weggelassen.
    4. Baut installer\*.wixproj (WiX 5, aus NuGet) nach artifacts\installer.

    Die Version kommt aus Directory.Build.props (<Version>), außer -Version ist angegeben. Eine neue Version braucht
    eine höhere Nummer (major.minor.patch), sonst ersetzt Windows Installer die installierte nicht.

.PARAMETER Version
    Produktversion (major.minor.patch), z. B. 1.1.0.

.PARAMETER EplanBinDir
    EPLAN-Bin-Ordner, gegen dessen API gebaut wird (Standard: die neueste installierte EPLAN-Version).

.PARAMETER SkipTests
    Die Unit-Tests vorher nicht ausführen.

.PARAMETER AllowTemplate
    Baut auch, wenn das Add-in noch die Namen der Vorlage trägt. Nur zum Testen der Vorlage selbst, nie für Kunden.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\build-installer.ps1
    Erzeugt artifacts\installer\EPLAN-Consulting-Sample-<version>.msi.
#>
[CmdletBinding()]
param(
    [string] $Version,
    [string] $EplanBinDir,
    [switch] $SkipTests,
    [switch] $AllowTemplate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'artifacts\installer'
$staging = Join-Path $output 'staging'
$solution = Join-Path $root 'Consulting.Sample.slnx'

# --- 1. Eingerichtet? ---------------------------------------------------------------------------------------------
# The template's action name is split so that tools\setup-addin.ps1 does not replace it in this line.
$templateAction = 'Consulting' + 'Sample'
$addInInfo = Join-Path $root 'src\Consulting.Sample.Core\AddInInfo.cs'
if (-not $AllowTemplate -and (Select-String -Path $addInInfo -SimpleMatch "ActionName = `"$templateAction`"" -Quiet)) {
    throw ('Das Add-in trägt noch die Namen der Vorlage ("Sample"). Richten Sie es zuerst für den Kunden ein: ' +
        'powershell -NoProfile -ExecutionPolicy Bypass -File tools\setup-addin.ps1 -Name <Kunde>  (in Claude Code: "Richte das Add-in für den Kunden <Kunde> ein.")')
}

# --- Version --------------------------------------------------------------------------------------------------------
if (-not $Version) {
    $Version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).SelectSingleNode('//Version').InnerText
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Die Version '$Version' muss die Form major.minor.patch haben (z. B. 1.2.0)." }

$buildProperties = @("-p:Version=$Version")
if ($EplanBinDir) { $buildProperties += "-p:EplanBinDir=$EplanBinDir" }

function Invoke-Dotnet([string[]] $arguments) {
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($arguments[0]) ist fehlgeschlagen (siehe Ausgabe oben)." }
}

function Publish([string] $project, [string] $target) {
    Write-Host "Veröffentliche $project ..." -ForegroundColor Cyan
    Invoke-Dotnet (@('publish', (Join-Path $root $project), '-c', 'Release', '-o', $target, '--nologo', '-v', 'minimal') + $buildProperties)
}

# --- 2. Tests -------------------------------------------------------------------------------------------------------
if (-not $SkipTests) {
    Write-Host 'Unit-Tests laufen ...' -ForegroundColor Cyan
    Invoke-Dotnet (@('test', '--solution', $solution, '-c', 'Release', '--nologo') + $buildProperties)
}

# --- 3. Staging -----------------------------------------------------------------------------------------------------
if (Test-Path $staging) { Remove-Item -Recurse -Force $staging }
Publish 'src\Consulting.Sample.AddIn\Consulting.Sample.AddIn.csproj' (Join-Path $staging 'AddIn')
Publish 'src\Consulting.Sample.Register\Consulting.Sample.Register.csproj' (Join-Path $staging 'Tools')
Get-ChildItem $staging -Recurse -File -Include '*.pdb', '*.xml' | Remove-Item -Force

# The EPLAN API must never be shipped: EPLAN brings its own, and a second copy breaks the add-in.
$eplanCopies = Get-ChildItem $staging -Recurse -File -Filter 'Eplan.EplApi.*'
if ($eplanCopies) { throw "EPLAN-API-Dateien im Installer gefunden ($($eplanCopies.Name -join ', ')). Sie dürfen nicht mit ausgeliefert werden." }

# --- 4. MSI ---------------------------------------------------------------------------------------------------------
Write-Host "Baue MSI $Version ..." -ForegroundColor Cyan
$wixProject = Get-ChildItem (Join-Path $root 'installer') -Filter '*.wixproj' | Select-Object -First 1
$wixArguments = @('build', $wixProject.FullName, '-c', 'Release', '--nologo', '-v', 'minimal',
    "-p:ProductVersion=$Version", "-p:StagingDir=$staging", '-o', $output)
try {
    Invoke-Dotnet $wixArguments
}
catch {
    # MSI validation occasionally cannot open the fresh database while a virus scanner still holds it (WIX0301).
    Write-Warning 'Der MSI-Bau ist fehlgeschlagen; neuer Versuch in 10 Sekunden ...'
    Start-Sleep -Seconds 10
    Invoke-Dotnet $wixArguments
}

$msi = Join-Path $output "EPLAN-Consulting-Sample-$Version.msi"
if (-not (Test-Path $msi)) { throw "Das MSI wurde nicht erzeugt ($msi)." }
$size = [math]::Round((Get-Item $msi).Length / 1KB)
Write-Host ''
Write-Host "Installer: $msi ($size KB)" -ForegroundColor Green
Write-Host '  Interaktiv: Doppelklick ("Installieren" = nur für mich, "Erweitert" = alle Benutzer, nur Administratoren).'
Write-Host '  Still (IT): msiexec /i <msi> /qn MSIINSTALLPERUSER=1 (aktueller Benutzer) oder ALLUSERS=1 (alle Benutzer);'
Write-Host '  danach registriert jeder Benutzer das Add-in einmal über den Startmenü-Eintrag.'
