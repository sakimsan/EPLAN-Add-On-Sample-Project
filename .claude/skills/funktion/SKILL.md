---
name: funktion
description: Develops a new function of the EPLAN add-in from the consultant's description, following the repository's architecture (Core rules with unit tests, thin EPLAN layer, one action command, ribbon button, README) and committing every finished step. Use when the user describes something the add-in should do in EPLAN.
argument-hint: "<was die Funktion in EPLAN tun soll>"
---

# New function

The user's description: `$ARGUMENTS`

Follow `CLAUDE.md` completely; this is the order of work.

## 0. Preconditions

- `powershell -NoProfile -ExecutionPolicy Bypass -File tools\setup-addin.ps1 -Status`: still the template → offer
  `/einrichten` first and stop.
- `dotnet build` and `dotnet test --solution <the .slnx>` pass before you start (otherwise fix that first, own commit).

## 1. Understand the request (in German, in EPLAN terms)

Ask what you need to know, in one round of questions where possible. Typical points:

- Which EPLAN objects (pages, functions/devices, connections, parts, terminals, cables, PLC data …) and which
  project (selected project, selected pages/objects, all open projects)?
- Which properties are read and written? Ask for the property name as EPLAN shows it, and its ID if the user knows it
  (*Eigenschaft > Info*). Multi-language or not?
- What exactly should happen in normal cases, and what in special cases (empty values, write-protected pages,
  read-only project, conflicts, nothing selected)?
- Preview before changing? Result window, or only a short message? Should it run from a script (`/report:never`)?
- Does the user need settings for it, and what are sensible defaults?
- Is there a customer project or an EPLAN example project to test with?

Find the right EPLAN API in the XML docs next to the assemblies (`C:\Program Files\EPLAN\Platform\<version>\Bin\
Eplan.EplApi.*Netu.xml`) and in `docs/03-eplan-api.md`. Do not invent API members.

## 2. Plan (get a yes)

Explain the plan in plain German in a few lines: what the button is called and where it is, what it does step by
step, what is shown, what happens in the special cases, what can be undone. Name what you are unsure about in
EPLAN's behaviour and that it will be checked in the test. Wait for the user's agreement.

## 3. Build it, step by step, each step its own commit

Use the example function (`PageDescriptions/`) as the pattern for structure, naming and comments.

1. **Core** – `src/<Core>/<Feature>/`: snapshot record(s), plan with outcome enum, planner, localised texts
   (`Text.T`). **Tests** – `tests/<Core.Tests>/<Feature>/`: every rule, every special case. `dotnet test` green →
   commit `feat(core): …`.
2. **AddIn** – `src/<AddIn>/<Feature>/`: reader (EPLAN → snapshots), writer (one undo step, `SafetyPoint` per object,
   verify each write), command (flow, logging), window (derives from `ConsultingWindow`, modal). New `case` in
   `ConsultingAction` (+ class summary), button(s) in `RibbonSetup` (English and German, SVG icon). Settings if agreed
   (`ConsultingSettings` + validation + tests, `SettingsWindow`). Build without warnings → commit
   `feat(<feature>): …`.
3. **Docs** – README.md: rows in "Funktionen", line in "Automatisierung". Commit `docs: …`.

Commit messages follow `CLAUDE.md` (English, Conventional Commits, body with what and why, the user as the only author,
no co-author or AI lines).

## 4. Hand over

Tell the user in German:

- what the function does now and where the button is;
- how to try it: `/testen` (it copies the add-in into EPLAN – EPLAN must be restarted, which you will ask before);
- a short numbered test list (normal case, each special case, Ctrl+Z);
- open points about EPLAN's behaviour to watch for.

After the user's test, read the log in `%LOCALAPPDATA%\<product>\Logs` and fix what did not work (`fix(…)` commits).
