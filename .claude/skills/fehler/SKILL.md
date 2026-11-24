---
name: fehler
description: Analyses a problem the consultant or a customer had with the add-in (description, error message, screenshot or log file) and fixes the cause with a test. Use when the user reports that something in the add-in did not work, showed an error or behaved unexpectedly.
argument-hint: "<was passiert ist, Fehlermeldung oder Pfad zur Protokolldatei>"
---

# Analyse and fix a problem

The report: `$ARGUMENTS`

## 1. Collect the facts

- What did the user do (button, project, selection), what did they expect, what happened? Ask for the exact wording
  of a message or a screenshot if it is missing.
- The log: on this computer `%LOCALAPPDATA%\<AddInInfo.ProductName>\Logs\<AddInInfo.LogFilePrefix>-<yyyyMMdd>.log`;
  from a customer, the file they sent. Every command run is one INFO line with its summary, every problem object a
  WARN line, every bug an ERROR line with the stack trace.
- The add-in's version is in the log ("… started") and in *Info*; it ends with the git commit
  (`1.2.0+1a2b3c4d5e`). If it is older than `HEAD`, check with `git log <commit>..HEAD` whether it is already fixed.
  `-dirty` means the build had uncommitted changes.

## 2. Find the cause

- ERROR with stack trace → the file and line in the code.
- WARN or a wrong result → the rule in Core: reproduce it with a unit test from the values in the log first.
- Behaviour of EPLAN itself (API returns something unexpected) → check the API docs (`Eplan.EplApi.*Netu.xml`) and
  `docs/03-eplan-api.md`; note the finding as a comment in the code and, if general, in `docs/03-eplan-api.md`.

## 3. Fix

- Fix the cause, not only the symptom in this one project. Add the unit test that would have caught it.
- Build without warnings, tests green, commit `fix(<scope>): <what is fixed, from the user's view>` with the cause in
  the body.
- Offer `/testen`, and when the customer needs it, `/release` (patch version).

## 4. Report (German, short)

What happened, why (in plain words), what is fixed, whether the customer needs a new version – and a short reply text
the consultant can send to the customer.
