# 4 · Mit Claude Code arbeiten

Claude Code programmiert, testet und dokumentiert das Add-in. Je klarer Sie beschreiben, was in EPLAN passieren soll,
desto besser wird das Ergebnis. Die Regeln dieses Projekts (Architektur, EPLAN-Besonderheiten, Commits) kennt Claude
aus `CLAUDE.md` – die müssen Sie **nicht** jedes Mal dazuschreiben.

## So beschreiben Sie eine Funktion gut

Beschreiben Sie in EPLAN-Begriffen, nicht in Programmierbegriffen. Hilfreich sind Antworten auf diese Fragen:

| Frage | Beispiel |
|---|---|
| **Was** soll passieren? | „Das Objektkennzeichen aus Zusatzfeld 1 in den Seitennamen übernehmen.“ |
| **Wofür** braucht der Kunde das? | „eBuild schreibt nur `/1`, der Seitenbaum ist dadurch flach.“ |
| **Welche Objekte?** | Seiten, Geräte/Funktionen, Verbindungen, Artikel, Klemmen, Kabel, SPS … |
| **Welcher Bereich?** | markiertes Projekt, markierte Seiten, alle offenen Projekte |
| **Welche Eigenschaften?** | Name wie in EPLAN angezeigt, z. B. „Zusatzfeld [1]“; wenn bekannt auch die ID aus dem Eigenschaftendialog |
| **Sonderfälle?** | leere Werte, schreibgeschützte Seiten, Namenskonflikte, falsche Projekteinstellung |
| **Vorschau?** | „Erst anzeigen, dann übernehmen.“ |
| **Einstellbar?** | „Das Zusatzfeld soll wählbar sein, Standard 1.“ |
| **Automatisch?** | „Soll auch per Skript nach eBuild laufen, ohne Meldung.“ |

### Beispiel

```text
Neue Funktion: Für alle Geräte (Funktionen) des markierten Projekts soll geprüft werden, ob ein Artikel
hinterlegt ist. Ergebnis als Tabelle mit Seite, BMK und Hinweis, als CSV exportierbar. Es wird nichts geändert.
Geräte, die nur in der 3D-Montageansicht platziert sind, sollen markiert werden. Testprojekt: eine Kopie meines
Demoprojekts. Stell mir Rückfragen und zeig mir den Plan, bevor du baust.
```

Claude stellt dann noch gezielte Rückfragen und schlägt einen Plan vor. **Lesen Sie den Plan** und sagen Sie
„ja“, „ja, aber …“ oder „nein, eigentlich meine ich …“. Erst danach wird gebaut.

## Rückmeldung nach dem Test

Schreiben Sie „Bring das Add-in in mein EPLAN, damit ich es testen kann.“ und probieren Sie die Funktion nach Claudes
Testliste aus. Schreiben Sie Claude dann, **was Sie gemacht und gesehen haben**:

- ✅ „Funktioniert. Die Schaltfläche soll aber ‚Kennzeichen übernehmen‘ heißen.“
- ✅ „Bei Seite =A1/3 kam: ‚EPLAN hat den neuen Namen abgelehnt: …‘. Die Seite gibt es doppelt.“
- ❌ „Geht nicht.“ (Claude muss dann erst nachfragen.)

Claude liest zusätzlich das Protokoll des Add-ins und sieht, was im Hintergrund passiert ist.

## Was Claude automatisch macht

- **Commits:** Jeder fertige Schritt wird automatisch gespeichert, mit einer englischen, fachlich formulierten
  Nachricht und **nur Ihrem Namen** als Autor. Sie sehen die Historie mit `git log` oder in VS Code unter
  *Quellcodeverwaltung*.
- **Tests:** Jede Regel bekommt automatische Tests; ohne grüne Tests wird nichts gespeichert.
- **Kommentare:** Der Code ist so kommentiert, dass ein Entwickler später versteht, warum etwas so ist.
- **Dokumentation:** `README.md` beschreibt das Add-in (Funktionen, Installation, Versionen) und wird mitgepflegt.
- **Zweisprachig:** Alle Texte im Add-in gibt es auf Deutsch und Englisch.

## Was Claude nur nach Rückfrage macht

- EPLAN schließen oder neu starten (Sie könnten ungespeicherte Arbeit offen haben).
- Projekte öffnen oder ändern.
- Auf GitHub hochladen (Push).
- Git-Name und -E-Mail einstellen.
- Die Beispielfunktion entfernen.

## Gute Gewohnheiten

- **Immer mit Projektkopien testen**, nie mit dem Original des Kunden.
- **Eine Funktion nach der anderen.** Erst wenn eine fertig und getestet ist, die nächste beginnen.
- **Lieber nachfragen lassen.** Wenn Claude fragt, ist das gut – lieber eine Rückfrage zu viel als ein falsches
  Add-in beim Kunden.
- **Keine Zugangsdaten** (Passwörter, Lizenzschlüssel) in den Chat schreiben, keine vertraulichen Kundendaten, die
  nicht nötig sind.
- **Nach jeder Sitzung hochladen lassen** („Bitte auf GitHub hochladen“), damit nichts verloren geht.

## Nützliche Sätze

| Sie möchten … | Schreiben Sie … |
|---|---|
| wissen, was das Add-in gerade kann | „Was kann das Add-in im Moment?“ |
| wissen, was zuletzt geändert wurde | „Was hast du zuletzt geändert?“ |
| eine Änderung zurücknehmen | „Nimm die letzte Änderung an der Vorschau wieder zurück.“ |
| den Text einer Meldung ändern | „Die Meldung ‚…‘ soll lauten: ‚…‘.“ |
| das Beispiel loswerden | „Entferne die Beispielfunktion Seitenbeschreibungen.“ |
| den Installer | „Erstelle eine neue Version mit Installer für den Kunden.“ |
| ein Problem melden | „Problem: Beim Klick auf … kam die Meldung … Protokoll: <Pfad>“ |
