# 1 · Erste Schritte

Diese Anleitung führt Sie vom leeren Rechner bis zum ersten eigenen Add-in in EPLAN. Programmierkenntnisse brauchen
Sie nicht: Den Code schreibt Claude Code. Ihre Aufgabe ist es, zu beschreiben, was das Add-in in EPLAN tun soll, und
es in EPLAN zu testen.

Planen Sie für die Einrichtung des Rechners einmalig etwa 30 Minuten ein.

---

## Schritt 1: Programme installieren (einmalig)

| Programm | Wofür | So installieren |
|---|---|---|
| **EPLAN Electric P8 2027** | Das Add-in wird gegen die EPLAN-API gebaut und darin getestet. | Wie gewohnt. Für Add-ins von Dritten braucht EPLAN die **API-Lizenz**. |
| **Visual Studio Code** | Der Editor, in dem Sie mit Claude Code arbeiten. | <https://code.visualstudio.com> oder `winget install Microsoft.VisualStudioCode` |
| **Claude Code** (Erweiterung für VS Code) | Die KI, die das Add-in programmiert. | In VS Code links auf *Erweiterungen* (Strg+Umschalt+X), „Claude Code“ suchen, *Installieren*, anmelden. |
| **Git** | Speichert jeden Entwicklungsschritt (Versionsverwaltung). | `winget install Git.Git` |
| **.NET SDK 10** | Baut das Add-in aus dem Code. | `winget install Microsoft.DotNet.SDK.10` |

> **Wo gebe ich `winget …` ein?** Startmenü > „Terminal“ (oder „PowerShell“) öffnen, Befehl einfügen, Enter.
> Danach VS Code einmal **neu starten**, damit es die neuen Programme findet.

### Git einmalig Ihren Namen sagen

Jeder Entwicklungsschritt wird mit Ihrem Namen gespeichert. Im Terminal (mit Ihren Daten):

```powershell
git config --global user.name "Vorname Nachname"
git config --global user.email "vorname.nachname@eplan.de"
```

Sie können das auch Claude Code machen lassen; es fragt Sie dann nach Namen und E-Mail.

---

## Schritt 2: Die Vorlage holen

Für **jedes neue Add-in** (also pro Kunde bzw. pro Thema) holen Sie sich eine eigene Kopie der Vorlage.

**Variante A – Fork im GitLab (empfohlen):**

1. Die Vorlage im GitLab öffnen: <https://github.com/sakimsan/EPLAN-Add-On-Sample-Project>
2. Oben rechts **Forken**. Als Namen den Kunden bzw. das Thema wählen, z. B. `consulting-muster-anlagenbau`.
3. Im neuen Projekt **Code > Klonen > Visual Studio Code (HTTPS)** wählen und einen Ordner angeben, z. B.
   `C:\Projects\EPLAN\consulting-muster-anlagenbau`.

**Variante B – als ZIP:**

1. In der Vorlage **Code > Quellcode herunterladen > zip**.
2. Entpacken nach z. B. `C:\Projects\EPLAN\consulting-muster-anlagenbau`.
   (Das Einrichtungsskript macht daraus automatisch ein Git-Repository.)

> Arbeiten Sie **nie direkt in der Vorlage** selbst, sondern immer in Ihrer Kopie.

---

## Schritt 3: Ordner in VS Code öffnen und prüfen

1. VS Code > *Datei > Ordner öffnen…* > Ihren Ordner wählen. Fragt VS Code, ob Sie den Autoren vertrauen: **Ja**.
   Unten rechts bietet VS Code die empfohlenen Erweiterungen an: **Installieren**.
2. Claude Code öffnen (das Claude-Symbol links oder oben rechts).
3. Schreiben Sie: **„Prüfe bitte meine Umgebung.“**
   Claude startet `tools\check-environment.ps1` und erklärt, falls etwas fehlt, was zu tun ist.

Ohne Claude geht das auch: *Terminal > Aufgabe ausführen… > 1 Umgebung prüfen*.

---

## Schritt 4: Das Add-in für den Kunden einrichten

Schreiben Sie in Claude Code:

```text
/einrichten Muster Anlagenbau
```

Claude schlägt drei Namen vor und fragt nach Ihrer Bestätigung:

| Name | Beispiel | Wofür |
|---|---|---|
| Kurzname | `MusterAnlagenbau` | Dateinamen und interne Namen (ohne Leerzeichen und Umlaute) |
| Anzeigename | `Muster Anlagenbau` | Produktname, Startmenü, Ordner |
| Registerkarte | `Consulting Muster Anlagenbau` | Die eigene Registerkarte im EPLAN-Menüband |

Warum das wichtig ist: EPLAN führt alle Add-ins gemeinsam aus. Jedes Add-in braucht deshalb **eigene** Namen, sonst
stören sich zwei Add-ins aus dieser Vorlage beim Kunden gegenseitig. Nach der ersten Auslieferung werden die Namen
**nie mehr geändert**.

Das Einrichten benennt alles um, baut, testet und speichert das Ergebnis (Commit). Danach heißt Ihr Add-in z. B.
**EPLAN Consulting Muster Anlagenbau**.

---

## Schritt 5: Das Beispiel in EPLAN ansehen (optional, empfohlen)

Die Vorlage enthält eine fertige Beispielfunktion: **Seitenbeschreibungen bereinigen** (entfernt doppelte Leerzeichen
und Leerzeichen am Anfang und Ende). Probieren Sie sie einmal aus, dann wissen Sie, wie ein fertiges Add-in aussieht:

```text
/testen
```

Claude baut das Add-in, kopiert es in EPLAN (beim ersten Mal wird EPLAN dafür gestartet und das Add-in registriert)
und gibt Ihnen eine kurze Testanleitung. Nach einigen Sekunden erscheint in EPLAN Ihre Registerkarte.

> Testen Sie immer mit der **Kopie** eines Projekts, nie mit dem Original eines Kunden.

---

## Schritt 6: Die erste eigene Funktion

Beschreiben Sie, was das Add-in tun soll – so, wie Sie es einem Kollegen erklären würden:

```text
/funktion Für alle Seiten des markierten Projekts soll das Objektkennzeichen aus Zusatzfeld 1 in den Seitennamen
übernommen werden, damit der Seitenbaum strukturiert ist. Schreibgeschützte Seiten überspringen. Vorher eine Vorschau.
```

Claude stellt Rückfragen, schlägt einen Plan vor und baut die Funktion nach Ihrem **Ja**. Wie Sie gute
Beschreibungen schreiben, steht in [04 · Mit Claude Code arbeiten](04-mit-claude-arbeiten.md).

Danach: `/testen`, Rückmeldung an Claude geben, bis alles passt.

---

## Schritt 7: An den Kunden ausliefern

```text
/release
```

Claude erhöht die Version, baut den Installer (`.msi`) und sagt Ihnen, wo er liegt. Wie der Kunde installiert, steht in
[05 · Release und Installation](05-release-und-installation.md).

### Speichern im GitLab

Ihre Arbeit liegt bisher nur auf Ihrem Rechner. Sagen Sie Claude **„Bitte ins GitLab hochladen“** (Push), wenn Sie
sie sichern oder mit Kollegen teilen möchten. Claude macht das nie ungefragt.

---

## Überblick: die Befehle in Claude Code

| Befehl | Wann |
|---|---|
| `/einrichten <Kunde>` | Einmal pro neuem Add-in, direkt nach dem Forken/Herunterladen |
| `/funktion <Beschreibung>` | Eine neue Funktion bauen lassen |
| `/testen` | Das Add-in in EPLAN ausprobieren |
| `/fehler <Beschreibung oder Protokoll>` | Etwas hat nicht funktioniert |
| `/release` | Eine Version für den Kunden bauen |

Sie können auch einfach normal schreiben („Die Schaltfläche soll anders heißen“, „Mach die Vorschau breiter“).
Claude kennt die Regeln dieses Projekts aus der Datei `CLAUDE.md`.
