# 6 · Fehlerbehebung

In fast allen Fällen genügt es, Claude Code das Problem zu schildern („Problem: … Protokoll: …“). Diese Tabelle
hilft, wenn Sie selbst nachsehen möchten.

## Beim Entwickeln

| Was Sie sehen | Ursache | Lösung |
|---|---|---|
| `Die Ausführung von Skripts ist auf diesem System deaktiviert` | Windows blockiert PowerShell-Skripte. | Skripte immer so starten: `powershell -NoProfile -ExecutionPolicy Bypass -File tools\<skript>.ps1` (Claude und die VS-Code-Aufgaben tun das). |
| `EPLAN API assemblies not found in '…'` | EPLAN 2027 ist nicht (im Standardordner) installiert. | EPLAN installieren, oder den Ordner angeben: `dotnet build -p:EplanBinDir="D:\EPLAN\Platform\2027.0.3\Bin"`. |
| `dotnet` wird nicht gefunden / `A compatible .NET SDK was not found` | .NET SDK 10 fehlt. | `winget install Microsoft.DotNet.SDK.10`, VS Code neu starten. |
| `Git kennt Ihren Namen noch nicht` | Git-Autor nicht eingestellt. | Siehe [Erste Schritte](01-erste-schritte.md#git-einmalig-ihren-namen-sagen). |
| `Das Add-in trägt noch die Namen der Vorlage` | Installer der nicht eingerichteten Vorlage. | Claude: „Richte das Add-in für den Kunden … ein.“ |
| `Es gibt uncommittete Änderungen` (beim Einrichten) | Im Ordner wurde schon etwas geändert. | Claude fragen: „Was ist geändert?“, dann committen oder verwerfen lassen. |
| `Kopieren fehlgeschlagen (robocopy …)` | EPLAN hat das Add-in geladen und sperrt die Datei. | Claude: „Bring das Add-in in mein EPLAN …“ (Claude schließt EPLAN nach Rückfrage) oder EPLAN selbst schließen. |
| `EPLAN hat sich nicht innerhalb von zwei Minuten geschlossen` | In EPLAN ist ein Dialog offen. | Dialog in EPLAN schließen, erneut versuchen. |
| Dateien mit ZIP heruntergeladen, Skripte starten nicht | Windows markiert Dateien aus dem Internet. | Im Terminal im Ordner: `Get-ChildItem -Recurse \| Unblock-File`. |

## Beim Installieren

| Was Sie sehen | Ursache | Lösung |
|---|---|---|
| „EPLAN läuft und verwendet das Add-in …“ | EPLAN hält die Dateien des Add-ins fest. | EPLAN speichern und schließen, dann **Wiederholen**. |
| „EPLAN läuft noch. Das Setup wurde beendet …“ / Code 1603 bei stiller Installation | EPLAN lief beim Setup weiter (*Ignorieren* oder stille Installation). | Es wurde nichts geändert. EPLAN schließen, Setup erneut starten. |
| Setup steht endlos bei „Die Installation wird überprüft“ | Nur bei Installern **ohne** EPLAN-Prüfung (ältere Add-ins, die nicht aus dieser Vorlage stammen): Windows Installer wartet auf das laufende EPLAN. | EPLAN speichern und schließen; hängt es weiter, im Task-Manager unter *Details* `msiexec.exe` des Benutzers beenden (notfalls neu starten). Es wurde noch nichts geändert. Dann mit geschlossenem EPLAN eine aktuelle Version installieren. |

## In EPLAN

| Was Sie sehen | Ursache | Lösung |
|---|---|---|
| Die Registerkarte erscheint nicht | Add-in nicht registriert, oder EPLAN wurde nach der Registrierung nicht neu gestartet. | *Datei > Extras > Schnittstellen > API-Add-ins*: steht es in der Liste und ist es geladen? Sonst Claude: „Bring das Add-in in mein EPLAN …“ (registriert beim ersten Mal) bzw. beim Kunden der Startmenü-Eintrag „… in EPLAN registrieren“. |
| Registerkarte erscheint erst nach einigen Sekunden | Normal: das Add-in wartet, bis EPLAN sein gespeichertes Menüband geladen hat. | – |
| Registerkarte fehlt nach EPLAN-Update | EPLAN führt Add-ins pro Version und Benutzer. | Startmenü-Eintrag „… in EPLAN registrieren“. |
| Nach Registrierung bei laufendem EPLAN keine Registerkarte | EPLAN baut Menübänder neuer Add-ins erst beim nächsten Start. | EPLAN neu starten. |
| Meldung „Es ist kein Projekt ausgewählt“ | Im Seitennavigator ist kein Projekt markiert. | Projekt im Seitennavigator anklicken, erneut versuchen. |
| Meldung „… ist schreibgeschützt geöffnet“ | Projekt nur lesend geöffnet. | Projekt schließen und ohne Schreibschutz öffnen. |
| Meldung „Der Befehl ist fehlgeschlagen …“ | Ein Fehler im Add-in. | Claude schreiben, was passiert ist, mit dem Pfad der Protokolldatei (siehe unten). |
| Add-in lädt nicht, Fehlermeldung beim EPLAN-Start | API-Lizenz fehlt, oder falsche EPLAN-Version (vor 2027). | Lizenz prüfen; EPLAN 2027 oder neuer. |

## Das Protokoll

Jedes Add-in schreibt ein Protokoll – eine Datei pro Tag, 30 Tage lang:

```text
%LOCALAPPDATA%\EPLAN Consulting <Name>\Logs\consulting-<name>-<JJJJMMTT>.log
```

(Den Pfad in die Adresszeile des Windows-Explorers kopieren.) Es enthält jeden Befehl mit Ergebnis, jedes Objekt mit
Problem und jeden Fehler mit allen technischen Details. Für eine Fehleranalyse beim Kunden: diese Datei schicken lassen
und Claude geben:

```text
Problem: Beim Kunden kam beim Klick auf "Übernehmen" eine Fehlermeldung. Protokoll: C:\Users\…\consulting-x-20270115.log
Finde die Ursache und behebe sie.
```

*Info* auf der Registerkarte zeigt die genaue Version sowie den Speicherort von Einstellungen und Protokoll.
