<#
.SYNOPSIS
    Macht aus der Vorlage ein eigenes Add-in für einen Kunden (einmalig, direkt nach dem Forken oder Herunterladen).

.DESCRIPTION
    EPLAN lädt alle Add-ins in einen Prozess. Damit ein Add-in neben anderen Add-ins aus derselben Vorlage laufen und
    installiert werden kann, braucht es überall eigene Namen. Dieses Skript vergibt sie in einem Schritt:

        Vorlage                                  wird zu (Beispiel -Name MusterAnlagenbau -DisplayName "Muster Anlagenbau")
        Eplan.EplAddin.Consulting.Sample.dll     Eplan.EplAddin.Consulting.MusterAnlagenbau.dll  (Assembly, die EPLAN lädt)
        Consulting.Sample.*                      Consulting.MusterAnlagenbau.*                   (Projekte, Ordner, Namespaces)
        ConsultingSample                         ConsultingMusterAnlagenbau                      (EPLAN-Action)
        EPLAN Consulting Sample                  EPLAN Consulting Muster Anlagenbau              (Produkt, Ordner, Startmenü)
        Registerkarte "Consulting Sample"        -TabName, Standard "Consulting Muster Anlagenbau"
        UpgradeCode des MSI                      eine neue, eigene GUID

    Danach ersetzt es README.md durch die README des Add-ins, löscht alte Build-Ausgaben, baut, testet und legt einen
    Git-Commit an. Ist der Ordner noch kein Git-Repository (ZIP heruntergeladen), wird es angelegt.

    Das Skript ändert nichts, wenn eine Voraussetzung fehlt (Git-Autor, uncommittete Änderungen, schon eingerichtet).

.PARAMETER Name
    Kurzname des Add-ins in PascalCase, nur Buchstaben und Ziffern, z. B. MusterAnlagenbau, MuellerTechnik.
    Er steckt in Dateinamen, Namespaces und der EPLAN-Action.

.PARAMETER DisplayName
    Name für Menschen (Produkt, Ordner, Startmenü), z. B. "Muster Anlagenbau". Standard: -Name.

.PARAMETER TabName
    Name der eigenen Registerkarte im EPLAN-Menüband. Standard: "Consulting <DisplayName>". Muss sich von den
    Registerkarten aller anderen Add-ins unterscheiden.

.PARAMETER Status
    Zeigt nur an, wie das Add-in heißt (oder dass es noch die Vorlage ist); ändert nichts.

.PARAMETER DryRun
    Zeigt, was geändert würde, ohne etwas zu ändern.

.PARAMETER NoCommit
    Legt keinen Git-Commit an.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\setup-addin.ps1 -Name MusterAnlagenbau -DisplayName "Muster Anlagenbau"

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File tools\setup-addin.ps1 -Name MuellerTechnik -DisplayName "Müller Technik" -TabName "Seitenwerkzeuge"
#>
[CmdletBinding(DefaultParameterSetName = 'Setup')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Setup', Position = 0)]
    [string] $Name,
    [Parameter(ParameterSetName = 'Setup')]
    [string] $DisplayName,
    [Parameter(ParameterSetName = 'Setup')]
    [string] $TabName,
    [Parameter(ParameterSetName = 'Setup')]
    [switch] $DryRun,
    [Parameter(ParameterSetName = 'Setup')]
    [switch] $NoCommit,
    [Parameter(Mandatory, ParameterSetName = 'Status')]
    [switch] $Status
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$self = $MyInvocation.MyCommand.Path

# The template's names. This script is never processed by itself, so they stay as they are here.
$template = @{
    Product = 'EPLAN Consulting Sample'
    Tab     = 'Consulting Sample'
    Dotted  = 'Consulting.Sample'
    Action  = 'ConsultingSample'
    Dashed  = 'Consulting-Sample'
    Lower   = 'consulting-sample'
}

# --- Helpers --------------------------------------------------------------------------------------------------------

function Get-AddInInfo {
    $file = Get-ChildItem (Join-Path $root 'src') -Recurse -Filter 'AddInInfo.cs' | Select-Object -First 1
    if (-not $file) { throw "src\*\AddInInfo.cs nicht gefunden. Liegt das Skript im Ordner tools des Add-ins?" }
    $text = [System.IO.File]::ReadAllText($file.FullName)
    $value = { param($key) ([regex]::Match($text, "$key = `"([^`"]*)`"")).Groups[1].Value }
    $wxs = Get-ChildItem (Join-Path $root 'installer') -Filter 'Package.wxs' | Select-Object -First 1
    $upgrade = if ($wxs) { ([regex]::Match([System.IO.File]::ReadAllText($wxs.FullName), 'UpgradeCode="([^"]+)"')).Groups[1].Value } else { '' }
    [pscustomobject]@{
        IsTemplate  = (& $value 'ActionName') -ceq $template.Action
        ProductName = & $value 'ProductName'
        TabName     = & $value 'RibbonTabName'
        ActionName  = & $value 'ActionName'
        AddInFile   = & $value 'AddInFileName'
        UpgradeCode = $upgrade
    }
}

function Invoke-Git([string[]] $arguments) {
    # Windows PowerShell 5.1 turns every line a native program writes to a redirected stderr into an error; git writes
    # harmless notes there (line endings), so only its exit code counts.
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & git -C $root -c core.safecrlf=false @arguments 2>&1 | ForEach-Object { "$_" }
    }
    finally {
        $ErrorActionPreference = $previous
    }
    if ($LASTEXITCODE -ne 0) { throw "git $($arguments -join ' ') ist fehlgeschlagen: $output" }
    $output
}

# Text in an RTF file: backslash and braces escaped, characters beyond ASCII as \'xx of code page 1252 (umlauts).
function ConvertTo-Rtf([string] $text) {
    $cp1252 = [System.Text.Encoding]::GetEncoding(1252)
    $result = New-Object System.Text.StringBuilder
    foreach ($char in $text.ToCharArray()) {
        if ($char -eq '\' -or $char -eq '{' -or $char -eq '}') { [void] $result.Append('\').Append($char) }
        elseif ([int] $char -lt 128) { [void] $result.Append($char) }
        else { [void] $result.Append(("\'{0:x2}" -f $cp1252.GetBytes([string] $char)[0])) }
    }
    $result.ToString()
}

# The text files of the repository (tracked by git, or all files outside build output without git).
function Get-TextFiles {
    $extensions = '.cs', '.csproj', '.wixproj', '.props', '.targets', '.slnx', '.wxs', '.rtf', '.json', '.md', '.ps1', '.yml', '.yaml', '.txt', '.editorconfig', '.gitattributes', '.gitignore'
    if (Test-Path (Join-Path $root '.git')) {
        $files = Invoke-Git @('ls-files') | ForEach-Object { Join-Path $root ($_ -replace '/', '\') }
    }
    else {
        $files = Get-ChildItem $root -Recurse -File -Force |
            Where-Object { $_.FullName -notmatch '\\(\.git|bin|obj|artifacts|\.vs)\\' } |
            ForEach-Object { $_.FullName }
    }
    $files | Where-Object { (Test-Path $_) -and ($extensions -contains [System.IO.Path]::GetExtension($_).ToLowerInvariant() -or $extensions -contains [System.IO.Path]::GetFileName($_)) -and $_ -ne $self }
}

# --- Status ---------------------------------------------------------------------------------------------------------

$info = Get-AddInInfo
if ($Status) {
    if ($info.IsTemplate) {
        Write-Host 'Das ist noch die Vorlage (Name "Sample"). Einrichten mit: tools\setup-addin.ps1 -Name <Kunde>' -ForegroundColor Yellow
    }
    else {
        Write-Host "Add-in:        $($info.ProductName)" -ForegroundColor Green
    }
    Write-Host "Registerkarte: $($info.TabName)"
    Write-Host "EPLAN-Action:  $($info.ActionName)"
    Write-Host "Assembly:      $($info.AddInFile)"
    Write-Host "UpgradeCode:   $($info.UpgradeCode)"
    exit 0
}

# --- Check the input ------------------------------------------------------------------------------------------------

if ($Name -cnotmatch '^[A-Z][A-Za-z0-9]{1,39}$') {
    throw "-Name '$Name' muss mit einem Großbuchstaben beginnen und darf nur Buchstaben (ohne Umlaute) und Ziffern enthalten, z. B. MusterAnlagenbau."
}
if ($Name -ieq 'Sample') { throw '-Name darf nicht "Sample" sein (das ist der Name der Vorlage).' }
if (-not $DisplayName) { $DisplayName = $Name }
if (-not $TabName) { $TabName = "Consulting $DisplayName" }
# Letters (also umlauts), digits, spaces and . _ ( ) - only: these names go into XML, C#, RTF and folder names unescaped.
$allowed = '^[\p{L}\p{N}][\p{L}\p{N} ._()-]{0,38}[\p{L}\p{N})]$'
if ($DisplayName -notmatch $allowed) { throw "-DisplayName '$DisplayName' darf nur Buchstaben, Ziffern, Leerzeichen und . _ ( ) - enthalten (2 bis 40 Zeichen)." }
if ($TabName -notmatch $allowed) { throw "-TabName '$TabName' darf nur Buchstaben, Ziffern, Leerzeichen und . _ ( ) - enthalten (2 bis 40 Zeichen)." }
if ($TabName -eq 'Consulting') { throw '-TabName "Consulting" allein ist zu allgemein, andere Add-ins verwenden diese Registerkarte. Wählen Sie eine eigene.' }

if (-not $info.IsTemplate) {
    throw "Das Add-in ist bereits eingerichtet ($($info.ProductName), Registerkarte '$($info.TabName)'). Ein eingerichtetes Add-in wird nie umbenannt: EPLAN würde die Registrierung verlieren und die Benutzer ihre Einstellungen."
}

$values = [ordered]@{
    Product = "EPLAN Consulting $DisplayName"
    Tab     = $TabName
    Dotted  = "Consulting.$Name"
    Action  = "Consulting$Name"
    Dashed  = "Consulting-$Name"
    Lower   = "consulting-$($Name.ToLowerInvariant())"
}
$upgradeCode = [guid]::NewGuid().ToString().ToUpperInvariant()

Write-Host ''
Write-Host 'Neues Add-in:' -ForegroundColor Cyan
Write-Host "  Produkt:        $($values.Product)"
Write-Host "  Registerkarte:  $($values.Tab)"
Write-Host "  EPLAN-Action:   $($values.Action)"
Write-Host "  Assembly:       Eplan.EplAddin.$($values.Dotted).dll"
Write-Host "  Projekte:       src\$($values.Dotted).*"
Write-Host "  Installer:      EPLAN-$($values.Dashed)-<version>.msi, UpgradeCode $upgradeCode"
Write-Host ''

# --- Preconditions: nothing is changed unless all of them hold --------------------------------------------------------

$isRepository = Test-Path (Join-Path $root '.git')
if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'Git ist nicht installiert (winget install Git.Git).' }
$author = (& git -C $root config user.name 2>$null)
$email = (& git -C $root config user.email 2>$null)
if (-not $NoCommit -and -not ($author -and $email)) {
    throw 'Git kennt Ihren Namen noch nicht. Einmalig: git config --global user.name "Vorname Nachname"  und  git config --global user.email "name@eplan.de"'
}
if ($isRepository -and -not $DryRun -and (Invoke-Git @('status', '--porcelain'))) {
    throw 'Es gibt uncommittete Änderungen. Committen oder verwerfen Sie sie zuerst, damit das Einrichten ein sauberer eigener Commit wird.'
}

# --- Replace the names in every text file --------------------------------------------------------------------------

$utf8 = New-Object System.Text.UTF8Encoding($false)
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
$changed = 0
foreach ($file in Get-TextFiles) {
    $bytes = [System.IO.File]::ReadAllBytes($file)
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [System.IO.File]::ReadAllText($file)
    $rtf = [System.IO.Path]::GetExtension($file) -eq '.rtf'

    # First every template name becomes a marker, then every marker its new name: a new name that contains a template
    # name (e.g. a display name with "Sample" in it) is never replaced a second time.
    $result = $text
    foreach ($key in $values.Keys) { $result = $result.Replace($template[$key], "<<$key>>") }
    foreach ($key in $values.Keys) { $result = $result.Replace("<<$key>>", $(if ($rtf) { ConvertTo-Rtf $values[$key] } else { $values[$key] })) }
    $result = [regex]::Replace($result, 'UpgradeCode="[0-9A-Fa-f-]{36}"', "UpgradeCode=`"$upgradeCode`"")

    if ($result -cne $text) {
        $changed++
        $relative = $file.Substring($root.Length + 1)
        if ($DryRun) { Write-Host "  würde ändern: $relative" -ForegroundColor DarkGray }
        else { [System.IO.File]::WriteAllText($file, $result, $(if ($hasBom) { $utf8Bom } else { $utf8 })) }
    }
}
Write-Host "$changed Dateien $(if ($DryRun) { 'würden geändert' } else { 'geändert' })." -ForegroundColor Cyan

# --- Rename files and folders (deepest first, so a folder is renamed after its content) ----------------------------

$renames = @(Get-ChildItem $root -Recurse -Force |
    Where-Object { $_.Name -clike "*$($template.Dotted)*" -and $_.FullName -notmatch '\\(\.git|bin|obj|artifacts|\.vs)(\\|$)' } |
    Sort-Object { $_.FullName.Length } -Descending)
foreach ($item in $renames) {
    $newName = $item.Name.Replace($template.Dotted, $values.Dotted)
    $relative = $item.FullName.Substring($root.Length + 1)
    if ($DryRun) { Write-Host "  würde umbenennen: $relative -> $newName" -ForegroundColor DarkGray; continue }
    $parent = Split-Path $relative -Parent
    $newRelative = if ($parent) { Join-Path $parent $newName } else { $newName }
    if ($isRepository) { Invoke-Git @('mv', $relative, $newRelative) | Out-Null }
    else { Rename-Item -LiteralPath $item.FullName -NewName $newName }
}
Write-Host "$($renames.Count) Dateien und Ordner $(if ($DryRun) { 'würden umbenannt' } else { 'umbenannt' })." -ForegroundColor Cyan

if ($DryRun) {
    Write-Host 'Probelauf: es wurde nichts geändert.' -ForegroundColor Yellow
    exit 0
}

# --- README of the add-in -------------------------------------------------------------------------------------------

$readmeTemplate = Join-Path $root 'tools\templates\README.md'
if (Test-Path $readmeTemplate) {
    if ($isRepository) {
        # -f: the template's README was just changed by the renaming above; it is replaced anyway.
        Invoke-Git @('rm', '-q', '-f', 'README.md') | Out-Null
        Invoke-Git @('mv', 'tools/templates/README.md', 'README.md') | Out-Null
    }
    else {
        Move-Item -LiteralPath $readmeTemplate -Destination (Join-Path $root 'README.md') -Force
    }
    if (Test-Path (Join-Path $root 'tools\templates')) {
        if (-not (Get-ChildItem (Join-Path $root 'tools\templates') -Force)) { Remove-Item (Join-Path $root 'tools\templates') }
    }
    Write-Host 'README.md ist jetzt die README des Add-ins (die Anleitung bleibt in docs\).' -ForegroundColor Cyan
}

# --- Build output of the old names goes, then build and test the new add-in ------------------------------------------

Get-ChildItem $root -Recurse -Directory -Force |
    Where-Object { $_.Name -in 'bin', 'obj' -and $_.FullName -notmatch '\\\.git\\' } |
    Sort-Object { $_.FullName.Length } -Descending |
    ForEach-Object { Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction SilentlyContinue }
if (Test-Path (Join-Path $root 'artifacts')) { Remove-Item (Join-Path $root 'artifacts') -Recurse -Force }

$solution = Get-ChildItem $root -Filter '*.slnx' | Select-Object -First 1
Write-Host "Baue und teste $($solution.Name) ..." -ForegroundColor Cyan
& dotnet build $solution.FullName --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Der Build ist fehlgeschlagen (siehe oben). Die Umbenennung ist erfolgt, aber noch nicht committet.' }
& dotnet test --solution $solution.FullName --nologo
if ($LASTEXITCODE -ne 0) { throw 'Die Tests sind fehlgeschlagen (siehe oben). Die Umbenennung ist erfolgt, aber noch nicht committet.' }

# --- Commit ---------------------------------------------------------------------------------------------------------

if (-not $NoCommit) {
    if (-not $isRepository) {
        Invoke-Git @('init', '-q', '-b', 'main') | Out-Null
        Write-Host 'Git-Repository angelegt.' -ForegroundColor Cyan
    }
    $message = @"
chore: set up the add-in for $DisplayName

Turns the template into the add-in $($values.Product). Every name EPLAN
and Windows Installer use to tell add-ins apart is the add-in's own, so
it can be installed beside other add-ins made from the template:

- assembly Eplan.EplAddin.$($values.Dotted).dll
- EPLAN action $($values.Action)
- ribbon tab "$($values.Tab)"
- folders "$($values.Product)" for installation, settings and logs
- the upgrade code $upgradeCode of the MSI package

README.md now describes the add-in; the guide stays in docs.
"@
    $messageFile = [System.IO.Path]::GetTempFileName()
    try {
        [System.IO.File]::WriteAllText($messageFile, $message.Replace("`r`n", "`n"), $utf8)
        Invoke-Git @('add', '-A') | Out-Null
        Invoke-Git @('commit', '-q', '-F', $messageFile) | Out-Null
    }
    finally {
        Remove-Item $messageFile -ErrorAction SilentlyContinue
    }
    Write-Host "Commit angelegt: $((Invoke-Git @('log', '-1', '--format=%h %s')))" -ForegroundColor Cyan
}

Write-Host ''
Write-Host "Fertig: $($values.Product) ist eingerichtet." -ForegroundColor Green
Write-Host 'Nächster Schritt: in Claude Code die erste eigene Funktion beschreiben ("Neue Funktion: ...", siehe README).'
