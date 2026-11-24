---
name: einrichten
description: Turns the template into the consultant's own add-in for a customer (unique names, ribbon tab, installer upgrade code) with tools/setup-addin.ps1. Use once, right after the repository was forked or downloaded, when the user wants to start a new add-in.
argument-hint: "[Kunde, z. B. Muster Anlagenbau] [Registerkarte]"
disable-model-invocation: true
---

# Set up the add-in for a customer

The user wants to start a new add-in from the template. Arguments (may be empty): `$ARGUMENTS`

## 1. Check the state

1. `powershell -NoProfile -ExecutionPolicy Bypass -File tools\setup-addin.ps1 -Status`
   - Already set up: tell the user the add-in's names and that a set-up add-in is never renamed. Stop.
2. `powershell -NoProfile -ExecutionPolicy Bypass -File tools\check-environment.ps1`
   - Something marked FEHLT: explain in plain German what is missing and how to get it (the script prints it). For a
     missing git name/e-mail, ask the user for both and, with their consent, set them with
     `git config --global user.name "…"` and `git config --global user.email "…"`. Continue only when nothing
     required is missing.
3. `git status --porcelain` must be empty (the setup must be its own commit). If not, show the user what is changed
   and ask what to do.

## 2. Agree on the names

Derive proposals from the arguments and ask the user to confirm them in one question (AskUserQuestion when available):

| Parameter | Rule | Example |
|---|---|---|
| `-Name` | PascalCase, only A–Z a–z 0–9, starts with a capital, no umlauts (ä→ae, ö→oe, ü→ue, ß→ss) | `MusterAnlagenbau` |
| `-DisplayName` | the customer or product as people write it; letters (umlauts allowed), digits, spaces, `. _ ( ) -` | `Muster Anlagenbau` |
| `-TabName` | the ribbon tab the customer sees; must not be the tab of another add-in (never just "Consulting") | `Consulting Muster Anlagenbau` |

Explain briefly why the names matter: EPLAN runs all add-ins together, so every add-in needs its own names, and they
cannot be changed after the first delivery.

## 3. Run it

1. Show the plan without changing anything:
   `powershell -NoProfile -ExecutionPolicy Bypass -File tools\setup-addin.ps1 -Name <Name> -DisplayName "<DisplayName>" -TabName "<TabName>" -DryRun`
2. Run it for real (same command without `-DryRun`). The script renames, builds, runs the tests and commits
   (`chore: set up the add-in for …`) with the user's git identity. Do not add a commit of your own for it.
3. If it fails, read the message: it says what is wrong. Fix the cause (never edit the script to get past a check)
   and run it again; when the renaming happened but the build failed, the changes are not committed yet – fix the
   build, then commit with the script's message.

## 4. Tell the user (German, short)

- The add-in is now called `<Product>`, with the ribbon tab `<TabName>`; README.md describes it.
- It still contains the example function "Seitenbeschreibungen bereinigen" as a pattern; it is removed once the own
  functions are done.
- Next step: describe the first function with `/funktion <Beschreibung>`. Offer to try the example function in EPLAN
  first (`/testen`).
- If the repository has a GitLab remote, mention that pushing is possible when they want it (do not push).
