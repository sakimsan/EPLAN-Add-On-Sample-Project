using System.Reflection;
using System.Windows;
using Consulting.Sample.AddIn.Diagnostics;
using Consulting.Sample.Core;
using Consulting.Sample.Core.Localization;

namespace Consulting.Sample.AddIn.Ui;

/// <summary>Short messages to the user in a standard message box titled like the add-in's ribbon tab.</summary>
internal static class Messages
{
    private const string Caption = AddInInfo.RibbonTabName;

    /// <summary>The informational version of the add-in, including the git commit it was built from.</summary>
    public static string Version { get; } =
        typeof(Messages).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    /// <summary>An information, e.g. that there was nothing to do.</summary>
    public static void Info(string message) => MessageBox.Show(message, Caption, MessageBoxButton.OK, MessageBoxImage.Information);

    /// <summary>A condition the user can resolve; the message says what to do.</summary>
    public static void Warning(string message) => MessageBox.Show(message, Caption, MessageBoxButton.OK, MessageBoxImage.Warning);

    /// <summary>An unexpected error; the details are in the log.</summary>
    public static void Error(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        MessageBox.Show(
            Text.T(
                $"The command failed: {exception.Message}\n\nDetails are in the log:\n{Log.Directory}",
                $"Der Befehl ist fehlgeschlagen: {exception.Message}\n\nDetails stehen im Protokoll:\n{Log.Directory}"),
            Caption,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    /// <summary>Version of the add-in and the location of its settings and log.</summary>
    public static void About() => MessageBox.Show(
        Text.T(
            $"{AddInInfo.ProductName} {Version}\n\nSettings: {AddInSettings.Store.FilePath}\nLog: {Log.Directory}",
            $"{AddInInfo.ProductName} {Version}\n\nEinstellungen: {AddInSettings.Store.FilePath}\nProtokoll: {Log.Directory}"),
        Caption,
        MessageBoxButton.OK,
        MessageBoxImage.Information);
}
