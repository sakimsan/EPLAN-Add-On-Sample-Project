# 7 · Programmieren: die Grundlagen

Für ein eigenes Add-in müssen Sie nicht programmieren können, den Code schreibt Claude Code. Wer aber versteht, was im
Code passiert, beschreibt Funktionen genauer, erkennt Fehler früher und kann Kleinigkeiten selbst ändern.

Diese Anleitung setzt keine Vorkenntnisse voraus. Alle Beispiele stammen aus der Beispielfunktion
*Seitenbeschreibungen bereinigen*, Sie können also jede Stelle öffnen und nachlesen.

1. [Die wichtigsten Begriffe](#die-wichtigsten-begriffe)
2. [Was bei einem Klick passiert](#was-bei-einem-klick-passiert)
3. [Acht Grundregeln](#acht-grundregeln)
4. [Drei Übungen](#drei-übungen)
5. [Mit Claude lernen](#mit-claude-lernen)

> Haben Sie die Beispielfunktion aus Ihrem Add-in schon entfernt? Dann öffnen Sie die Dateien in der
> [Vorlage auf GitHub](https://github.com/sakimsan/EPLAN-Add-On-Sample-Project).

---

## Die wichtigsten Begriffe

Das Add-in ist in der Sprache **C#** geschrieben (gesprochen „C sharp“). Mit diesen sieben Begriffen können Sie den
größten Teil des Codes lesen.

### Variable: ein Name für einen Wert

```csharp
var settings = AddInSettings.Load();
```

„Lade die Einstellungen und nenne sie ab jetzt `settings`.“ Rechts vom `=` steht, woher der Wert kommt, links sein Name.

### Bedingung: nur wenn …

```csharp
if (options.CollapseSpaces)
{
    result = SpaceRuns().Replace(result, " ");
}
```

„Wenn die Regel *Mehrere Leerzeichen durch eines ersetzen* eingeschaltet ist, wende sie an.“ Was zwischen `{` und `}`
steht, läuft nur, wenn die Bedingung stimmt.

### Schleife: für jedes …

```csharp
foreach (var page in project.Pages)
```

„Mach das Folgende für jede Seite des Projekts.“ Ob es 5 oder 5000 Seiten sind, ist dem Code egal.

### Methode: ein Arbeitsschritt mit Namen

```csharp
public static string Clean(string text, CleanupOptions options)
```

Eine Methode bekommt etwas, arbeitet damit und gibt etwas zurück. `Clean` bekommt einen Text und die gewählten Regeln
und gibt den bereinigten Text zurück (`string` bedeutet Text).

### Klasse: zusammengehörige Methoden

```csharp
public static partial class DescriptionCleaner
```

Eine Klasse bündelt, was zu einer Aufgabe gehört, meist in einer eigenen Datei mit demselben Namen. `DescriptionCleaner`
steht in [DescriptionCleaner.cs](../src/Consulting.Sample.Core/PageDescriptions/DescriptionCleaner.cs) und kann genau
eines: Beschreibungen bereinigen.

### Record: ein Datenblatt

```csharp
public sealed record PageSnapshot(string Id, string FullName, string StoredDescription, bool WriteProtected);
```

Ein Record hält nur Daten. Dieser beschreibt eine Seite: Kennung, voller Name, Beschreibung und ob sie schreibgeschützt
ist (`bool` bedeutet ja oder nein).

### Test: eine Behauptung, die der Computer prüft

```csharp
[InlineData("Motor   control", "Motor control")]
```

„Aus `Motor   control` muss `Motor control` werden.“ Stimmt das nach einer Änderung nicht mehr, meldet der Test es
sofort, ohne dass Sie EPLAN öffnen.

### Was Ihnen sonst noch begegnet

| Zeichen | Bedeutung |
|---|---|
| `// …` und `/// …` | Kommentar für Menschen. Der Computer überspringt ihn. Hier steht, **warum** etwas so ist. |
| `;` | Ende einer Anweisung, wie ein Punkt am Satzende. |
| `=` und `==` | `=` weist einen Wert zu, `==` vergleicht zwei Werte. |
| `!` und `!=` | „nicht“ und „ist ungleich“. |
| `&&` und `\|\|` | „und“ und „oder“. |
| `null` | „nichts da“, z. B. wenn kein Projekt offen ist. |
| `return` | Die Methode ist fertig und gibt ihr Ergebnis zurück. |
| `Text.T("…", "…")` | Ein Text für den Benutzer: zuerst Englisch, dann Deutsch. |

---

## Was bei einem Klick passiert

Sie klicken in EPLAN auf **Beschreibungen bereinigen**. Öffnen Sie die Dateien der Reihe nach und suchen Sie die
genannte Stelle, dann sehen Sie den ganzen Weg:

| | Was passiert | Datei | Stelle |
|---|---|---|---|
| 1 | Die Schaltfläche startet den Befehl `cleanup`. | [RibbonSetup.cs](../src/Consulting.Sample.AddIn/Ui/RibbonSetup.cs) | `s_groups` |
| 2 | Das Add-in erkennt den Befehl und startet die passende Funktion. | [ConsultingAction.cs](../src/Consulting.Sample.AddIn/Actions/ConsultingAction.cs) | `Execute` |
| 3 | Die Funktion ruft die nächsten Schritte nacheinander auf. | [CleanupCommand.cs](../src/Consulting.Sample.AddIn/PageDescriptions/CleanupCommand.cs) | `Run` |
| 4 | **Lesen:** alle Seiten des Projekts aus EPLAN holen. | [ProjectPages.cs](../src/Consulting.Sample.AddIn/PageDescriptions/ProjectPages.cs) | `Read` |
| 5 | **Planen:** für jede Seite entscheiden, ob sich etwas ändert. | [CleanupPlanner.cs](../src/Consulting.Sample.Core/PageDescriptions/CleanupPlanner.cs) | `PlanPage` |
| 6 | **Schreiben:** die geplanten Änderungen in EPLAN speichern und nachprüfen. | [DescriptionWriter.cs](../src/Consulting.Sample.AddIn/PageDescriptions/DescriptionWriter.cs) | `Apply` |
| 7 | **Zeigen:** das Ergebnis als Tabelle. | [CleanupReportWindow.cs](../src/Consulting.Sample.AddIn/PageDescriptions/CleanupReportWindow.cs) | `ShowResult` |

Beginnen Sie mit Datei 3. Sie ist kurz und liest sich fast wie eine Inhaltsangabe der ganzen Funktion.

---

## Acht Grundregeln

Diese Regeln haben sich in Add-ins im Kundeneinsatz bewährt. Sie helfen auch, wenn Sie nur beschreiben und testen: Mit
ihnen wissen Sie, wonach Sie Claude fragen können.

### 1. Erst lesen, dann planen, dann schreiben

Das Add-in entscheidet zuerst für alle Seiten, was passieren soll, und ändert erst danach etwas. Nur deshalb gibt es
eine **Vorschau**, und nur deshalb fällt ein Problem auf, bevor das Projekt halb geändert ist.

### 2. Regeln von EPLAN trennen

Alles, was entschieden wird, steht in `Core`. Dieser Teil kennt EPLAN nicht, deshalb prüfen ihn die Tests in Sekunden.
Der Teil `AddIn` liest nur, fragt `Core` und schreibt. Mehr dazu in [Architektur](02-architektur.md).

### 3. Alles muss rückgängig gehen

```csharp
using var undo = undoManager.CreateUndoStep();
```

Ein ganzer Lauf ist **ein** Rückgängig-Schritt. Ein Strg+Z stellt das Projekt wieder her, auch nach 5000 Seiten.

### 4. Mit Sonderfällen rechnen

Der Normalfall ist schnell programmiert, Fehler stecken fast immer in den Ausnahmen. Fragen Sie sich bei jeder Funktion:

| Sonderfall | Was sich bewährt hat |
|---|---|
| Ein Wert ist leer. | Die Seite in Ruhe lassen. |
| Eine Seite ist schreibgeschützt. | Überspringen und im Ergebnis melden. |
| Es ist kein Projekt markiert. | Eine verständliche Meldung, was zu tun ist. |
| Zwei Seiten bekämen denselben Namen. | Vor dem Schreiben für das ganze Projekt prüfen, die betroffenen Seiten nicht ändern und melden. |
| Das Projekt ist auch in einer anderen EPLAN-Sitzung oder bei einem anderen Benutzer offen. | EPLAN kann das Projekt dann nicht zum Ändern sperren (Fehler `S514085`). Zum reinen Lesen keine Sperre anfordern, sonst scheitert sogar eine Anzeige. |
| Der Benutzer bricht ab. | Erledigte Seiten behalten, die übrigen als abgebrochen melden. |

### 5. Fehler abfangen und protokollieren

```csharp
catch (Exception ex)
```

`try` heißt „versuche das“, `catch` heißt „und wenn es schiefgeht, mach das hier“. Ein Fehler, den niemand abfängt, kann
die ganze EPLAN-Sitzung beenden. Deshalb fängt das Add-in jeden Fehler ab, zeigt eine Meldung und schreibt die
Einzelheiten ins [Protokoll](06-fehlerbehebung.md#das-protokoll).

### 6. Nach dem Schreiben nachprüfen

EPLAN kann einen Wert ablehnen oder anders speichern als erwartet. Das Add-in liest deshalb jede geschriebene
Beschreibung noch einmal. Nur wenn sie stimmt, gilt die Seite als bereinigt.

### 7. Nachschlagen statt raten

Die Seitenbeschreibung heißt in der EPLAN-API wirklich `PAGE_NOMINATIOMN`, mit Tippfehler. So etwas kann niemand
erraten, auch Claude nicht. Was die API kann, steht in ihrer Dokumentation; was schon gelernt wurde, in
[EPLAN-API: Hinweise und Erfahrungen](03-eplan-api.md).

### 8. Kleine Schritte, jeder mit Test

Eine Änderung, ein Test, speichern, dann die nächste. Geht etwas kaputt, liegt es am letzten Schritt. Wer zehn Dinge auf
einmal ändert, sucht hinterher an zehn Stellen.

---

## Drei Übungen

Hier dürfen Sie selbst tippen. Kaputt machen können Sie nichts: Am Ende werden alle Änderungen verworfen.

**Vorher:** Starten Sie in VS Code *Terminal > Aufgabe ausführen… > 3 Testen*. Alle Tests müssen bestanden sein. Prüfen Sie
außerdem links unter *Quellcodeverwaltung*, dass dort **keine** Änderungen stehen. Sonst gingen sie beim Verwerfen mit
verloren.

### Übung 1: einen Text ändern

1. Öffnen Sie [RibbonSetup.cs](../src/Consulting.Sample.AddIn/Ui/RibbonSetup.cs) und suchen Sie (Strg+F) nach
   `"Beschreibungen bereinigen"`.
2. Machen Sie daraus `"Texte aufräumen"`. Die Anführungszeichen bleiben stehen. Speichern Sie mit Strg+S.
3. Starten Sie *Terminal > Aufgabe ausführen… > 2 Bauen*. Am Ende muss `0 Fehler` stehen.

Fehlt ein Anführungszeichen oder ein Komma, nennt die Meldung Datei und Zeile. Probieren Sie es ruhig aus, das gehört zum
Programmieren dazu.

Wenn Sie das Ergebnis sehen möchten, schreiben Sie Claude: „Bring das Add-in in mein EPLAN, damit ich es testen kann.“

### Übung 2: einen Test schreiben

Die Bereinigung soll künftig auch den Punkt am Ende entfernen. Sie beginnen mit dem Test, denn er beschreibt, was Sie
haben möchten.

1. Öffnen Sie
   [DescriptionCleanerTests.cs](../tests/Consulting.Sample.Core.Tests/PageDescriptions/DescriptionCleanerTests.cs).
2. Fügen Sie vor der **letzten** Zeile (der schließenden Klammer `}`) ein:

   ```csharp

       [Theory]
       [InlineData("Motor control.", "Motor control")]
       [InlineData("Motor control .", "Motor control")]
       [InlineData("Motor 3.5 kW", "Motor 3.5 kW")]
       public void A_full_stop_at_the_end_is_removed(string text, string expected) =>
           Assert.Equal(expected, DescriptionCleaner.Clean(text, s_defaults));
   ```

3. Starten Sie *3 Testen*. Zwei Tests schlagen fehl, und genau das ist richtig: Die Regel gibt es noch nicht. Die Meldung
   zeigt unter `Expected`, was Sie wollten, und unter `Actual`, was herauskam.

Der dritte Fall ist schon grün. Er passt darauf auf, dass der Punkt **mitten** im Text stehen bleibt.

### Übung 3: die Regel schreiben

1. Öffnen Sie [DescriptionCleaner.cs](../src/Consulting.Sample.Core/PageDescriptions/DescriptionCleaner.cs) und suchen Sie
   `if (options.TrimEnds)`.
2. Fügen Sie in den Klammern darunter eine zweite Zeile ein, sodass dort steht:

   ```csharp
           if (options.TrimEnds)
           {
               result = SpacesAtLineEnds().Replace(result, string.Empty).Trim();
               result = result.TrimEnd('.', ' ', '\t', '\r', '\n');
           }
   ```

   `TrimEnd` entfernt die genannten Zeichen am Ende des Textes: Punkt, Leerzeichen, Tabulator (`\t`) und Zeilenumbruch
   (`\r`, `\n`).
3. Starten Sie *3 Testen*. Jetzt sind alle Tests grün.

**Zum Nachdenken:** Warum nicht einfach nur `TrimEnd('.')`? Ändern Sie die Zeile und testen Sie noch einmal. Aus
`Motor control .` wird dann `Motor control` mit einem Leerzeichen am Ende, und der Test merkt es.

**Und noch einer:** Was passiert mit `Klemmen, Kabel usw.`? Auch dieser Punkt verschwindet, obwohl er dorthin gehört. Das
ist ein Sonderfall (Grundregel 4), den kein Test finden kann, solange niemand an ihn denkt. In einem echten Add-in würde
man die Regel deshalb in den Einstellungen abschaltbar machen.

### Aufräumen

Unter *Quellcodeverwaltung* die drei geänderten Dateien ansehen (ein Klick zeigt vorher und nachher), dann
**Alle Änderungen verwerfen**. Oder schreiben Sie Claude: „Verwirf meine Änderungen aus den Übungen.“

---

## Mit Claude lernen

Claude erklärt auch, statt nur zu bauen. Diese Prompts helfen dabei:

| Sie möchten … | Prompt |
|---|---|
| eine Datei verstehen | „Erkläre mir `CleanupPlanner.cs` Schritt für Schritt, ohne Fachbegriffe.“ |
| eine Übung selbst lösen | „Ich mache Übung 3 aus der Grundlagen-Anleitung. Gib mir nur Tipps, nicht die Lösung.“ |
| eine Fehlermeldung verstehen | „Was bedeutet diese Meldung, und wo soll ich nachsehen? <Meldung>“ |
| Sonderfälle finden | „Welche Sonderfälle habe ich bei meiner Funktion vergessen?“ |
| eine Änderung nachvollziehen | „Zeig mir, was du gerade geändert hast, und erkläre mir, warum.“ |
