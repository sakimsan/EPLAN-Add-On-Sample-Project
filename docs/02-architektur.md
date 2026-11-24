# 2 · Architektur

Wie ein Add-in aus dieser Vorlage aufgebaut ist und warum. Für die tägliche Arbeit müssen Sie das nicht kennen – es
hilft aber, Claudes Pläne zu verstehen. Die verbindlichen Regeln für Claude stehen in [`CLAUDE.md`](../CLAUDE.md).

Die Architektur ist die der bewährten Consulting-Add-ins (Muster Anlagenbau, Beispielkunde).

## Die Bausteine

```text
┌─────────────────────────── EPLAN Electric P8 (ein Prozess für alle Add-ins) ───────────────────────────┐
│                                                                                                         │
│  Registerkarte ──► ConsultingAction  /command:cleanup …   (fängt jeden Fehler ab)                       │
│                          │                                                                              │
│                          ▼                                                                              │
│   Consulting.<Name>.AddIn        liest EPLAN ─► fragt Core ─► schreibt EPLAN ─► zeigt Ergebnis           │
│   (Eplan.EplAddin.Consulting.<Name>.dll)        │                                                       │
│                                                 ▼                                                       │
│   Consulting.<Name>.Core         entscheidet alles, kennt EPLAN nicht  ◄── Unit-Tests (ohne EPLAN)       │
└─────────────────────────────────────────────────────────────────────────────────────────────────────────┘

  Consulting.<Name>.Register.exe   registriert das Add-in in EPLAN (startet der Installer)
  installer/                       baut das MSI
```

| Ordner | Inhalt |
|---|---|
| `src/Consulting.<Name>.Core` | Alle Regeln: was sich ändert, was übersprungen wird und warum, Einstellungen, Texte (Deutsch/Englisch). **Ohne** EPLAN – deshalb vollständig automatisch testbar. |
| `src/Consulting.<Name>.AddIn` | Die Verbindung zu EPLAN: Einstiegspunkt, die eine Action, Registerkarte, Lesen und Schreiben im Projekt, Fenster. Bewusst dünn. |
| `src/Consulting.<Name>.Register` | Kleines Programm, das EPLAN startet und das Add-in für den Benutzer registriert. |
| `tests/Consulting.<Name>.Core.Tests` | Automatische Tests der Regeln. Laufen bei jedem Bauen des Installers. |
| `installer/` | WiX-5-Projekt für das MSI, Hinweistext der ersten Installer-Seite (`Notes.rtf`). |
| `tools/` | Skripte: einrichten, Umgebung prüfen, in EPLAN kopieren, Installer bauen. |
| `docs/` | Diese Anleitung. |
| `CLAUDE.md`, `.claude/` | Regeln und Kurzbefehle für Claude Code. |

## Warum die Trennung in Core und AddIn?

Ein Fehler in einem EPLAN-Add-in zeigt sich sonst erst beim Kunden. Deshalb trifft das Add-in **jede Entscheidung**
in `Core`, wo sie ohne EPLAN in Sekunden automatisch geprüft wird (aktuell über 80 Tests). Der EPLAN-Teil liest nur,
fragt `Core` und schreibt – dort gibt es kaum etwas, das falsch entschieden werden kann.

## Der Ablauf jeder Funktion

Am Beispiel „Seitenbeschreibungen bereinigen“:

1. **Klick** auf *Beschreibungen bereinigen* → EPLAN ruft `ConsultingSample /command:cleanup /scope:project` auf.
2. **Projekt holen:** das im Seitennavigator markierte; schreibgeschützt geöffnet → verständliche Meldung, Ende.
3. **Lesen:** alle Seiten einmal in einfache Datensätze (`PageSnapshot`).
4. **Planen (Core):** pro Seite entscheiden – bereinigen, schon sauber oder schreibgeschützt.
5. **Vorschau** (wenn gewünscht): Tabelle mit *vorher/nachher*; *Übernehmen* führt es aus.
6. **Schreiben:** alles in **einem** Rückgängig-Schritt, jede Seite in einer eigenen Transaktion, jeder Wert wird
   nach dem Schreiben zurückgelesen und geprüft. Eine Seite, die EPLAN ablehnt, wird gemeldet, die anderen bleiben.
7. **Protokoll und Ergebnis:** eine Zeile pro Lauf im Protokoll, Ergebnisfenster mit allen Problemen.

Jede neue Funktion bekommt denselben Aufbau in einem eigenen Ordner (`Core/<Funktion>/`, `AddIn/<Funktion>/`,
`Tests/<Funktion>/`).

## Eine Action, viele Befehle

EPLAN kennt nur die Actions, die ein Add-in **beim Registrieren** hatte. Käme mit einem Update eine neue Action dazu,
müsste jeder Benutzer das Add-in neu registrieren. Deshalb hat jedes Add-in genau **eine** Action
(`Consulting<Name>`), und jede Funktion ist ein Befehl davon (`/command:…`). Neue Funktionen funktionieren so nach
einem Update sofort.

Die Befehle lassen sich auch auf Tastenkombinationen legen oder aus Skripten aufrufen, z. B. direkt nach einer
eBuild-Generierung. `/report:never` unterdrückt dabei jede Meldung.

## Die Identität eines Add-ins

Diese Namen macht `tools\setup-addin.ps1` beim Einrichten eindeutig. Danach werden sie **nie** geändert:

| Was | Beispiel | Warum eindeutig |
|---|---|---|
| Assembly | `Eplan.EplAddin.Consulting.MusterAnlagenbau.dll` | EPLAN erkennt Add-ins am Dateinamen und lädt alle in einen Prozess |
| Weitere DLLs | `Consulting.MusterAnlagenbau.Core.dll` | zwei gleichnamige DLLs verschiedener Add-ins würden sich gegenseitig ersetzen |
| EPLAN-Action | `ConsultingMusterAnlagenbau` | Action-Namen gelten EPLAN-weit |
| Registerkarte | `Consulting Muster Anlagenbau` | das Add-in entfernt beim Start alle Registerkarten mit seinem Namen |
| Ordner | `EPLAN Consulting Muster Anlagenbau` | Installation, Einstellungen (`%APPDATA%`), Protokoll (`%LOCALAPPDATA%`) |
| UpgradeCode des MSI | eine GUID | Windows Installer erkennt daran „dasselbe Produkt“ – gleiche GUID = ein Add-in deinstalliert das andere |

Alle Namen stehen zentral in `src/Consulting.<Name>.Core/AddInInfo.cs`; `tools\setup-addin.ps1 -Status` zeigt sie an.

## Was das Add-in auf dem Rechner ablegt

| Ort | Inhalt |
|---|---|
| `%LOCALAPPDATA%\EPLAN Consulting <Name>\AddIn` oder `C:\Program Files\…` | Das Add-in (Installation) |
| `%APPDATA%\EPLAN Consulting <Name>\settings.json` | Einstellungen des Benutzers (wandert mit dem Windows-Profil) |
| `%LOCALAPPDATA%\EPLAN Consulting <Name>\Logs` | Protokoll, eine Datei pro Tag, 30 Tage |

## Technik in Kürze

- C# auf .NET 8 (wie EPLAN 2027), x64. Gebaut mit dem .NET SDK 10 gegen die API der neuesten installierten EPLAN-Version.
- Fenster in WPF, im Code aufgebaut (kein XAML), folgen EPLANs hellem oder dunklem Design.
- Texte auf Deutsch und Englisch nach EPLANs Oberflächensprache (`Text.T("…", "…")`).
- Installer mit WiX 5 (ohne die Wartungsgebühr von WiX 6): ohne Administratorrechte für den aktuellen Benutzer oder
  mit Administratorrechten für alle.
- Tests mit xUnit v3.
- Versionsnummer an genau einer Stelle (`Directory.Build.props`); die Version im Add-in enthält zusätzlich den
  Git-Stand (`1.2.0+1a2b3c4d5e`), so ist jede ausgelieferte Version eindeutig zuzuordnen.
