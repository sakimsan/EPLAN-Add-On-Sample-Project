using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Consulting.Sample.AddIn.Ui;

/// <summary>Win32 helpers for the add-in's WPF windows inside EPLAN.</summary>
internal static class NativeWindow
{
    private const int UseImmersiveDarkMode = 20;
    private const int CaptionColor = 35;

    /// <summary>Makes EPLAN's main window the owner of <paramref name="window"/>: centred on EPLAN, never behind it.</summary>
    public static void OwnByEplan(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var owner = EplanFrame();
        if (owner != IntPtr.Zero)
        {
            _ = new WindowInteropHelper(window) { Owner = owner };
        }
    }

    /// <summary>Gives <paramref name="window"/> a dark title bar in <paramref name="caption"/>; call it from SourceInitialized.</summary>
    public static void ApplyDarkTitleBar(Window window, Color caption)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        var on = 1;
        _ = DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref on, sizeof(int));
        var color = caption.R | (caption.G << 8) | (caption.B << 16);
        _ = DwmSetWindowAttribute(handle, CaptionColor, ref color, sizeof(int));
    }

    /// <summary>
    /// EPLAN's main frame: the visible top-level window of this process whose class starts with "AfxMDIFrame"; the
    /// process' main window when there is none.
    /// </summary>
    /// <remarks>
    /// <see cref="Process.MainWindowHandle"/> alone is not reliable inside EPLAN: it names whichever top-level window
    /// Windows considers main at that moment, a tooltip or a hidden helper window included, and a window owned by a
    /// hidden window is never shown.
    /// </remarks>
    public static IntPtr EplanFrame()
    {
        var process = (uint)Environment.ProcessId;
        var found = IntPtr.Zero;
        var name = new char[64];
        EnumWindows((handle, _) =>
        {
            if (GetWindowThreadProcessId(handle, out var owner) != 0 && owner == process && IsWindowVisible(handle))
            {
                var length = GetClassName(handle, name, name.Length);
                if (length > 0 && new string(name, 0, length).StartsWith("AfxMDIFrame", StringComparison.Ordinal))
                {
                    found = handle;
                    return false;
                }
            }

            return true;
        }, IntPtr.Zero);

        if (found != IntPtr.Zero)
        {
            return found;
        }

        using var current = Process.GetCurrentProcess();
        return current.MainWindowHandle;
    }

    private delegate bool EnumWindowsProc(IntPtr handle, IntPtr parameter);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr handle);

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetClassName(IntPtr handle, [Out] char[] className, int capacity);

    [DllImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
