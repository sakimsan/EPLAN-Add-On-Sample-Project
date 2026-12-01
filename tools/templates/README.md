# EPLAN Consulting Sample

Add-in für EPLAN Electric P8 mit der eigenen Registerkarte **Consulting Sample**.

> **Kurzbeschreibung:** *Wofür ist das Add-in, für welchen Kunden, welches Problem löst es?* (Claude Code füllt das
> beim Entwickeln der ersten Funktion aus.)

## Funktionen

| Gruppe | Schaltfläche | Was sie tut |
|---|---|---|
| Seitenbeschreibungen | **Beschreibungen bereinigen** | Entfernt überflüssige Leerzeichen aus den Beschreibungen aller Seiten des markierten Projekts, in jeder Sprache. Ein Rückgängig-Schritt. |
| Seitenbeschreibungen | **Markierte Seiten** | Dasselbe nur für die im Seitennavigator markierten Seiten. |
| Seitenbeschreibungen | **Vorschau** | Zeigt, was sich ändern würde, ohne etwas zu ändern; *Übernehmen* wendet es an. |
| Allgemein | **Einstellungen** | Regeln der Bereinigung. |
| Allgemein | **Info** | Version und Speicherort von Einstellungen und Protokoll. |

*(Die Gruppe „Seitenbeschreibungen“ ist die Beispielfunktion der Vorlage. Sie wird entfernt, sobald die eigenen
Funktionen fertig sind.)*

Alle Texte folgen der Oberflächensprache von EPLAN (Deutsch oder Englisch), alle Fenster dem hellen oder dunklen
Design von EPLAN.

## Installation

Voraussetzung: EPLAN Platform 2027 (Electric P8) mit API-Lizenz. Eine eigene .NET-Installation ist nicht nötig.

Der Installer `EPLAN-Consulting-Sample-<version>.msi` deckt beide Fälle ab:

| Installation | Rechte | Ordner | So geht's |
|---|---|---|---|
| Nur für mich (Standard) | keine | `%LOCALAPPDATA%\EPLAN Consulting Sample` | Doppelklick, zustimmen, **Installieren** |
| Für alle Benutzer | Administrator | `C:\Program Files\EPLAN Consulting Sample` | Doppelklick, zustimmen, **Erweitert** > *Für alle Benutzer* |

1. EPLAN schließen. Läuft EPLAN noch, fragt das Setup danach (*Wiederholen* nach dem Schließen, *Abbrechen* beendet
   ohne Änderung); eine stille Installation bricht dann mit Code 1603 ab.
2. Das MSI ausführen. Auf der letzten Seite startet **Add-in jetzt in EPLAN registrieren** (vorausgewählt) EPLAN und
   registriert das Add-in für den angemeldeten Benutzer.
3. EPLAN führt Add-ins pro Windows-Benutzer: Jeder weitere Benutzer, und jeder Benutzer nach einem EPLAN-Update,
   registriert es einmal über das Startmenü **EPLAN Consulting Sample > Consulting Sample in EPLAN registrieren**
   (EPLAN geschlossen).

Die Registerkarte erscheint wenige Sekunden nach dem Start von EPLAN.

Stille Installation (Softwareverteilung):

```powershell
msiexec /i EPLAN-Consulting-Sample-<version>.msi /qn MSIINSTALLPERUSER=1   # nur aktueller Benutzer, ohne Administratorrechte
msiexec /i EPLAN-Consulting-Sample-<version>.msi /qn ALLUSERS=1            # alle Benutzer, mit Administratorrechten
```

Ein neueres MSI ersetzt die installierte Version. Deinstallieren: zuerst in EPLAN unter *Datei > Extras >
Schnittstellen > API-Add-ins* entfernen, dann *EPLAN Consulting Sample* unter *Einstellungen > Apps* deinstallieren.

## Automatisierung

Jede Schaltfläche führt die EPLAN-Action `ConsultingSample` aus. Sie lässt sich auch auf eine Tastenkombination legen
oder aus einem Skript aufrufen:

```text
ConsultingSample /command:cleanup [/scope:project|selection] [/report:always|problems|never]
ConsultingSample /command:preview [/scope:project|selection]
ConsultingSample /command:settings
ConsultingSample /command:about
ConsultingSample /command:ribbon          baut die Registerkarte neu auf
```

`/report:problems` zeigt das Ergebnis nur, wenn etwas Aufmerksamkeit braucht; `/report:never` zeigt nie etwas an.

## Einstellungen und Protokoll

- Einstellungen pro Benutzer: `%APPDATA%\EPLAN Consulting Sample\settings.json`
- Protokoll: `%LOCALAPPDATA%\EPLAN Consulting Sample\Logs\consulting-sample-<datum>.log` (30 Tage)

Jede Fehlermeldung im Add-in nennt den Ordner des Protokolls. Bei einem Problem bitte die Protokolldatei des Tages
mitschicken.

## Entwicklung

Dieses Add-in wurde aus der EPLAN-Add-in-Vorlage erstellt und wird mit Claude Code weiterentwickelt. Die Anleitung
steht in [docs/](docs/), die Regeln für Claude Code in [CLAUDE.md](CLAUDE.md).

Prompts für Claude Code (kopieren, `<…>` ersetzen; eigene Worte gehen genauso):

```text
Neue Funktion: <Was soll in EPLAN passieren? Mit welchen Objekten, in welchem Projekt bzw. für welche Auswahl?>
Sonderfälle: <z. B. schreibgeschützte Seiten überspringen>. Vorschau vor dem Ändern: <ja/nein>.
Stell mir Rückfragen und zeig mir den Plan, bevor du baust.
```

```text
Bring das Add-in in mein EPLAN, damit ich es testen kann.
```

```text
Problem: <was passiert ist, Fehlermeldung im Wortlaut>. Protokoll: <Pfad zur .log-Datei>.
Finde die Ursache und behebe sie.
```

```text
Erstelle eine neue Version mit Installer für den Kunden.
```

Ohne Claude Code:

| Aufgabe | Befehl |
|---|---|
| Umgebung prüfen | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\check-environment.ps1` |
| In EPLAN testen | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -RestartEplan` |
| Version veröffentlichen | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\build-installer.ps1` |
| Bauen / Unit-Tests | `dotnet build` / `dotnet test` |

```text
src/Consulting.Sample.Core          Regeln ohne EPLAN (Unit-getestet): Planung, Einstellungen, Texte
src/Consulting.Sample.AddIn         EPLAN-Add-in: Action, Registerkarte, Lesen und Schreiben, Fenster
src/Consulting.Sample.Register      Registrierungsprogramm, das der Installer startet
tests/Consulting.Sample.Core.Tests  xUnit-Tests der Regeln
installer/                          WiX-5-MSI
tools/                              Skripte: Umgebung prüfen, in EPLAN kopieren, Installer bauen
docs/                               Anleitung für Consultants
```

## Versionen

| Version | Datum | Änderungen |
|---|---|---|
| 1.0.0 | – | Erste Version. |
