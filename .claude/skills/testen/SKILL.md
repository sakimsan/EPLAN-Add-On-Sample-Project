---
name: testen
description: Builds the add-in, runs the unit tests and copies it into the local EPLAN (registering it the first time), then guides the consultant through a test in EPLAN and evaluates the add-in's log afterwards. Use when the user wants to try the add-in or a new function in EPLAN.
argument-hint: "[was getestet werden soll]"
---

# Try the add-in in EPLAN

What to test (may be empty – then the last changed function): `$ARGUMENTS`

## 1. Build and test

`dotnet build` (no warnings) and `dotnet test --solution <the .slnx>` must pass. If not, fix it first.

## 2. Copy into EPLAN – ask first

Check whether EPLAN runs (`tasklist /FI "IMAGENAME eq EPLAN.exe"` or `Get-Process EPLAN`). EPLAN locks the add-in, so
it has to be closed for copying.

- **EPLAN runs:** ask the user: "EPLAN muss dafür neu gestartet werden. Ist alles gespeichert? Soll ich EPLAN jetzt
  schließen und neu starten?" Only on yes:
  `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -RestartEplan`
  (EPLAN is closed like a click on its close button, never killed; if a dialog blocks it, the script stops – tell
  the user to close the dialog.)
- **EPLAN closed, add-in never registered on this computer** (first time, or the ribbon tab never appeared):
  `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1 -Register` – starts EPLAN and registers it.
- **EPLAN closed, registered before:** `powershell -NoProfile -ExecutionPolicy Bypass -File tools\deploy.ps1`, then the
  user starts EPLAN.

Never copy into a folder of the installed MSI of another add-in; the script refuses that by itself.

## 3. Guide the test (German)

Give the user a short numbered list:

1. Wait until the ribbon tab `<tab name from AddInInfo.RibbonTabName>` appears (a few seconds after EPLAN started).
2. Recommend a **copy** of a project (never a customer's original).
3. The concrete clicks for the function, what should happen, and every special case (write-protected page,
   read-only project, nothing selected, cancel in the progress bar).
4. Ctrl+Z must undo the whole run in one step.
5. Ask the user to tell you what they saw – also messages, with their wording.

## 4. Evaluate

Read today's log: `%LOCALAPPDATA%\<product name from AddInInfo.ProductName>\Logs\<log prefix>-<yyyyMMdd>.log`
(e.g. with `Get-Content -Tail 100`). Compare with what the user reported. For a bug: explain the cause in plain words,
fix it with a test in Core where possible, commit `fix(<scope>): …`, and repeat from step 1.
