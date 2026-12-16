using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace Hannah;

internal sealed class AttendOn
{
    internal const string DefaultUrl = "https://attendance.sltc.ac.lk/d/student/mark-attendance";
    internal const string DefaultHost = "attendance.sltc.ac.lk";
    private static readonly string[] KnownBrowsers = ["brave", "chrome", "msedge", "firefox"];
    private readonly string location;
    private readonly string? customHost;
    private nint window;
    private bool attached;

    internal AttendOn(string? location = null)
    {
        var resolved = !string.IsNullOrWhiteSpace(location)
            ? location.Trim()
            : Desktop.LoadSettings().AttendOnLocation;
        this.location = !string.IsNullOrWhiteSpace(resolved) ? resolved.Trim() : FindDefaultLocation();
        if (Uri.TryCreate(this.location, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
        {
            customHost = uri.Host;
        }
    }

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

    internal void Open() => Launch();

    private void Launch()
    {
        if (Uri.TryCreate(location, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
            return;
        }
        if (File.Exists(location))
        {
            string ext = Path.GetExtension(location);
            string exeName = Path.GetFileNameWithoutExtension(location);
            if (ext.Equals(".exe", StringComparison.OrdinalIgnoreCase) &&
                KnownBrowsers.Contains(exeName, StringComparer.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo(location, DefaultUrl) { UseShellExecute = true })?.Dispose();
                return;
            }
            Process.Start(new ProcessStartInfo(location) { UseShellExecute = true })?.Dispose();
            return;
        }
        throw new InvalidOperationException("AttendON location not found. Point Hannah to your AttendON shortcut or URL in AttendON location.");
    }

}
