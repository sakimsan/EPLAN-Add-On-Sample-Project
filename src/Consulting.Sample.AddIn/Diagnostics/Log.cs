using System.Globalization;
using System.Text;
using Consulting.Sample.Core;

namespace Consulting.Sample.AddIn.Diagnostics;

/// <summary>
/// The add-in's journal: one file per day in <c>%LOCALAPPDATA%\&lt;product&gt;\Logs</c>, kept for
/// <see cref="RetentionDays"/> days. It records what every command did (project, scope, outcome of every page with a
/// problem) and every error with its stack trace, so a problem reported by a user can be reconstructed from the log
/// alone. Writing never fails the caller.
/// </summary>
internal static class Log
{
    /// <summary>Days a log file is kept.</summary>
    public const int RetentionDays = 30;

    private static readonly object s_gate = new();
    private static bool s_cleanedUp;

    /// <summary>Directory of the log files.</summary>
    public static string Directory { get; } = AddInInfo.LogDirectory;

    /// <summary>Records an informational entry.</summary>
    public static void Info(string message) => Write("INFO", message, null);

    /// <summary>Records a warning: something the user can resolve, or a fallback the add-in took.</summary>
    public static void Warn(string message) => Write("WARN", message, null);

    /// <summary>Records an error, with the exception's details (type, message, stack trace) when given.</summary>
    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private static void Write(string level, string message, Exception? exception)
    {
        var now = DateTime.Now;
        var line = new StringBuilder()
            .Append(now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
            .Append(' ').Append(level.PadRight(5))
            .Append(' ').AppendLine(message);
        if (exception is not null)
        {
            line.AppendLine(exception.ToString());
        }

        try
        {
            lock (s_gate)
            {
                System.IO.Directory.CreateDirectory(Directory);
                File.AppendAllText(Path.Combine(Directory, $"{AddInInfo.LogFilePrefix}-{now:yyyyMMdd}.log"), line.ToString(), Encoding.UTF8);
                if (!s_cleanedUp)
                {
                    s_cleanedUp = true;
                    DeleteOldFiles(now);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The log is diagnostics only; a locked file or a full disk must not affect EPLAN.
        }
    }

    // Once per session: files older than the retention period go, so the folder never grows without limit.
    private static void DeleteOldFiles(DateTime now)
    {
        foreach (var file in System.IO.Directory.EnumerateFiles(Directory, AddInInfo.LogFilePrefix + "-*.log"))
        {
            if (File.GetLastWriteTime(file) < now.AddDays(-RetentionDays))
            {
                File.Delete(file);
            }
        }
    }
}
