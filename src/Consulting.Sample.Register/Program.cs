using System.Diagnostics;
using System.Globalization;
using System.Windows;
using Consulting.Sample.Core;
using Consulting.Sample.Core.Localization;
using Consulting.Sample.Core.Setup;
using Microsoft.Win32;

namespace Consulting.Sample.Register;

/// <summary>
/// Registers the add-in installed next to this program (installed layout: <c>…\&lt;product&gt;\Tools</c> and
/// <c>…\AddIn</c>) in EPLAN for the current Windows user, or explains the manual way when that is not possible.
/// </summary>
/// <remarks>Exit codes: 0 EPLAN started, 1 error, 2 add-in missing, 3 EPLAN running, 4 no EPLAN 2027+ found.</remarks>
internal static class Program
{
    private const string Title = AddInInfo.ProductName + " – " + AddInInfo.RibbonTabName;

    [STAThread]
    private static int Main()
    {
        Text.Use(CultureInfo.CurrentUICulture.Name);
        var addIn = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "AddIn", EplanSetup.AddInFileName));
        try
        {
            return Register(addIn);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Show(Text.T($"The add-in could not be registered: {ex.Message}\n\n", $"Das Add-in konnte nicht registriert werden: {ex.Message}\n\n") + Manual(addIn), MessageBoxImage.Error);
            return 1;
        }
    }

    private static int Register(string addIn)
    {
        if (!File.Exists(addIn))
        {
            Show(Text.T($"The add-in was not found at\n{addIn}\n\nPlease repair the installation (Settings > Apps).", $"Das Add-in wurde nicht gefunden unter\n{addIn}\n\nBitte reparieren Sie die Installation (Einstellungen > Apps)."), MessageBoxImage.Error);
            return 2;
        }

        // EPLAN registers add-ins only while it starts; a second instance would only bring the running one to the front.
        if (Process.GetProcessesByName("EPLAN").Length > 0 || Process.GetProcessesByName("W3u").Length > 0)
        {
            Show(Text.T($"EPLAN is running. Close EPLAN and start the registration again from the Start menu ({AddInInfo.ProductName}), or register the add-in yourself:\n\n", $"EPLAN läuft. Schließen Sie EPLAN und starten Sie die Registrierung erneut über das Startmenü ({AddInInfo.ProductName}), oder registrieren Sie das Add-in selbst:\n\n") + Manual(addIn), MessageBoxImage.Information);
            return 3;
        }

        if (FindEplan() is not { } eplan)
        {
            Show(Text.T("No EPLAN installation of version 2027 or newer was found. Register the add-in yourself after installing EPLAN:\n\n", "Es wurde keine EPLAN-Installation ab Version 2027 gefunden. Registrieren Sie das Add-in nach der Installation von EPLAN selbst:\n\n") + Manual(addIn), MessageBoxImage.Warning);
            return 4;
        }

        Process.Start(new ProcessStartInfo(eplan.Executable)
        {
            Arguments = EplanSetup.RegistrationArguments(eplan.Variant, addIn),
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(eplan.Executable)!,
        })?.Dispose();
        return 0;
    }

    // The newest EPLAN 2027+ installation with an installed product variant, from EPLAN's registry entries.
    private static EplanInstallation? FindEplan()
    {
        using var root = Registry.LocalMachine.OpenSubKey(EplanSetup.RegistryKey);
        using var platform = root?.OpenSubKey("Platform");
        if (root is null || platform is null)
        {
            return null;
        }

        var variant = EplanSetup.Variants.FirstOrDefault(v => HasKey(root, v));
        if (variant is null)
        {
            return null;
        }

        var entries = platform.GetSubKeyNames()
            .Select(name =>
            {
                using var directories = platform.OpenSubKey($@"{name}\InstallInfo\Directories");
                return new EplanPlatformEntry(name, directories?.GetValue("Binaries") as string);
            })
            .ToList();
        var fallbackRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "EPLAN", "Platform");
        return EplanSetup.Newest(entries, variant, fallbackRoot, File.Exists);
    }

    private static bool HasKey(RegistryKey root, string name)
    {
        using var key = root.OpenSubKey(name);
        return key is not null;
    }

    // The manual way, with the path on the clipboard so it can be pasted into EPLAN's file dialog.
    private static string Manual(string addIn)
    {
        try
        {
            Clipboard.SetText(addIn);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another program holds the clipboard; the path is in the message anyway.
        }

        return Text.T(
            $"In EPLAN: File > Extras > Interfaces > API add-ins > Load, and select:\n{addIn}\n\n(The path has been copied to the clipboard.)",
            $"In EPLAN: Datei > Extras > Schnittstellen > API-Add-ins > Laden, und wählen Sie:\n{addIn}\n\n(Der Pfad wurde in die Zwischenablage kopiert.)");
    }

    private static void Show(string message, MessageBoxImage image) => MessageBox.Show(message, Title, MessageBoxButton.OK, image);
}
