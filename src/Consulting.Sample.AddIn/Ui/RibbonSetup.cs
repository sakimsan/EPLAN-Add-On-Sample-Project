using System.Windows.Threading;
using Consulting.Sample.AddIn.Actions;
using Consulting.Sample.AddIn.Diagnostics;
using Consulting.Sample.Core;
using Eplan.EplApi.Base;
using Eplan.EplApi.Gui;

namespace Consulting.Sample.AddIn.Ui;

/// <summary>
/// The add-in's own ribbon tab (<see cref="AddInInfo.RibbonTabName"/>). Labels and tooltips are German and English, so
/// EPLAN shows them in its GUI language like its own commands. Every button runs <see cref="ConsultingAction"/> with a
/// command.
/// </summary>
/// <remarks>
/// <para><b>Adding a button:</b> add a <see cref="Button"/> to a group in <see cref="s_groups"/> (or a new
/// <see cref="Group"/>) with the command line of a command that <see cref="ConsultingAction"/> handles. Nothing else is
/// needed: the tab is rebuilt in every session.</para>
/// <para>EPLAN restores the ribbon it saved only after the add-ins started (after OnInitGui), and replaces a tab built
/// earlier without an error. The tab is therefore built once EPLAN is up and idle, and checked a few more times: if
/// EPLAN replaced it with an older saved copy, it is built again.</para>
/// </remarks>
internal static class RibbonSetup
{
    /// <summary>Name of the add-in's tab.</summary>
    public const string TabName = AddInInfo.RibbonTabName;

    // EPLAN restored its saved ribbon within a few seconds after the add-in started in every session observed.
    private static readonly TimeSpan s_restoreTime = TimeSpan.FromSeconds(8);

    // 24×24 line icons in EPLAN's ribbon blue; EPLAN renders SVG ribbon icons natively. Further icons are drawn the same
    // way (viewBox 0 0 24 24, stroke #1C6EA4, width 2, no fill).
    private const string CleanupIcon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#1C6EA4" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M6 3h8l4 4v14H6z"/><path d="M14 3v4h4"/><path d="M9 11h6M9 15h4"/><path d="M19 13l1.5-1.5M21 17h-2M19 21l1.5 1.5"/></svg>""";
    private const string SelectionIcon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#1C6EA4" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M6 3h8l4 4v14H6z"/><path d="M14 3v4h4"/><path d="M9 14l2 2 4-4.5"/></svg>""";
    private const string PreviewIcon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#1C6EA4" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/></svg>""";
    private const string SettingsIcon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#1C6EA4" stroke-width="2" stroke-linecap="round"><path d="M4 7h9M17 7h3M4 17h3M11 17h9"/><circle cx="15" cy="7" r="2"/><circle cx="9" cy="17" r="2"/></svg>""";
    private const string AboutIcon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" stroke="#1C6EA4" stroke-width="2" stroke-linecap="round"><circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.5"/></svg>""";

    /// <summary>A ribbon button: label and tooltip in English and German, the command it runs and its icon.</summary>
    private sealed record Button(string English, string German, string TooltipEnglish, string TooltipGerman, string CommandLine, string Svg, bool Large);

    /// <summary>A group of buttons on the tab.</summary>
    private sealed record Group(string English, string German, Button[] Buttons);

    // The tab's content, from left to right.
    private static readonly Group[] s_groups =
    [
        new("Page descriptions", "Seitenbeschreibungen",
        [
            new("Clean up descriptions", "Beschreibungen bereinigen",
                "Removes superfluous spaces from the descriptions of all pages of the selected project, in every language. One step to undo.",
                "Entfernt überflüssige Leerzeichen aus den Beschreibungen aller Seiten des markierten Projekts, in jeder Sprache. In einem Schritt rückgängig zu machen.",
                ConsultingAction.CommandLine("cleanup", "project"), CleanupIcon, Large: true),
            new("Selected pages", "Markierte Seiten",
                "Cleans up only the descriptions of the pages selected in the page navigator.",
                "Bereinigt nur die Beschreibungen der im Seitennavigator markierten Seiten.",
                ConsultingAction.CommandLine("cleanup", "selection"), SelectionIcon, Large: false),
            new("Preview", "Vorschau",
                "Shows which descriptions would change, without changing anything.",
                "Zeigt, welche Beschreibungen sich ändern würden, ohne etwas zu ändern.",
                ConsultingAction.CommandLine("preview", "project"), PreviewIcon, Large: false),
        ]),
        new("General", "Allgemein",
        [
            new("Settings", "Einstellungen",
                "Rules of the clean-up of page descriptions.",
                "Regeln der Bereinigung von Seitenbeschreibungen.",
                ConsultingAction.CommandLine("settings"), SettingsIcon, Large: false),
            new("Info", "Info",
                "Version of the add-in and where its settings and log are stored.",
                "Version des Add-ins und Speicherort von Einstellungen und Protokoll.",
                ConsultingAction.CommandLine("about"), AboutIcon, Large: false),
        ]),
    ];

    /// <summary>Builds the tab once EPLAN has restored its ribbon, and again if EPLAN replaces it.</summary>
    public static void Ensure()
    {
        var started = DateTime.UtcNow;
        var builds = 0;
        var confirmations = 0;
        var timer = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) =>
        {
            try
            {
                using var ribbon = new RibbonBar(true);

                // EPLAN's own tabs show that the ribbon is there; the wait lets EPLAN finish restoring its saved ribbon.
                if (DateTime.UtcNow - started < s_restoreTime || ribbon.Tabs.Length < 5)
                {
                    return;
                }

                // Built once in every session (the saved copy may be of an older version), then only when replaced.
                if (builds > 0 && IsCurrent(ribbon))
                {
                    if (++confirmations >= 3)
                    {
                        timer.Stop();
                    }

                    return;
                }

                confirmations = 0;
                if (++builds > 4)
                {
                    timer.Stop();
                    Log.Warn($"EPLAN keeps replacing the ribbon tab {TabName}; the commands remain available as action '{ConsultingAction.ActionName}'.");
                    return;
                }

                Build(ribbon);
            }
            catch (Exception ex)
            {
                // The ribbon is a convenience; the action remains available via command line and shortcuts.
                timer.Stop();
                Log.Error("The ribbon tab could not be created.", ex);
            }
        };
        timer.Start();
    }

    /// <summary>Removes the tab (when the add-in is unregistered).</summary>
    public static void Remove()
    {
        try
        {
            using var ribbon = new RibbonBar();
            RemoveSavedTabs(ribbon);
        }
        catch (Exception)
        {
            // Unregistration must not fail because of UI leftovers.
        }
    }

    private static void Build(RibbonBar ribbon)
    {
        // Every saved copy of the own tab goes, also one EPLAN kept from an older version.
        RemoveSavedTabs(ribbon);

        var tab = ribbon.AddTab(TabName);
        foreach (var definition in s_groups)
        {
            var group = tab.AddCommandGroup(Text(definition.English, definition.German));
            foreach (var button in definition.Buttons)
            {
                var tooltip = Text(button.TooltipEnglish, button.TooltipGerman);
                group.AddCommand(Text(button.English, button.German), button.CommandLine, tooltip, tooltip, new RibbonIcon(button.Svg) { IsLarge = button.Large });
            }
        }

        Log.Info($"Ribbon tab {TabName} built ({tab.CommandGroups.Length} groups).");
    }

    private static void RemoveSavedTabs(RibbonBar ribbon)
    {
        for (var removed = 0; removed < 5 && ribbon.GetTab(TabName) is { } saved; removed++)
        {
            if (!saved.Remove())
            {
                break;
            }
        }
    }

    // Whether the tab of this version is there: every button's command line in it.
    private static bool IsCurrent(RibbonBar ribbon)
    {
        try
        {
            if (ribbon.GetTab(TabName) is not { } tab)
            {
                return false;
            }

            var lines = tab.CommandGroups
                .SelectMany(g => g.Commands.Values)
                .Select(c => c.ActionCommandLine?.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            return s_groups.SelectMany(g => g.Buttons).All(b => lines.Contains(b.CommandLine));
        }
        catch (Exception)
        {
            // A saved tab of another version may not answer like ours: build it again.
            return false;
        }
    }

    private static MultiLangString Text(string english, string german)
    {
        var text = new MultiLangString();
        text.AddString(ISOCode.Language.L_en_US, english);
        text.AddString(ISOCode.Language.L_de_DE, german);
        return text;
    }
}
