# EPLAN-Add-in-Vorlage für Consultants

Mit dieser Vorlage erstellen EPLAN-Consultants **eigene Add-ins für EPLAN Electric P8** – ohne selbst zu
programmieren. Den Code schreibt **Claude Code**, nach einer erprobten Architektur, mit automatischen Tests,
zweisprachiger Oberfläche (Deutsch/Englisch), hellem und dunklem Design und einem fertigen **MSI-Installer** für den
Kunden.

Die Architektur hat sich in Add-ins im Kundeneinsatz bewährt; alles, was dabei über die EPLAN-API gelernt wurde,
steckt in der Vorlage und in den Regeln für Claude ([`CLAUDE.md`](CLAUDE.md)).

## In 5 Schritten zum eigenen Add-in

| | Schritt | Wie |
|---|---|---|
| 1 | **Programme installieren** (einmalig) | EPLAN 2027, VS Code mit Claude Code, Git, .NET SDK 10 – siehe [Erste Schritte](docs/01-erste-schritte.md) |
| 2 | **Vorlage forken** (pro Add-in) | GitLab > *Forken*, dann in VS Code öffnen |
| 3 | **Einrichten** | In Claude Code: `/einrichten <Kunde>` |
| 4 | **Funktionen beschreiben und testen** | `/funktion <was soll passieren>`, dann `/testen` |
| 5 | **Ausliefern** | `/release` → fertiges MSI für den Kunden |

**Neu hier? Beginnen Sie mit [docs/01-erste-schritte.md](docs/01-erste-schritte.md).**

## Was die Vorlage mitbringt

- **Fertiges, lauffähiges Add-in** mit eigener Registerkarte und einer Beispielfunktion
  (*Seitenbeschreibungen bereinigen* – mit Vorschau, einem Rückgängig-Schritt, Einstellungen und Ergebnisfenster),
  die als Muster für jede neue Funktion dient.
- **Ein Befehl zum Einrichten** (`/einrichten`): vergibt eindeutige Namen, damit mehrere Add-ins aus dieser Vorlage
  beim selben Kunden nebeneinander laufen.
- **Regeln für Claude Code** (`CLAUDE.md`): Architektur, EPLAN-API-Besonderheiten, Kommentare, professionelle
  englische Commits mit Ihnen als einzigem Autor – automatisch, ohne dass Sie sie jedes Mal erklären.
- **Kurzbefehle** für den Alltag: `/einrichten`, `/funktion`, `/testen`, `/fehler`, `/release`.
- **Sicherungen**: Der Installer lässt sich erst nach dem Einrichten bauen, Tests laufen vor jedem Build des
  Installers, EPLAN wird nie ungefragt geschlossen.

## Anleitung

| | Thema | Für wen |
|---|---|---|
| 1 | [Erste Schritte](docs/01-erste-schritte.md) | alle – vom leeren Rechner zum ersten Add-in |
| 2 | [Architektur](docs/02-architektur.md) | wer verstehen möchte, wie ein Add-in aufgebaut ist |
| 3 | [EPLAN-API: Hinweise und Erfahrungen](docs/03-eplan-api.md) | Claude Code und Entwickler |
| 4 | [Mit Claude Code arbeiten](docs/04-mit-claude-arbeiten.md) | alle – gute Beschreibungen, Rückmeldungen, Gewohnheiten |
| 5 | [Release und Installation beim Kunden](docs/05-release-und-installation.md) | alle – MSI bauen, installieren, Updates |
| 6 | [Fehlerbehebung](docs/06-fehlerbehebung.md) | wenn etwas nicht klappt |

## Aufbau

```text
src/Consulting.Sample.Core          Regeln ohne EPLAN (Unit-getestet)
src/Consulting.Sample.AddIn         EPLAN-Add-in: Action, Registerkarte, Lesen/Schreiben, Fenster
src/Consulting.Sample.Register      Registrierungsprogramm für den Installer
tests/Consulting.Sample.Core.Tests  automatische Tests
installer/                          MSI (WiX 5)
tools/                              Skripte: einrichten, prüfen, in EPLAN kopieren, Installer bauen
docs/                               Anleitung
CLAUDE.md, .claude/                 Regeln und Kurzbefehle für Claude Code
```

Voraussetzungen zum Entwickeln: Windows, EPLAN Platform 2027 (Electric P8) mit API-Lizenz, .NET SDK 10, Git,
VS Code mit Claude Code. Beim Kunden: nur EPLAN 2027 mit API-Lizenz.

## Die Vorlage weiterentwickeln

Verbesserungen, die allen Add-ins helfen (neue EPLAN-Erkenntnisse, bessere Skripte), gehören in diese Vorlage, nicht
nur in ein Kunden-Add-in. Bitte als Merge Request an die Vorlage; neue EPLAN-API-Erkenntnisse in
[docs/03-eplan-api.md](docs/03-eplan-api.md) festhalten. Die Vorlage enthält keine Kundennamen, Kundenprojekte oder
Kundendaten, auch nicht in Beispielen.
