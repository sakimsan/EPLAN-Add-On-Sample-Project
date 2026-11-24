namespace Consulting.Sample.Core;

/// <summary>
/// The identity of the add-in, in one place. Every name here must be unique among all EPLAN add-ins a customer may
/// install side by side: EPLAN loads all add-ins into one process, action names are global, and the folders hold the
/// user's settings and logs.
/// </summary>
/// <remarks>
/// <para>tools\setup-addin.ps1 replaces these names when a new add-in is made from the template; the same names also
/// appear in the project files, the installer (installer\Package.wxs) and the scripts in tools\.</para>
/// <para>Never rename them in a released add-in: EPLAN would lose the registration, the ribbon tab would appear twice
/// and the users would lose their settings.</para>
/// </remarks>
public static class AddInInfo
{
    /// <summary>
    /// Name of the product: installer, Start menu folder, the folders under <c>%APPDATA%</c> and <c>%LOCALAPPDATA%</c>
    /// and the title of the add-in's windows.
    /// </summary>
    public const string ProductName = "EPLAN Consulting Sample";

    /// <summary>
    /// The add-in's own ribbon tab. It must never be the tab of another add-in: before building its tab the add-in
    /// removes every tab of this name, so a shared name would delete the other add-in's buttons.
    /// </summary>
    public const string RibbonTabName = "Consulting Sample";

    /// <summary>
    /// Name of the add-in's EPLAN action. Action names are global in EPLAN; two add-ins with the same action name would
    /// run each other's code.
    /// </summary>
    public const string ActionName = "ConsultingSample";

    /// <summary>File name of the add-in assembly EPLAN loads (the AssemblyName of the add-in project plus ".dll").</summary>
    public const string AddInFileName = "Eplan.EplAddin.Consulting.Sample.dll";

    /// <summary>Prefix of the daily log files (<c>&lt;prefix&gt;-20270101.log</c>).</summary>
    public const string LogFilePrefix = "consulting-sample";

    /// <summary>
    /// Folder of the user's settings: <c>%APPDATA%\&lt;product&gt;</c>. It roams with the Windows profile, so a user
    /// keeps the settings on every computer.
    /// </summary>
    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ProductName);

    /// <summary>Folder of the log files: <c>%LOCALAPPDATA%\&lt;product&gt;\Logs</c> (local to the computer).</summary>
    public static string LogDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProductName, "Logs");
}
