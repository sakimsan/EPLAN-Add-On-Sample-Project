---
name: release
description: Publishes a new version of the add-in - raises the version, updates the version table in README.md, builds the MSI installer, commits and tags the release. Use when the user wants to deliver the add-in to a customer or asks for an installer.
argument-hint: "[patch|minor|major oder Versionsnummer]"
disable-model-invocation: true
---

# Release a version

Requested: `$ARGUMENTS`

## 1. Preconditions

- `tools\setup-addin.ps1 -Status` must not report the template: an installer of the template would replace other
  add-ins at the customer. Offer `/einrichten` instead.
- `git status --porcelain` empty (everything committed). Otherwise commit the finished work first (own commits).
- `dotnet build` without warnings, `dotnet test --solution <the .slnx>` green.

## 2. Version

Read `<Version>` from `Directory.Build.props` and the changes since the last tag (`git describe --tags --abbrev=0`,
`git log <tag>..HEAD --oneline`; no tag yet → the whole history after the setup commit).

Propose the new version and let the user confirm:

- only fixes → patch (1.0.0 → 1.0.1)
- new functions → minor (1.0.1 → 1.1.0)
- incompatible changes (settings or behaviour customers rely on) → major
- the first delivery stays 1.0.0 when no version was ever tagged

The version must be **higher** than every version the customer has, or Windows Installer will not update.

## 3. Change and build

1. Set `<Version>` in `Directory.Build.props`.
2. README.md, table "Versionen": a row on top with version, today's date (`yyyy-MM-dd`) and the changes in plain German
   from the customer's point of view.
3. If the add-in's purpose is clear, check that the description in `installer/Package.wxs` (`ARPCOMMENTS`) and
   `installer/Notes.rtf` (RTF: umlauts as `\'e4 \'f6 \'fc \'c4 \'d6 \'dc \'df`) fits.
4. `powershell -NoProfile -ExecutionPolicy Bypass -File tools\build-installer.ps1` (runs the tests itself).
5. Commit `build: release version <version>` (body: the changes since the last version), then
   `git tag -a v<version> -m "Version <version>"`.

## 4. Hand over (German)

- Path of the MSI: `artifacts\installer\<name>-<version>.msi` (not in git – keep it, e.g. in the customer's project
  folder).
- How the customer installs and registers it: `docs/05-release-und-installation.md` (just for me / all users, silent
  installation, registration per user, update, uninstall).
- Offer to push commits and tag to GitLab (`git push`, `git push --tags`) – only on the user's yes.
