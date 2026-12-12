using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace Hannah;

internal sealed class AttendOn
{
    internal const string DefaultUrl = "https://attendance.sltc.ac.lk/d/student/mark-attendance";
    internal static string FindDefaultLocation()
    {
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        if (!string.IsNullOrEmpty(programs))
        {
            foreach (string browserFolder in new[] { "Brave Apps", "Chrome Apps", "Edge Apps" })
            {
                string candidate = Path.Combine(programs, browserFolder, "AttendON.lnk");
                if (File.Exists(candidate)) return candidate;
            }
            string? matchedProgram = FindAttendOnShortcut(programs, maxDepth: 2);
            if (matchedProgram != null) return matchedProgram;
        }
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!string.IsNullOrEmpty(desktop))
        {
            string? matchedDesktop = FindAttendOnShortcut(desktop, maxDepth: 1);
            if (matchedDesktop != null) return matchedDesktop;
        }
        return DefaultUrl;
    }

    private static string? FindAttendOnShortcut(string folder, int maxDepth)
    {
        if (!Directory.Exists(folder)) return null;
        try
        {
            var options = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = maxDepth > 0, MaxRecursionDepth = maxDepth };
            return Directory.EnumerateFiles(folder, "*AttendON*.lnk", options).FirstOrDefault();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

}
