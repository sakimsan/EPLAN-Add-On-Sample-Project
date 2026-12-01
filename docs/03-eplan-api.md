# 3 · EPLAN-API: Hinweise und Erfahrungen

Was beim Entwickeln von Add-ins für EPLAN Electric P8 2027 gelernt wurde, meist im Live-Test in EPLAN 2027.0.3.
Claude Code liest diese Datei, bevor es EPLAN-Code schreibt. Neue Erkenntnisse gehören hier hinein, mit kurzer
Begründung, wie sie gefunden wurden – ohne Kundennamen.

**API-Dokumentation:** Neben den Assemblies liegt die XML-Dokumentation jedes Members:
`C:\Program Files\EPLAN\Platform\<version>\Bin\Eplan.EplApi.*Netu.xml` (z. B. `Eplan.EplApi.DataModelNetu.xml`).
Suchen statt raten.

---

## Laden, Registrieren, Identität

| Thema | Verhalten | Folge im Code |
|---|---|---|
| Dateiname | EPLAN lädt nur `Eplan.EplAddin.<Name>.dll`. | `AssemblyName` im AddIn-Projekt. |
| Ein Prozess | Alle Add-ins laufen in einem Prozess und Ladekontext. Gleichnamige Assemblies zweier Add-ins binden aneinander. | Jede DLL trägt den Namen des Add-ins (`Consulting.<Name>.Core`). NuGet-Pakete nur nach Rücksprache. |
| API-Assemblies | EPLAN bringt sie mit; eine zweite Kopie im Add-in-Ordner führt zu Ladefehlern. | Nur Compile-Referenzen (`<EplanApi Include="…"/>`, `Private=false`); `build-installer.ps1` prüft das. |
| Sperre | EPLAN sperrt die geladene DLL bis zum Beenden. | Nie aus `bin\` laden; `deploy.ps1` kopiert in den Installationsordner, EPLAN muss dafür zu sein. |
| Registrierung | `EPLAN.exe /Variant:"Electric P8" EplApiModuleActionNet /register:"<dll>"` registriert für den aktuellen Windows-Benutzer. Pro Benutzer, nach EPLAN-Updates erneut. | `Consulting.<Name>.Register.exe`, Startmenü-Eintrag, `deploy.ps1 -Register`. |
| Installationen finden | `HKLM\SOFTWARE\EPLAN\Eplan W3\Platform\<version>\InstallInfo\Directories\Binaries` = `BIN=<Ordner>\?-r`; Produktvarianten als Unterschlüssel von `Eplan W3`. | `Core/Setup/EplanSetup.cs` (getestet). |
| .NET | EPLAN 2027 läuft auf .NET 8 (Desktop Runtime), 64 Bit. | `net8.0-windows`, `x64`. |

## Actions und Lebenszyklus

- EPLAN registriert jede öffentliche, nicht abstrakte `IEplAction` – aber **nur die, die beim Registrieren
  existierten**. Später hinzugefügte Actions bleiben unbekannt, bis der Benutzer neu registriert.
  → **Genau eine** Action, jede Funktion ist ein `/command:`. Keine abstrakte Basisklasse, die `IEplAction`
  implementiert (EPLAN versucht sonst, sie zu instanziieren).
- Action-Namen sind EPLAN-weit eindeutig; ein gleichnamiger zweiter Name überschreibt (höhere `Ordinal` gewinnt).
- **Ausnahmen dürfen EPLAN nie erreichen.** Aus einem Klick im Menüband kann eine unbehandelte Ausnahme die Sitzung
  beenden. `ConsultingAction.Execute` fängt alles.
- `OnInitGui` (und damit das Menüband) läuft nach einer Registrierung bei laufendem EPLAN erst beim **nächsten
  Start**; Actions sind sofort da. `/command:ribbon` baut die Registerkarte sofort.
- Parameter: `ActionCallingContext.GetParameters()` listet die Namen, `GetParameter(name, ref value)` liest.
  Aufruf: `Action /name:wert /anderer:wert`.

## Menüband (Ribbon)

- EPLAN stellt sein **gespeichertes** Menüband erst **nach** `OnInitGui` wieder her und ersetzt dabei eine schon
  gebaute Registerkarte ohne Fehlermeldung. Beobachtet: innerhalb weniger Sekunden.
  → `RibbonSetup.Ensure` wartet (8 s, `DispatcherPriority.ApplicationIdle`), baut, prüft danach mehrmals und baut neu,
  falls EPLAN ersetzt hat. Bitte nicht „vereinfachen“.
- Gespeicherte Kopien älterer Versionen bleiben erhalten → vor dem Bauen alle Registerkarten mit dem eigenen Namen
  entfernen. **Darum muss der Name eindeutig sein.**
- Symbole: SVG als Text (`new RibbonIcon(svg) { IsLarge = … }`), EPLAN zeichnet sie selbst. 24×24, Strich `#1C6EA4`.
- Beschriftung und Tooltip als `MultiLangString` (de_DE + en_US) – EPLAN zeigt die Sprache der Oberfläche.
- Text einer vorhandenen Schaltfläche lässt sich nicht ändern; ein neu gesetztes Symbol wird angenommen, aber nicht
  gezeichnet (EPLAN 2027.0.3). Für veränderliche Anzeigen die Schaltfläche ersetzen.

## Projekt, Auswahl, Sprache

- Aktuelles Projekt: `new SelectionSet { LockSelectionByDefault = false }.GetCurrentProject(true)`
  (`true` = bei mehreren markierten Projekten fragt EPLAN nach). `null` = kein Projekt offen.
- Markierte Seiten: `SelectionSet.GetSelectedPages()` (auch die im Editor offene Seite), nach Projekt filtern.
- `Project.IsReadOnly` vor dem Schreiben prüfen; `Page.WriteProtected` je Seite.
- Stabile Kennung eines Objekts während der Sitzung: `ToStringIdentifier()`.
- Oberflächensprache: `new Languages().GuiLanguage.GetNumber()` → `ISOCode.Language.L_de_DE`.
- Geschlossene Projekte für eine Suche: `ProjectManager.OpenProject(pfad, OpenMode.ReadOnly, false)` – das `false`
  verhindert ein automatisches Hochrüsten der Datenbank. Danach wieder schließen.

## Objekte finden (Geräte, Funktionen, Auswahl)

Aus der API-Dokumentation von EPLAN 2027.0.3 abgeleitet. Die Vorlage nutzt das noch nicht, deshalb wurde es nicht
live getestet. Beim ersten Einsatz prüfen und die Erkenntnis hier eintragen.

- Suchen im Projekt: `new DMObjectsFinder(project)`. Der Konstruktor **ohne** Projekt wirft immer
  `NotImplementedException`.
  - Funktionen: `GetFunctions(filter)` mit einem `FunctionsFilter`. Filtern lässt sich nach `FunctionCategory`,
    `IsPlaced` (nur auf einer Seite platzierte), `Page` und `Name` (+ `ExactNameMatching`). Der Filter hält nativen
    Speicher, also `using`.
  - Seiten: `GetPages(PagesFilter)`, für alle Seiten genügt `project.Pages`.
- Eine Funktion: `VisibleName` (wie EPLAN sie anzeigt), `IsMainFunction` (Haupt- oder Hilfsfunktion), `Page` (aus
  `Placement`), `ArticleReferences` (Artikel), `Properties.FUNC_…` (Eigenschaften), `WriteProtected`.
- Im grafischen Editor oder im Navigator markierte Objekte: `new SelectionSet().Selection` (die gesamte Auswahl des
  aktiven Fensters). Nach Typ filtern (`.OfType<Function>()`) und die Objekte wie Seiten in Snapshots lesen.
- Eine vorhandene EPLAN-Action aus dem Add-in starten: `new CommandLineInterpreter().Execute("Action /param:wert")`
  liefert `true` bei Erfolg. Vorher prüfen, dass es keine API für dieselbe Aufgabe gibt.

## Dateien exportieren und importieren

- Dateidialoge: `Microsoft.Win32.SaveFileDialog` / `OpenFileDialog` (WPF), mit dem Add-in-Fenster bzw.
  `NativeWindow.EplanFrame` als Besitzer. Sonst geht der Dialog hinter EPLAN verloren.
- CSV für Excel in deutscher Einstellung: Trennzeichen `;`, Kodierung UTF-8 **mit** BOM
  (`new UTF8Encoding(true)`). Ohne BOM zeigt Excel Umlaute falsch an. Felder mit `;`, `"` oder Zeilenumbruch in `"…"`
  setzen, innere `"` verdoppeln. Die Umwandlung in CSV-Text gehört in Core und bekommt Tests.
- Ist die Zieldatei in Excel geöffnet, scheitert das Schreiben mit `IOException`. Das als `ConsultingException`
  melden („Datei ist geöffnet, bitte schließen“), nicht als Fehler des Add-ins.
- Nie ungefragt in den Projektordner des Kunden schreiben. Den Ordner wählt der Benutzer, und das Add-in merkt sich den
  zuletzt gewählten in den Einstellungen.

## Eigenschaften lesen und schreiben

- `PropertyValue`, `MultiLangString`, `Languages`, `Progress`, `UndoManager`, `RibbonBar` halten nativen Speicher →
  immer `using`.
- Namen sind EPLANs, Tippfehler inklusive: `PAGE_NOMINATIOMN` ist die Seitenbeschreibung.
- **Mehrsprachige Eigenschaften** (Beschreibungen, Zusatzfelder …): mit `ToMultiLangString()` lesen. Mit `ToString()`
  gelesen liefert z. B. ein Zusatzfeld die Speicherform `??_??@-1-1;`.
  - Speicherform: `de_DE@Text;en_US@Text;`, `??_??` = sprachunabhängig. `GetAsString()` liest, `SetAsString()` schreibt
    sie. Ein `;` im Text bleibt erhalten (Ende eines Eintrags ist `;` vor dem nächsten `xx_XX@`).
  - `GetStringToDisplay(sprache)` liefert, was EPLAN anzeigen würde.
  - Auf der Speicherform arbeiten (`Core/PageDescriptions/MultiLanguageText.cs`), dann gehen keine Sprachen verloren.
- Schreiben: Zuweisung an die Eigenschaft, `page.Properties.PAGE_NOMINATIOMN = multiLangString;` (implizite
  Umwandlung aus `string`, `int`, `double`, `bool`, `MultiLangString`).
- **Namensteile von Seiten** (`PAGE_OBJECTCODE` …) über `Page.NameParts` setzen und mit `Page.SetName(nameParts)`
  anwenden; als **string** zuweisen – als `MultiLangString` speichert EPLAN `de_DE@-1-2;` als Kennzeichen.
  `SetName` lehnt einen schon vergebenen Namen ab; tauschen zwei Seiten ihre Namen (A→B, B→A), zuerst eine Seite
  unter einem freien Zwischennamen parken.
- Benutzerdefinierte Eigenschaften: `new AnyPropertyId(project, "Firma.Eigenschaft")`, `AsInt == 0` = gibt es nicht.
- Projekteinstellung Seitenbaum: Eigenschaft `PROJ_PDD_PAGES_HIERARCHY` (#10092), nicht die Einstellung
  `EnfMVC.PDDs.PageHierarchy.ColEntries`. Der Seitennavigator zeigt eine Änderung erst nach erneutem Öffnen des
  Projekts.

## Änderungen am Projekt

```csharp
using var undoManager = new UndoManager();
using var undo = undoManager.CreateUndoStep();          // der ganze Lauf = ein Strg+Z
undo.SetUndoDescription(Text.T("…", "…"));

foreach (var seite in geplant)
{
    using var safety = SafetyPoint.Create();            // eigene Transaktion je Objekt
    try { /* schreiben */ }
    catch (BaseException ex) { /* melden; ohne Commit rollt Dispose zurück */ continue; }
    if (/* zurückgelesen != erwartet */) { /* melden */ continue; }
    safety.Commit();
}
```

- Fortschritt: `new Progress("SimpleProgress")`, `SetAllowCancel(true)`, `BeginPart`, `SetNeededSteps`,
  `ShowImmediately`, je Objekt `SetActionText` + `Step(1)`, `Canceled()` prüfen, am Ende `EndPart(true)`.
- Die EPLAN-API nur auf EPLANs Hauptthread benutzen. Für lange Läufe im Fenster: in Portionen arbeiten und dem
  Dispatcher Zeit geben (bewährt: alle 250 Objekte), nicht `Task.Run`.

## Fenster

- Besitzer = EPLANs Hauptfenster, gefunden über die Fensterklasse `AfxMDIFrame…` des eigenen Prozesses.
  `Process.MainWindowHandle` ist in EPLAN unzuverlässig (Tooltips, versteckte Fenster; ein Fenster mit verstecktem
  Besitzer wird nie angezeigt) → `NativeWindow.EplanFrame`.
- Dunkles Design: `Eplan.EplSDK.WPF.ThemeChangeProvider.isApplicationInDarkTheme()` (aus `Eplan.EplSDK.WPFNetu`);
  Titelleiste per `DwmSetWindowAttribute` (20 dunkler Modus, 35 Farbe).
- Standard-Kontrollkästchen und Optionsfelder von Windows sind im dunklen Design weiß und wirken invertiert →
  eigene Vorlagen in `Ui/Theme.cs`.
- **Modal** (`ShowDialog`) aus dem Befehl heraus ist der einfache, sichere Weg. **Nicht modale** Fenster:
  - jeder EPLAN-Zugriff braucht dann `using var step = new LockingStep();` (ohne ihn: Fehler beim Lesen);
  - EPLAN lässt sich nicht schließen, solange ein Fenster des Add-ins offen ist (`WM_CLOSE` wird ignoriert) → das
    Hauptfenster subclassen und eigene Fenster bei `WM_CLOSE`/`WM_QUERYENDSESSION` zuerst schließen. Die Vorlage
    enthält das **nicht** (`NativeWindow.OwnByEplan` setzt nur den Besitzer), weil sie nur modale Fenster nutzt;
  - Ausnahmen in Ereignishandlern selbst abfangen – sie laufen nicht durch `ConsultingAction`.
- Kein kompiliertes XAML: Ressourcen über `pack://`-URIs hängen am Assemblynamen und sind in einem von EPLAN
  geladenen Add-in fehleranfällig. Fenster im Code bauen, Stile zur Laufzeit aus `Theme` parsen.

## Installer

- WiX 5 (`WixToolset.Sdk/5.0.2`), `Scope="perUserOrMachine"` mit `WixUI_Advanced`: Standard „nur für mich“ ohne
  Administratorrechte nach `%LOCALAPPDATA%`, „Erweitert“ für alle nach `C:\Program Files`.
- Der Ordner für alle Benutzer über `[%ProgramW6432]`, nicht `[ProgramFiles64Folder]` – im Benutzerkontext leitet
  Windows diesen nach `%LOCALAPPDATA%\Programs` um.
- Registrierung auf der letzten Seite als `CustomAction` mit `Impersonate="yes"`, `Execute="immediate"`: EPLAN führt
  Add-ins pro Benutzer, die Registrierung muss im Kontext des Benutzers laufen.
- **Laufendes EPLAN beim Update:** EPLAN hält die DLL des Add-ins fest. Windows Installer sucht in
  `InstallValidate` nach Programmen, die Dateien des Pakets benutzen – bei laufendem EPLAN kam diese Suche nicht
  zurück, das Setup hing bei „Die Installation wird überprüft“, *Abbrechen* blieb wirkungslos (EPLAN 2027.0.3,
  Installer ohne die folgende Prüfung). Der Restart Manager würde EPLAN selbst schließen wollen, was EPLAN nicht
  befolgt. Deshalb im `Package.wxs`: `MSIRESTARTMANAGERCONTROL=Disable`, `util:CloseApplication` für `EPLAN.exe`
  mit Rückfrage, **vor** `InstallValidate` umgeplant (WiX plant es standardmäßig danach), und eine Fehler-Action, die
  das Setup beendet, falls EPLAN danach noch läuft (stille Installation: 1603 nach ca. 1 s). ICE105 dafür
  unterdrückt. Nicht entfernen.
- Die Prüfung des frischen MSI scheitert gelegentlich, solange ein Virenscanner die Datei hält (WIX0301) →
  `build-installer.ps1` versucht es einmal erneut.
