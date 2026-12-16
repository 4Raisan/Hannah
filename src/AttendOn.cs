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

    internal bool EntryReady()
    {
        try
        {
            if (Read(findEntry: true) is { IsEntryScreen: true, Success: false }) return true;
        }
        catch (Exception e) when (FormState.IsTransient(e)) { }
        window = 0;
        return false;
    }

    internal void OpenEntry()
    {
        window = 0;
        Launch();
    }

    internal void Open()
    {
        var existing = FindAttendOnWindow();
        if (existing != null)
        {
            nint handle = existing.Current.NativeWindowHandle;
            if (handle != 0)
            {
                window = handle;
                attached = true;
                if (Desktop.IsIconic(window)) Desktop.ShowWindowAsync(window, 9);
                return;
            }
        }
        Launch();
    }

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

    internal FormState? Read(bool findEntry = false)
    {
        try
        {
            return ReadDocument(findEntry);
        }
        catch (Exception error) when (FormState.IsTransient(error))
        {
            // Browser replaces its accessibility document during navigation; reset closed windows.
            if (window != 0 && !Desktop.IsWindow(window)) window = 0;
            return null;
        }
    }

    private FormState? ReadDocument(bool findEntry)
    {
        if (window != 0 && !Desktop.IsWindow(window)) window = 0;
        if (window != 0)
        {
            var existingDoc = FindDocumentOnWindow(window);
            if (existingDoc != null) return existingDoc;
            if (!findEntry) return null;
            window = 0;
        }

        if (!findEntry && !attached) return null;
        var entry = FindAttendOnWindow();
        if (entry == null) return null;
        nint handle = entry.Current.NativeWindowHandle;
        if (handle == 0) return null;
        window = handle;
        attached = true;
        if (Desktop.IsIconic(window))
        {
            Desktop.ShowWindowAsync(window, 9);
            return null;
        }
        return FindDocumentOnWindow(window);
    }

    private FormState? FindDocumentOnWindow(nint targetWindow)
    {
        var root = AutomationElement.FromHandle(targetWindow);
        var docs = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
        foreach (AutomationElement doc in docs)
        {
            try
            {
                if (!doc.TryGetCurrentPattern(ValuePattern.Pattern, out var address) ||
                    !Uri.TryCreate(((ValuePattern)address).Current.Value, UriKind.Absolute, out var url)) continue;
                bool hostMatches = url.Host.Equals(DefaultHost, StringComparison.OrdinalIgnoreCase) ||
                    (customHost != null && url.Host.Equals(customHost, StringComparison.OrdinalIgnoreCase));
                if (url.Scheme != Uri.UriSchemeHttps || !hostMatches) continue;
                if (!doc.Current.Name.Contains("AttendON", StringComparison.OrdinalIgnoreCase) &&
                    !url.Host.Equals(DefaultHost, StringComparison.OrdinalIgnoreCase)) continue;
                return new FormState(doc, url.AbsolutePath.TrimEnd('/'));
            }
            catch (Exception error) when (FormState.IsTransient(error))
            {
                // Skip unloading or transient browser sub-documents while navigating.
            }
        }
        return null;
    }

    private static AutomationElement? FindAttendOnWindow()
    {
        var topWindows = AutomationElement.RootElement.FindAll(
            TreeScope.Children,
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window));
        AutomationElement? minimizedFallback = null;
        foreach (AutomationElement candidate in topWindows)
        {
            try
            {
                var title = candidate.Current.Name;
                if (string.IsNullOrEmpty(title) ||
                    title.Equals("Hannah", StringComparison.OrdinalIgnoreCase) ||
                    !title.Contains("AttendON", StringComparison.OrdinalIgnoreCase)) continue;
                if (!candidate.Current.IsOffscreen) return candidate;
                minimizedFallback ??= candidate;
            }
            catch (Exception error) when (FormState.IsTransient(error))
            {
                // Ignore transient top-level windows disappearing during enumeration.
            }
        }
        return minimizedFallback;
    }

    internal void BringForward()
    {
        if (window == 0 || !Desktop.IsWindow(window)) return;
        Desktop.ShowWindowAsync(window, 9);
        Desktop.SetForegroundWindow(window);
    }
}

internal sealed class FormState
{
    internal const string EntryPath = "/d/student/mark-attendance";
    private readonly record struct ControlSnapshot(
        AutomationElement Element,
        ControlType ControlType,
        string Name,
        bool IsEnabled,
        bool IsOffscreen);

    private readonly ControlSnapshot[] controls;
    private readonly string path;
    private bool IsEntry => path is "/d/student" or EntryPath;

    internal FormState(AutomationElement doc, string path)
    {
        this.path = path;
        var cache = new CacheRequest();
        cache.Add(AutomationElement.NameProperty);
        cache.Add(AutomationElement.ControlTypeProperty);
        cache.Add(AutomationElement.IsEnabledProperty);
        cache.Add(AutomationElement.IsOffscreenProperty);
        using (cache.Activate())
        {
            var rawControls = doc.FindAll(TreeScope.Descendants, Condition.TrueCondition);
            var list = new List<ControlSnapshot>(rawControls.Count);
            foreach (AutomationElement element in rawControls)
            {
                try
                {
                    list.Add(new ControlSnapshot(
                        element,
                        element.Cached.ControlType,
                        element.Cached.Name ?? "",
                        element.Cached.IsEnabled,
                        element.Cached.IsOffscreen));
                }
                catch (Exception error) when (IsTransient(error))
                {
                    // Skip DOM nodes torn down mid-navigation whose cached property bag holds 0x80040201.
                }
            }
            controls = [.. list];
        }
    }

    internal string Path => path;
    internal bool IsEntryScreen => OtpFields.Length == 4 && HasNext;
    internal bool IsDetails => path == EntryPath + "/details";
    internal AutomationElement[] OtpFields => IsEntry
        ? Enumerable.Range(1, 4).Select(index => Find(ControlType.Edit, $"Character {index}.")).OfType<AutomationElement>().ToArray()
        : [];
    internal AutomationElement? Next => IsEntry ? Find(ControlType.Button, "Next") : null;
    internal bool HasNext => IsEntry && Find(ControlType.Button, false, "Next") != null;
    internal AutomationElement? DetailsButton => IsDetails ? Find(ControlType.Button, "Mark My Attendance") : null;
    internal AutomationElement? TryAgainButton => IsDetails ? Find(ControlType.Button, "Try Again!") : null;
    internal AutomationElement? PinField => HasLocation
        ? Find(ControlType.Edit, "Verification PIN", "Verification Code", "Enter Verification PIN", "Enter Verification Code", "PIN", "Confirmation Code", "Enter Confirmation Code")
          ?? Find(ControlType.Edit, "")
        : null;
    internal AutomationElement? Mark => HasLocation ? Find(ControlType.Button, "Confirm My Attendance") : null;
    internal bool HasMarkButton => HasLocation && Find(ControlType.Button, false, "Confirm My Attendance") != null;
    internal bool IsConfirmation => path == EntryPath + "/confirm";
    internal bool LocationDenied => IsConfirmation && Contains("User denied Geolocation");
    internal bool HasSessionDetails => Contains("Session Code") && Contains("Module Name") && !Contains("NaN Hrs");
    internal bool SessionUnavailable => IsDetails && TryAgainButton != null;
    internal bool RejectedPin => Contains("Invalid confirmation code. try again");
    internal bool SessionExpired => Contains("OTP time is over");
    internal bool SubmissionFailed => Contains("Unable to mark your attendance. Please try again!");
    internal bool Success => Contains("Attendance Marked Successfully", "Successfully marked your attendance", "Your attendance is already taken for this session");
    internal bool HasLocation => IsConfirmation &&
        Contains("Detected", "Verify Your Location") && !Contains("Location Selection Errors", "User denied Geolocation");
    internal bool CanResume => IsEntryScreen || IsConfirmation || Success || (IsDetails && (SessionUnavailable || (HasSessionDetails && DetailsButton != null)));

    private bool Contains(params string[] labels) => controls.Any(snapshot =>
        !snapshot.IsOffscreen &&
        labels.Any(label => string.Equals(snapshot.Name.Trim().TrimEnd('.'), label, StringComparison.OrdinalIgnoreCase)));

    private AutomationElement? Find(ControlType type, params string[] names) => Find(type, true, names);

    private AutomationElement? Find(ControlType type, bool requireEnabled, params string[] names)
    {
        var candidates = controls.Where(snapshot => snapshot.ControlType == type && (!requireEnabled || snapshot.IsEnabled) &&
            !snapshot.IsOffscreen && names.Contains(snapshot.Name.Trim().TrimEnd(':'), StringComparer.OrdinalIgnoreCase))
            .Select(snapshot => snapshot.Element).Take(2).ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }

    internal static void Enter(AutomationElement element, string value)
    {
        if (!element.TryGetCurrentPattern(ValuePattern.Pattern, out var raw) || raw is not ValuePattern pattern || pattern.Current.IsReadOnly)
            throw new InvalidOperationException("Hannah could not fill AttendON. Enter the current code manually.");
        var current = pattern.Current.Value;
        if (current != value) pattern.SetValue(value);
        var deadline = Stopwatch.StartNew();
        while (pattern.Current.Value != value && deadline.ElapsedMilliseconds < 350) Thread.Sleep(25);
        if (pattern.Current.Value != value)
            throw new InvalidOperationException("AttendON did not keep the entered code. Check the form.");
    }

    internal static bool TryClick(AutomationElement element)
    {
        InvokePattern invoke;
        try
        {
            if (!element.TryGetCurrentPattern(InvokePattern.Pattern, out var raw) || raw is not InvokePattern pattern)
                throw new InvalidOperationException("Hannah could not activate an AttendON button. Continue in the app.");
            invoke = pattern;
        }
        catch (Exception error) when (IsTransient(error))
        {
            return false;
        }

        try { invoke.Invoke(); }
        catch (Exception error) when (error is ElementNotEnabledException or NoClickablePointException)
        {
            // Button was not clickable yet; let the poll loop retry cleanly.
            return false;
        }
        catch (Exception error) when (IsTransient(error))
        {
            // Chromium can tear down or disconnect the button right as Invoke runs.
            // Let the next page state confirm whether the click landed.
        }
        return true;
    }

    internal static bool IsTransient(Exception error) => error is ElementNotAvailableException
        or ElementNotEnabledException
        or NoClickablePointException
        or COMException
        or TimeoutException;

    internal static bool IsStale(Exception error) => error is ElementNotAvailableException ||
        error is COMException { HResult: unchecked((int)0x80040201) or unchecked((int)0x80010108) or unchecked((int)0x800706BA) or unchecked((int)0x800401FD) };
}
