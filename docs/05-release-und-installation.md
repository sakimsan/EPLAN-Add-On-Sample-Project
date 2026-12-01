# 5 · Release und Installation beim Kunden

## Eine Version bauen

In Claude Code:

```text
Erstelle eine neue Version mit Installer für den Kunden.
```

Claude schlägt die neue Versionsnummer vor (Fehlerbehebung → 1.0.1, neue Funktion → 1.1.0), trägt die Änderungen in
die Versionstabelle der `README.md` ein, baut den Installer und markiert den Stand in Git (Tag `v1.1.0`).

Ergebnis: `artifacts\installer\EPLAN-Consulting-<Name>-<version>.msi` (ca. 850 KB).

> Der Ordner `artifacts` wird **nicht** in Git gespeichert. Legen Sie das MSI z. B. im Projektordner des Kunden ab.
> Es lässt sich aus jedem Git-Stand jederzeit neu bauen.

Ohne Claude: *Terminal > Aufgabe ausführen… > 6 Installer (MSI) bauen*, oder

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\build-installer.ps1
```

Das Skript führt vorher alle Tests aus und verweigert den Bau, solange das Add-in noch die Namen der Vorlage trägt.

### Versionsnummern

- Jede Auslieferung braucht eine **höhere** Nummer als alle bisherigen. Windows Installer ersetzt eine installierte
  Version nur durch eine höhere.
- Form `Haupt.Neben.Fehler` (z. B. `1.2.0`). Die Nummer steht an genau einer Stelle: `Directory.Build.props`.
- In EPLAN zeigt *Info* auf der Registerkarte die genaue Version, z. B. `1.2.0+1a2b3c4d5e` – der zweite Teil nennt
  den Git-Stand, aus dem sie gebaut wurde.

## Installation beim Kunden

Voraussetzungen: EPLAN Platform 2027 (Electric P8) mit **API-Lizenz**. Weitere Software ist nicht nötig.

| Installation | Rechte | Ordner | So geht's |
|---|---|---|---|
| Nur für mich (Standard) | keine | `%LOCALAPPDATA%\EPLAN Consulting <Name>` | Doppelklick, zustimmen, **Installieren** |
| Für alle Benutzer | Administrator | `C:\Program Files\EPLAN Consulting <Name>` | Doppelklick, zustimmen, **Erweitert** > *Für alle Benutzer* |

1. **EPLAN schließen.** Läuft EPLAN noch, fragt das Setup danach: EPLAN speichern und schließen, dann
   **Wiederholen**; **Abbrechen** beendet das Setup, ohne etwas zu ändern.
2. MSI ausführen.
3. Auf der letzten Seite **„Add-in jetzt in EPLAN registrieren“** angehakt lassen → EPLAN startet und lädt das Add-in.
4. Nach wenigen Sekunden erscheint die eigene Registerkarte.

**Weitere Benutzer** desselben Rechners (nach einer Installation für alle) und **jeder Benutzer nach einem
EPLAN-Update** registrieren einmal über das Startmenü: *EPLAN Consulting <Name> > … in EPLAN registrieren*
(EPLAN geschlossen).

### Stille Installation (IT / Softwareverteilung)

```powershell
msiexec /i EPLAN-Consulting-<Name>-<version>.msi /qn MSIINSTALLPERUSER=1   # nur aktueller Benutzer
msiexec /i EPLAN-Consulting-<Name>-<version>.msi /qn ALLUSERS=1            # alle Benutzer (Administrator)
```

Danach registriert jeder Benutzer einmal über den Startmenü-Eintrag. Läuft EPLAN, bricht eine stille Installation
nach etwa einer Sekunde mit Code **1603** ab, ohne etwas zu ändern – dann EPLAN schließen und erneut verteilen.

### Update

Neues MSI einfach ausführen (EPLAN geschlossen – sonst fragt das Setup danach, siehe oben). Es ersetzt die alte
Version; die Registrierung in EPLAN, die Einstellungen und das Protokoll bleiben erhalten.

### Deinstallation

1. In EPLAN: *Datei > Extras > Schnittstellen > API-Add-ins*, das Add-in markieren, **Entladen/Entfernen**.
2. Windows: *Einstellungen > Apps*, *EPLAN Consulting <Name>* deinstallieren.

Einstellungen (`%APPDATA%\EPLAN Consulting <Name>`) und Protokolle (`%LOCALAPPDATA%\EPLAN Consulting <Name>\Logs`)
bleiben erhalten.

## Manuelle Registrierung (falls nötig)

Falls die automatische Registrierung nicht klappt (z. B. EPLAN lief noch), erklärt das Registrierungsprogramm den
Weg und legt den Pfad in die Zwischenablage:

*EPLAN > Datei > Extras > Schnittstellen > API-Add-ins > Laden* und wählen:
`%LOCALAPPDATA%\EPLAN Consulting <Name>\AddIn\Eplan.EplAddin.Consulting.<Name>.dll`
(bzw. unter `C:\Program Files\…` bei der Installation für alle).

## Text für den Kunden (Vorlage)

> Anbei das EPLAN-Add-in *EPLAN Consulting <Name>*, Version <version>.
>
> 1. Bitte EPLAN schließen und `EPLAN-Consulting-<Name>-<version>.msi` ausführen (ohne Administratorrechte
>    möglich).
> 2. Auf der letzten Seite „Add-in jetzt in EPLAN registrieren“ angehakt lassen und *Fertig stellen*.
> 3. EPLAN startet; nach wenigen Sekunden erscheint die Registerkarte *<Registerkarte>*.
>
> Bei Fragen oder Problemen schicken Sie mir bitte die Protokolldatei des Tages aus
> `%LOCALAPPDATA%\EPLAN Consulting <Name>\Logs` (den Pfad in die Adresszeile des Explorers kopieren).
