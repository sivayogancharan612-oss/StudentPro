using System;
using System.IO;

namespace StudentPro.Management.Utility;

internal static class AppLogger
{
    private static readonly string logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "application_diagnostic.log");

    // Sometimes we need to bypass the queue and write directly if the app is crashing
    internal static void LogCritical(string context, Exception ex)
    {
        try
        {
            var msg = $"[{DateTime.Now:O}] [CRITICAL] {context} | {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}\n";
            File.AppendAllText(logFilePath, msg);
        }
        catch 
        {
            // Silently fail if we can't write to the log (e.g., permissions issue on the folder)
        }
    }

    internal static void LogWarning(string message)
    {
        try
        {
            var msg = $"[{DateTime.Now:O}] [WARN] {message}\n";
            File.AppendAllText(logFilePath, msg);
        }
        catch { }
    }
}
