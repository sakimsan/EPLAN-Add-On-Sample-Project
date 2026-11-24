using Consulting.Sample.AddIn.Diagnostics;
using Consulting.Sample.AddIn.PageDescriptions;
using Consulting.Sample.AddIn.Ui;
using Consulting.Sample.Core;
using Eplan.EplApi.ApplicationFramework;

namespace Consulting.Sample.AddIn.Actions;

/// <summary>How much a command shows to the user when it is done.</summary>
internal enum ReportMode
{
    /// <summary>Always (default for the ribbon buttons).</summary>
    Always,

    /// <summary>Only when something needs attention (for scripts that run the command after generating a project).</summary>
    Problems,

    /// <summary>Never, not even a message when the command cannot run; the outcome is only logged.</summary>
    Never,
}

/// <summary>
/// The add-in's one EPLAN action. Every ribbon button runs it with parameters, and it can be bound to a keyboard
/// shortcut or called from a script:
/// <list type="bullet">
/// <item><c>ConsultingSample /command:cleanup [/scope:project|selection] [/report:always|problems|never]</c> — cleans up the page descriptions</item>
/// <item><c>ConsultingSample /command:preview [/scope:project|selection]</c> — shows what the clean-up would change, with the option to apply it</item>
/// <item><c>ConsultingSample /command:settings</c> — opens the settings</item>
/// <item><c>ConsultingSample /command:about</c> — shows version and file locations</item>
/// <item><c>ConsultingSample /command:ribbon</c> — builds the ribbon tab again (e.g. right after registering the add-in while EPLAN runs)</item>
/// </list>
/// </summary>
/// <remarks>
/// <para>EPLAN knows only the actions an add-in had when it was registered; actions added by an update stay unknown
/// until the add-in is registered again. New functions are therefore new commands of this one action, not new
/// actions.</para>
/// <para>EPLAN registers every public, non-abstract <see cref="IEplAction"/> of the assembly. Never add an abstract base
/// class implementing it, and never a second action class.</para>
/// </remarks>
public sealed class ConsultingAction : IEplAction
{
    /// <summary>EPLAN action name (global in EPLAN, therefore the add-in's own).</summary>
    public const string ActionName = AddInInfo.ActionName;

    /// <summary>Command line of a ribbon button or script call, e.g. <c>ConsultingSample /command:settings</c>.</summary>
    public static string CommandLine(string command, string? scope = null) =>
        $"{ActionName} /command:{command}" + (scope is null ? string.Empty : $" /scope:{scope}");

    /// <inheritdoc />
    public bool OnRegister(ref string Name, ref int Ordinal)
    {
        Name = ActionName;
        Ordinal = 20;
        return true;
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>Runs on EPLAN's main thread. No exception reaches EPLAN (which would show a raw error or, from a ribbon
    /// click, could end the session): conditions the user can resolve (<see cref="ConsultingException"/>) are shown as a
    /// warning, everything else is logged with its stack trace and shown as an error.</para>
    /// <para>With <c>/report:never</c> nothing is shown at all, also no message: a script must not wait for a click.
    /// The outcome is in the log, and the action reports failure.</para>
    /// </remarks>
    public bool Execute(ActionCallingContext oActionCallingContext)
    {
        ArgumentNullException.ThrowIfNull(oActionCallingContext);

        var command = Parameter(oActionCallingContext, "command", "about");
        var report = Parameter(oActionCallingContext, "report", "always") switch
        {
            "problems" => ReportMode.Problems,
            "never" => ReportMode.Never,
            _ => ReportMode.Always,
        };

        try
        {
            Log.Info($"Command '{command}' started.");
            // One case per command. A new function adds its case here and its button in Ui\RibbonSetup.cs.
            switch (command)
            {
                case "cleanup":
                case "preview":
                    CleanupCommand.Run(
                        Parameter(oActionCallingContext, "scope", "project") == "selection" ? CleanupScope.Selection : CleanupScope.Project,
                        preview: command == "preview",
                        report);
                    return true;

                case "settings":
                    SettingsWindow.Edit();
                    return true;

                case "about":
                    Messages.About();
                    return true;

                case "ribbon":
                    RibbonSetup.Ensure();
                    return true;

                default:
                    Log.Warn($"Unknown command '{command}'.");
                    return false;
            }
        }
        catch (ConsultingException ex)
        {
            Log.Warn($"Command '{command}': {ex.Message}");
            if (report != ReportMode.Never)
            {
                Messages.Warning(ex.Message);
            }

            return false;
        }
        catch (Exception ex)
        {
            Log.Error($"Command '{command}' failed.", ex);
            if (report != ReportMode.Never)
            {
                Messages.Error(ex);
            }

            return false;
        }
    }

    // A parameter of the command line ("/name:value"), trimmed and in lower case; the fallback when it is missing.
    private static string Parameter(ActionCallingContext context, string name, string fallback)
    {
        if (!context.GetParameters().Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return fallback;
        }

        var value = string.Empty;
        context.GetParameter(name, ref value);
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim().ToLowerInvariant();
    }
}
