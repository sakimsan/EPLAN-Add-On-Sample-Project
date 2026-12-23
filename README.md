# EPLAN Add-on Sample Project

**The easy way to your own add-ins for EPLAN Electric P8 – without writing the code yourself.**

![EPLAN Platform 2027](https://img.shields.io/badge/EPLAN_Platform-2027-0b5cad)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4)
![Windows x64](https://img.shields.io/badge/Windows-x64-555555)
![WiX 5 installer](https://img.shields.io/badge/Installer-WiX_5_(MSI)-2e7d32)
![Built with Claude Code](https://img.shields.io/badge/Built_with-Claude_Code-c15f3c)

**[English](#english)** ·
[Features](#features) ·
[Quick start](#quick-start) ·
[Prompts](#prompts-for-claude-code) ·
[Architecture](#architecture) ·
[Documentation](#documentation) ·
[Contributing](#contributing)

**[Deutsch](#deutsch)** ·
[Funktionsumfang](#funktionsumfang) ·
[Schnellstart](#schnellstart) ·
[Prompts](#prompts-für-claude-code) ·
[Architektur](#architektur) ·
[Dokumentation](#dokumentation) ·
[Mitwirken](#mitwirken)

---

## English

With this sample repository, you can easily build **your own add-ins for EPLAN Electric P8**. Use it as a template,
describe in plain words what the add-in should do, and test it in EPLAN. [Claude Code](https://claude.com/claude-code)
writes the code, following the architecture and the rules that come with the repository ([`CLAUDE.md`](CLAUDE.md)).

The architecture has proven itself in add-ins used by customers. What was learned about the EPLAN API along the way is
part of the template.

### Features

| Feature | What you get |
|---|---|
| **Working add-in** | Own ribbon tab and an example function, *Clean up page descriptions*, with preview, a single undo step, settings and a result window. It serves as the pattern for every new function. |
| **Setup in one step** | Gives each add-in its own names, so several add-ins from this template run side by side at the same customer. |
| **MSI installer** | Installs for the current user without administrator rights, or for all users with them. |
| **Automated tests** | More than 80 unit tests check the rules without EPLAN and run before every installer build. |
| **Fits into EPLAN** | User interface in English and German, in EPLAN's light or dark design. |
| **Rules for Claude Code** | Architecture, EPLAN API knowledge and the workflows for new functions, testing, troubleshooting and releases. |
| **Safeguards** | An installer can only be built after the setup, and EPLAN is never closed without asking. |

### Quick start

**You need:** Windows, EPLAN Platform 2027 (Electric P8) with an API license, .NET SDK 10, Git, and VS Code with Claude
Code. Your customer only needs EPLAN 2027 with an API license.

| Step | What to do |
|---|---|
| **1. Install the tools** (once) | See [Getting started](docs/01-erste-schritte.md) (German). |
| **2. Fork the template** (per add-in) | Click *Fork* on GitHub, name the fork after the customer (e.g. `consulting-muster-anlagenbau`) and open it in VS Code. |
| **3. Set up the add-in** | Send the prompt [*Set up*](#prompts-for-claude-code) in Claude Code. |
| **4. Describe and test functions** | Use the prompts *New function* and *Test in EPLAN*. |
| **5. Deliver** | The prompt *New version* builds the MSI for your customer. |

> [!IMPORTANT]
> The name of the fork only names the GitHub repository. Until the setup, the add-in still carries the template's names
> ("Sample"), and two add-ins with the same names would replace each other at the customer.

### Prompts for Claude Code

Copy a prompt, replace the parts in `<…>` and send it in Claude Code. Your own words work just as well.

**Set up** – once, right after forking. Claude derives the names and asks you to confirm the spelling:

```text
Set up the add-in for the customer <customer name>.
```

**New function:**

```text
New function: <What should happen in EPLAN? With which objects (pages, devices, parts …),
in which project or for which selection?>
Special cases: <e.g. skip write-protected pages, leave empty values unchanged>.
Preview before changing anything: <yes/no>.
Ask me questions and show me the plan before you build it.
```

**Test in EPLAN:**

```text
Bring the add-in into my EPLAN so that I can test it.
```

**Feedback after the test:**

```text
Tested with <copy of a project>: I <what you clicked> – what happened: <result, exact message>.
I expected <what>.
```

**Problem or error message** (also from a customer):

```text
Problem: <what happened, exact error message>. Log: <path to the .log file>.
Find the cause and fix it.
```

**New version for the customer:**

```text
Create a new version with an installer for the customer.
```

**More:**

| You want to … | Prompt |
|---|---|
| check that your computer has everything | "Please check whether everything is installed on my computer." |
| save your work on GitHub | "Upload everything to GitHub." |
| know what the add-in can do | "What can the add-in do at the moment?" |
| remove the example once your own functions are ready | "Remove the example function for page descriptions." |

### Architecture

Every decision is made in `Core`, which does not know EPLAN and is therefore fully testable. The EPLAN part only reads,
asks `Core`, and writes.

```mermaid
flowchart LR
    Ribbon["Ribbon tab"] --> Action["One EPLAN action<br/>/command:…"]
    Action --> AddIn["AddIn<br/>reads, writes, shows windows"]
    AddIn <--> Project[("EPLAN project")]
    AddIn <--> Core["Core<br/>all rules, no EPLAN"]
    Tests["Unit tests"] --> Core
```

| Folder | Content |
|---|---|
| [`src/Consulting.Sample.Core`](src/Consulting.Sample.Core) | Rules without EPLAN, covered by unit tests |
| [`src/Consulting.Sample.AddIn`](src/Consulting.Sample.AddIn) | EPLAN add-in: action, ribbon tab, reading and writing, windows |
| [`src/Consulting.Sample.Register`](src/Consulting.Sample.Register) | Program the installer uses to register the add-in in EPLAN |
| [`tests/Consulting.Sample.Core.Tests`](tests/Consulting.Sample.Core.Tests) | Automated tests (xUnit v3) |
| [`installer`](installer) | MSI package (WiX 5) |
| [`tools`](tools) | Scripts: set up, check the environment, copy to EPLAN, build the installer |
| [`docs`](docs) | Guide (German) |
| [`CLAUDE.md`](CLAUDE.md), [`.claude`](.claude) | Rules and settings for Claude Code |

<details>
<summary><b>Commands for developers</b> (without Claude Code)</summary>

<br/>

| Task | Command |
|---|---|
| Check the environment | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\check-environment.ps1` |
| Build | `dotnet build` |
| Run the unit tests | `dotnet test` |
| Copy to EPLAN and register, first time (EPLAN closed) | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -Register` |
| Copy to EPLAN and restart it | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -RestartEplan` |
| Build the installer (after the setup) | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\build-installer.ps1` |

</details>

### Documentation

The guide is written in German.

| | Topic | For |
|---|---|---|
| 1 | [Getting started](docs/01-erste-schritte.md) | Everyone: from an empty computer to the first add-in |
| 2 | [Architecture](docs/02-architektur.md) | Anyone who wants to understand how an add-in is built |
| 3 | [EPLAN API: notes and experience](docs/03-eplan-api.md) | Claude Code and developers |
| 4 | [Working with Claude Code](docs/04-mit-claude-arbeiten.md) | Everyone: good descriptions, feedback, habits |
| 5 | [Release and installation](docs/05-release-und-installation.md) | Everyone: build the MSI, install, update |
| 6 | [Troubleshooting](docs/06-fehlerbehebung.md) | When something does not work |
| 7 | [Programming basics](docs/07-programmieren-grundlagen.md) | Beginners who want to understand the code: terms, basic rules, three exercises |

### Contributing

Improvements that help every add-in, such as new findings about EPLAN or better scripts, belong in this template and not
only in a customer's add-in. Please open a pull request and record new findings about the EPLAN API in
[docs/03-eplan-api.md](docs/03-eplan-api.md).

The template contains no customer names, customer projects or customer data, not even in examples.

<p align="right"><a href="#eplan-add-on-sample-project">Back to top</a></p>

---

## Deutsch

Mit diesem Beispiel-Repository erstellen Sie ganz einfach **eigene Add-ins für EPLAN Electric P8**. Sie nutzen es als
Vorlage, beschreiben in normalen Worten, was das Add-in tun soll, und testen es in EPLAN. Den Code schreibt
[Claude Code](https://claude.com/claude-code), nach der Architektur und den Regeln, die das Repository mitbringt
([`CLAUDE.md`](CLAUDE.md)).

Die Architektur hat sich in Add-ins im Kundeneinsatz bewährt. Was dabei über die EPLAN-API gelernt wurde, steckt in der
Vorlage.

### Funktionsumfang

| Funktion | Was Sie bekommen |
|---|---|
| **Lauffähiges Add-in** | Eigene Registerkarte und eine Beispielfunktion, *Seitenbeschreibungen bereinigen*, mit Vorschau, einem Rückgängig-Schritt, Einstellungen und Ergebnisfenster. Sie dient als Muster für jede neue Funktion. |
| **Einrichten in einem Schritt** | Vergibt eindeutige Namen, damit mehrere Add-ins aus dieser Vorlage beim selben Kunden nebeneinander laufen. |
| **MSI-Installer** | Installiert ohne Administratorrechte für den aktuellen Benutzer oder mit Administratorrechten für alle. |
| **Automatische Tests** | Über 80 Unit-Tests prüfen die Regeln ohne EPLAN und laufen vor jedem Bau des Installers. |
| **Passt zu EPLAN** | Oberfläche auf Deutsch und Englisch, im hellen oder dunklen Design von EPLAN. |
| **Regeln für Claude Code** | Architektur, Wissen zur EPLAN-API und Abläufe für neue Funktionen, Test, Fehlersuche und Release. |
| **Sicherungen** | Der Installer lässt sich erst nach dem Einrichten bauen, und EPLAN wird nie ungefragt geschlossen. |

### Schnellstart

**Sie brauchen:** Windows, EPLAN Platform 2027 (Electric P8) mit API-Lizenz, .NET SDK 10, Git und VS Code mit Claude
Code. Ihr Kunde braucht nur EPLAN 2027 mit API-Lizenz.

| Schritt | Was zu tun ist |
|---|---|
| **1. Programme installieren** (einmalig) | Siehe [Erste Schritte](docs/01-erste-schritte.md). |
| **2. Vorlage forken** (pro Add-in) | Auf GitHub *Fork* klicken, den Fork nach dem Kunden benennen (z. B. `consulting-muster-anlagenbau`) und in VS Code öffnen. |
| **3. Add-in einrichten** | In Claude Code den Prompt [*Einrichten*](#prompts-für-claude-code) abschicken. |
| **4. Funktionen beschreiben und testen** | Prompts *Neue Funktion* und *In EPLAN testen* verwenden. |
| **5. Ausliefern** | Der Prompt *Neue Version* baut das MSI für den Kunden. |

> [!IMPORTANT]
> Der Name des Forks benennt nur das GitHub-Repository. Bis zum Einrichten trägt das Add-in noch die Namen der Vorlage
> („Sample“), und zwei Add-ins mit denselben Namen würden sich beim Kunden gegenseitig ersetzen.

### Prompts für Claude Code

Prompt kopieren, die Teile in `<…>` ersetzen und in Claude Code abschicken. Eigene Worte gehen genauso.

**Einrichten** – einmal, direkt nach dem Forken. Claude leitet die Namen ab und lässt sich die Schreibweise bestätigen:

```text
Richte das Add-in für den Kunden <Kundenname> ein.
```

**Neue Funktion:**

```text
Neue Funktion: <Was soll in EPLAN passieren? Mit welchen Objekten (Seiten, Geräte, Artikel …),
in welchem Projekt bzw. für welche Auswahl?>
Sonderfälle: <z. B. schreibgeschützte Seiten überspringen, leere Werte nicht ändern>.
Vorschau vor dem Ändern: <ja/nein>.
Stell mir Rückfragen und zeig mir den Plan, bevor du baust.
```

Wie eine gute Beschreibung aussieht, steht in [Mit Claude Code arbeiten](docs/04-mit-claude-arbeiten.md).

**In EPLAN testen:**

```text
Bring das Add-in in mein EPLAN, damit ich es testen kann.
```

**Rückmeldung nach dem Test:**

```text
Getestet mit <Projektkopie>: Ich habe <was geklickt> – passiert ist <was, Meldung im Wortlaut>.
Erwartet hatte ich <was>.
```

**Problem oder Fehlermeldung** (auch vom Kunden):

```text
Problem: <was passiert ist, Fehlermeldung im Wortlaut>. Protokoll: <Pfad zur .log-Datei>.
Finde die Ursache und behebe sie.
```

**Neue Version für den Kunden:**

```text
Erstelle eine neue Version mit Installer für den Kunden.
```

**Weitere:**

| Sie möchten … | Prompt |
|---|---|
| prüfen, ob auf dem Rechner alles da ist | „Prüfe bitte, ob auf meinem Rechner alles installiert ist.“ |
| die Arbeit auf GitHub sichern | „Lade alles auf GitHub hoch.“ |
| wissen, was das Add-in kann | „Was kann das Add-in im Moment?“ |
| das Beispiel entfernen, wenn die eigenen Funktionen fertig sind | „Entferne die Beispielfunktion Seitenbeschreibungen.“ |

### Architektur

Jede Entscheidung fällt in `Core`. Dieser Teil kennt EPLAN nicht und ist deshalb vollständig testbar. Der EPLAN-Teil
liest nur, fragt `Core` und schreibt.

```mermaid
flowchart LR
    Ribbon["Registerkarte"] --> Action["Eine EPLAN-Action<br/>/command:…"]
    Action --> AddIn["AddIn<br/>liest, schreibt, zeigt Fenster"]
    AddIn <--> Project[("EPLAN-Projekt")]
    AddIn <--> Core["Core<br/>alle Regeln, ohne EPLAN"]
    Tests["Unit-Tests"] --> Core
```

| Ordner | Inhalt |
|---|---|
| [`src/Consulting.Sample.Core`](src/Consulting.Sample.Core) | Regeln ohne EPLAN, durch Unit-Tests abgedeckt |
| [`src/Consulting.Sample.AddIn`](src/Consulting.Sample.AddIn) | EPLAN-Add-in: Action, Registerkarte, Lesen und Schreiben, Fenster |
| [`src/Consulting.Sample.Register`](src/Consulting.Sample.Register) | Programm, mit dem der Installer das Add-in in EPLAN registriert |
| [`tests/Consulting.Sample.Core.Tests`](tests/Consulting.Sample.Core.Tests) | Automatische Tests (xUnit v3) |
| [`installer`](installer) | MSI-Paket (WiX 5) |
| [`tools`](tools) | Skripte: einrichten, Umgebung prüfen, in EPLAN kopieren, Installer bauen |
| [`docs`](docs) | Anleitung |
| [`CLAUDE.md`](CLAUDE.md), [`.claude`](.claude) | Regeln und Einstellungen für Claude Code |

<details>
<summary><b>Befehle für Entwickler</b> (ohne Claude Code)</summary>

<br/>

| Aufgabe | Befehl |
|---|---|
| Umgebung prüfen | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\check-environment.ps1` |
| Bauen | `dotnet build` |
| Unit-Tests ausführen | `dotnet test` |
| In EPLAN kopieren und registrieren, erstes Mal (EPLAN geschlossen) | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -Register` |
| In EPLAN kopieren und EPLAN neu starten | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -RestartEplan` |
| Installer bauen (nach dem Einrichten) | `powershell -NoProfile -ExecutionPolicy Bypass -File tools\build-installer.ps1` |

</details>

### Dokumentation

| | Thema | Für wen |
|---|---|---|
| 1 | [Erste Schritte](docs/01-erste-schritte.md) | Alle: vom leeren Rechner zum ersten Add-in |
| 2 | [Architektur](docs/02-architektur.md) | Wer verstehen möchte, wie ein Add-in aufgebaut ist |
| 3 | [EPLAN-API: Hinweise und Erfahrungen](docs/03-eplan-api.md) | Claude Code und Entwickler |
| 4 | [Mit Claude Code arbeiten](docs/04-mit-claude-arbeiten.md) | Alle: gute Beschreibungen, Rückmeldungen, Gewohnheiten |
| 5 | [Release und Installation beim Kunden](docs/05-release-und-installation.md) | Alle: MSI bauen, installieren, aktualisieren |
| 6 | [Fehlerbehebung](docs/06-fehlerbehebung.md) | Wenn etwas nicht klappt |
| 7 | [Programmieren: die Grundlagen](docs/07-programmieren-grundlagen.md) | Einsteiger, die den Code verstehen möchten: Begriffe, Grundregeln, drei Übungen |

### Mitwirken

Verbesserungen, die allen Add-ins helfen, etwa neue Erkenntnisse zu EPLAN oder bessere Skripte, gehören in diese Vorlage
und nicht nur in ein Kunden-Add-in. Bitte stellen Sie dafür einen Pull Request und halten Sie neue Erkenntnisse zur
EPLAN-API in [docs/03-eplan-api.md](docs/03-eplan-api.md) fest.

Die Vorlage enthält keine Kundennamen, Kundenprojekte oder Kundendaten, auch nicht in Beispielen.

<p align="right"><a href="#eplan-add-on-sample-project">Nach oben</a></p>
