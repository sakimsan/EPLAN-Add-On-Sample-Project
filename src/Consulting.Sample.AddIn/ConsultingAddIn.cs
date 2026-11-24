using Consulting.Sample.AddIn.Diagnostics;
using Consulting.Sample.AddIn.Ui;
using Consulting.Sample.Core;
using Consulting.Sample.Core.Localization;
using Eplan.EplApi.ApplicationFramework;

namespace Consulting.Sample.AddIn;

/// <summary>
/// EPLAN entry point of the add-in. EPLAN discovers this class through <see cref="IEplAddIn"/> and calls the lifecycle
/// methods on its main thread; the action (<see cref="Actions.ConsultingAction"/>) is registered by EPLAN itself.
/// </summary>
/// <remarks>
/// Keep these methods short and free of project access: they run while EPLAN starts, and an exception here can stop
/// EPLAN from loading the add-in at all.
/// </remarks>
public sealed class ConsultingAddIn : IEplAddIn
{
    /// <summary>Called when the add-in is registered in EPLAN's add-in manager.</summary>
    /// <param name="bLoadOnStart">Set to load the add-in automatically on every EPLAN start.</param>
    public bool OnRegister(ref bool bLoadOnStart)
    {
        bLoadOnStart = true;
        return true;
    }

    /// <summary>Called when the add-in is removed from EPLAN's add-in manager: removes the ribbon tab.</summary>
    public bool OnUnregister()
    {
        RibbonSetup.Remove();
        return true;
    }

    /// <summary>Called first on every EPLAN start. The GUI is not available yet.</summary>
    public bool OnInit() => true;

    /// <summary>Called once EPLAN's GUI is up: follows EPLAN's GUI language and adds the ribbon tab.</summary>
    /// <remarks>
    /// Right after a registration while EPLAN runs, EPLAN does not call this method before its next start; the action's
    /// command <c>ribbon</c> builds the tab at once.
    /// </remarks>
    public bool OnInitGui()
    {
        try
        {
            Text.Use(EplanSession.LanguageCode(EplanSession.GuiLanguage()));
            Log.Info($"{AddInInfo.ProductName} {Messages.Version} started (GUI language {(Text.IsGerman ? "German" : "English")}).");
            RibbonSetup.Ensure();
        }
        catch (Exception ex)
        {
            // Never let the start fail: the action stays available via its command line even without the ribbon tab.
            Log.Error("The add-in could not finish its start.", ex);
        }

        return true;
    }

    /// <summary>Called when EPLAN shuts down.</summary>
    public bool OnExit() => true;
}
