using System.Buffers.Binary;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;

namespace Hannah;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        const string showEventName = @"Local\Hannah.AttendON.Show";
        using var singleInstance = new Mutex(true, @"Local\Hannah.AttendON", out bool first);
        if (!first)
        {
            try
            {
                using var signal = EventWaitHandle.OpenExisting(showEventName);
                signal.Set();
            }
            catch (WaitHandleCannotBeOpenedException) { }
            catch (UnauthorizedAccessException) { }
            return;
        }
        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, showEventName);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        using var window = new HannahWindow(showSignal);
        RunWindow(window);
    }

    internal static void RunWindow(HannahWindow window)
    {
        ThreadExceptionEventHandler onError = (_, eventArgs) => window.HandleUiFailure(eventArgs.Exception);
        Application.ThreadException += onError;
        try { Application.Run(window); }
        finally { Application.ThreadException -= onError; }
    }
}

internal sealed class HannahWindow : Form
{
    private readonly ActivityLog activity = new();
    internal static Size FitClient(Size work, int dpi, bool expanded) => new(
        Math.Clamp(work.Width - Theme.Scale(24, dpi), 1, Theme.Scale(expanded ? 1048 : 648, dpi)),
        Math.Clamp(work.Height - Theme.Scale(48, dpi), 1, Theme.Scale(704, dpi)));

    public HannahWindow(EventWaitHandle showSignal)
    {
        Text = "Hannah";
        ClientSize = new Size(648, 480);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var activation = new System.Windows.Forms.Timer { Interval = 300 };
        activation.Tick += (_, _) =>
        {
            if (!showSignal.WaitOne(0)) return;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        };
        activation.Start();
        FormClosed += (_, _) => activation.Dispose();
        var log = new ListBox { Dock = DockStyle.Fill };
        log.Items.AddRange(activity.LoadRecent().ToArray());
        activity.EntryAdded += line => log.Items.Add(line);
        Controls.Add(log);
        activity.Record("Hannah started.");
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        Controls.Add(bar);
        var settings = Desktop.LoadSettings();
        if (!File.Exists(Desktop.DefaultSettingsPath))
        {
            Desktop.SaveSettings(settings);
            activity.Record("First-run setup complete.");
        }
        log.Visible = settings.ActivityLogExpanded;
        FormClosing += (_, _) => Desktop.SaveSettings(settings with { ActivityLogExpanded = log.Visible });
        var drawer = new ModernButton { Text = "Activity", Width = 110, Height = 36 };
        drawer.Click += (_, _) =>
        {
            log.Visible = !log.Visible;
            drawer.Text = "Activity";
        };
        activity.EntryAdded += _ => { if (!log.Visible) drawer.Text = "Activity •"; };
        bar.Controls.Add(drawer);
        var theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        theme.Items.AddRange(Enum.GetNames<ThemeMode>());
        theme.SelectedIndexChanged += (_, _) =>
        {
            Theme.Mode = (ThemeMode)theme.SelectedIndex;
            settings = settings with { Theme = Theme.Mode };
            var palette = Theme.Current;
            BackColor = palette.Canvas;
            log.BackColor = palette.Terminal;
            log.ForeColor = palette.TextPrimary;
            Invalidate(true);
        };
        theme.SelectedIndex = (int)settings.Theme;
        bar.Controls.Add(theme);
        var status = new StatusPill { Width = 120, Height = 36 };
        status.SetState("Idle");
        bar.Controls.Add(status);
        AutoScaleMode = AutoScaleMode.Dpi;
        DpiChanged += (_, _) => PerformLayout();
        AutoScroll = true;
        bar.WrapContents = true;
        MaximumSize = Screen.FromControl(this).WorkingArea.Size;
        void ResizeForActivity() => ClientSize = FitClient(Screen.FromControl(this).WorkingArea.Size, DeviceDpi, log.Visible);
        Shown += (_, _) => ResizeForActivity();
        drawer.Click += (_, _) => ResizeForActivity();
        DpiChanged += (_, _) => ResizeForActivity();
        var sources = new SourcePicker { Width = 360, Height = 74 };
        bar.Controls.Add(sources);
        void RefreshSources() => sources.SetSources(Desktop.CaptureSources());
        var refresh = new ModernButton { Text = "Refresh", Width = 95, Height = 36 };
        refresh.Click += (_, _) => RefreshSources();
        bar.Controls.Add(refresh);
        RefreshSources();
        var scan = new ModernButton { Text = "Scan panel", Width = 125, Height = 36 };
        scan.Click += async (_, _) =>
        {
            if (sources.SelectedWindow is not { } source) return;
            scan.Enabled = false;
            try
            {
                var recognition = new Recognition();
                var pin = new PinTracker();
                string? candidate = null;
                var panel = new PanelTracker(null);
                var elapsed = Stopwatch.StartNew();
                while (!IsDisposed && elapsed.Elapsed < TimeSpan.FromSeconds(15))
                {
                    using var frame = Desktop.Capture(source);
                    var result = await recognition.ReadAsync(frame);
                    if (candidate != result.Otp) pin = new PinTracker();
                    candidate = result.Otp;
                    pin.Observe(result.Pin, elapsed.Elapsed);
                    if (panel.Observe(result) != null && pin.Fresh(elapsed.Elapsed) != null)
                    {
                        activity.Record("Stable attendance panel and fresh PIN found.");
                        return;
                    }
                    await Task.Delay(250);
                }
                if (!IsDisposed) activity.Record("No fresh PIN detected.");
            }
            finally { scan.Enabled = true; }
        };
        bar.Controls.Add(scan);
        var portal = new ModernButton { Text = "Open AttendON", Width = 150, Height = 36 };
        portal.Click += (_, _) => Process.Start(new ProcessStartInfo(AttendOn.FindDefaultLocation()) { UseShellExecute = true });
        bar.Controls.Add(portal);
    }

    internal void HandleUiFailure(Exception error)
    {
        SaveFailure("UI", error);
        activity.Record(error.Message, ActivityLevel.Error);
    }

    private static void SaveFailure(string stage, Exception error)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hannah");
            Directory.CreateDirectory(folder);
            string report = $"{DateTimeOffset.Now:O}\n{stage}\n{error.GetType().FullName} (0x{error.HResult:X8})\n{error}";
            File.WriteAllText(Path.Combine(folder, "last-error.txt"), report);

            string historyPath = Path.Combine(folder, "error-history.log");
            if (File.Exists(historyPath) && new FileInfo(historyPath).Length > 256 * 1024)
            {
                var tail = File.ReadAllLines(historyPath).TakeLast(200).ToArray();
                File.WriteAllLines(historyPath, tail);
            }
            File.AppendAllText(historyPath, $"--- {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} [{stage}] ---\n{error}\n\n");
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException) { }
    }
}

internal sealed record CaptureWindow(nint Handle, string Title, bool IsReplay, string? DisplayDevice = null, Size Resolution = default)
{
    internal bool CapturesDesktopPixels => DisplayDevice != null;
    internal string KindLabel => DisplayDevice != null ? "Display" : IsReplay ? "VLC" : "Zoom";
    internal string SizeLabel => Resolution.Width > 0 && Resolution.Height > 0 ? $"{Resolution.Width} × {Resolution.Height}" : "";
    public override string ToString() => DisplayDevice != null ? Title : (IsReplay ? "VLC · " : "Zoom window · ") + Title;
}

internal sealed record SoundTrack(string Name, string? FilePath)
{
    public override string ToString() => Name;
}

internal sealed record HannahSettings(string? WarningSound, int WarningVolume, string? AttendOnLocation, bool ActivityLogExpanded = false, ThemeMode Theme = ThemeMode.Dark);

internal static partial class Desktop
{
    private static readonly string[] SupportedAudioExtensions =
        [".mp3", ".wav", ".flac", ".m4a", ".ogg", ".aac", ".wma", ".opus"];
    private const string BuiltinSentinel = "BUILTIN";
    private const string WarningSoundKey = "WarningSound=";
    private const string WarningVolumeKey = "WarningVolume=";
    private const string AttendOnLocationKey = "AttendOnLocation=";
    private const string ActivityLogExpandedKey = "ActivityLogExpanded=";
    private const string ThemeKey = "Theme=";

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
        public Size Size => new(Width, Height);
    }

    private delegate bool WindowVisitor(nint handle, nint argument);
    [DllImport("user32.dll")] private static extern bool EnumWindows(WindowVisitor callback, nint argument);
    [DllImport("user32.dll")] internal static extern bool IsWindow(nint handle);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint handle);
    [DllImport("user32.dll")] internal static extern bool IsIconic(nint handle);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint handle, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint handle, ref Point origin);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint handle, out uint process);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint handle, System.Text.StringBuilder title, int capacity);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(nint handle);
    [DllImport("user32.dll")] internal static extern bool ShowWindowAsync(nint handle, int command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")] private static extern nint GetWindowLongPtr(nint handle, int index);

    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x00000020L;
    private const long WsExToolWindow = 0x00000080L;

    internal static bool TryGetClientSize(nint handle, out Size size)
    {
        if (GetClientRect(handle, out var rect))
        {
            size = rect.Size;
            return true;
        }
        size = Size.Empty;
        return false;
    }
    internal static List<CaptureWindow> SourceWindows()
    {
        var windows = new List<CaptureWindow>();
        var sources = new Dictionary<uint, bool>();
        foreach (string name in new[] { "Zoom", "vlc" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process) sources[(uint)process.Id] = name == "vlc";
            }
        }
        EnumWindows((handle, _) =>
        {
            GetWindowThreadProcessId(handle, out uint process);
            if (!sources.TryGetValue(process, out bool replay) || !IsWindowVisible(handle) || IsIconic(handle)) return true;
            long exStyle = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
            if ((exStyle & (WsExTransparent | WsExToolWindow)) != 0) return true;
            var title = new System.Text.StringBuilder(256);
            GetWindowText(handle, title, title.Capacity);
            string name = title.ToString().Trim();
            if (name.Length == 0) return true;
            bool hasRect = GetClientRect(handle, out var rect);
            if (!replay && (!IsZoomSourceTitle(name) || !hasRect || rect.Width < 320 || rect.Height < 200))
                return true;
            windows.Add(new(handle, name, replay, null, hasRect ? rect.Size : Size.Empty));
            return true;
        }, 0);
        return windows.OrderBy(window => window.IsReplay).ToList();
    }

    internal static List<CaptureWindow> CaptureSources()
    {
        var result = SourceWindows();
        int index = 0;
        foreach (var display in Screen.AllScreens)
        {
            string primary = display.Primary ? " · Primary" : "";
            var size = display.Bounds.Size;
            result.Add(new(0, $"Display {++index}{primary}", false, display.DeviceName, size));
        }
        return result;
    }

    private static bool IsZoomSourceTitle(string title) => title.ToUpperInvariant() is not
        ("NOTIFICATION" or "ZOOM NOTIFICATION" or "ZOOM WORKPLACE" or "ZOOM" or "ZOOMPTUISHADOW" or "CAPTIONWINDOW" or
         "ZOOM CHAT" or "ZOOM TEAM CHAT" or "CHAT" or "PARTICIPANTS" or "SETTINGS" or "ZOOM SETTINGS" or
         "ZOOM MEETING CHAT" or "ZOOM WEBINAR CHAT" or "ZOOM CAPTIONS");

    internal static Rectangle CaptureBounds(CaptureWindow window)
    {
        if (window.DisplayDevice != null)
        {
            var monitor = Screen.AllScreens.FirstOrDefault(screen => screen.DeviceName == window.DisplayDevice);
            return monitor?.Bounds ?? throw new InvalidOperationException("The selected display was disconnected. Refresh the capture sources.");
        }
        return GetWindowScreenBounds(window.Handle);
    }

    internal static Rectangle GetWindowScreenBounds(nint handle)
    {
        var origin = Point.Empty;
        if (!IsWindowVisible(handle) || IsIconic(handle) ||
            !GetClientRect(handle, out var rect) || !ClientToScreen(handle, ref origin) ||
            rect.Width < 200 || rect.Height < 150)
            throw new InvalidOperationException("The selected window is unavailable. Restore it and start Hannah again.");

        var client = new Rectangle(origin, rect.Size);
        var bounds = Screen.AllScreens.Select(screen => Rectangle.Intersect(screen.Bounds, client))
            .OrderByDescending(area => (long)area.Width * area.Height).FirstOrDefault();
        if (bounds.Width < 200 || bounds.Height < 150 ||
            (long)bounds.Width * bounds.Height < (long)client.Width * client.Height * 0.9)
            throw new InvalidOperationException("Move the selected window onto one screen and start Hannah again.");

        return bounds;
    }

    internal static (Bitmap Frame, string Method) CaptureWithMethod(CaptureWindow window) =>
        window.DisplayDevice != null
            ? (CaptureScreenBounds(CaptureBounds(window)), "Display")
            : WindowCapture.CaptureWindow(window.Handle);

    internal static Bitmap Capture(CaptureWindow window) => CaptureWithMethod(window).Frame;

    internal static Bitmap CaptureScreenBounds(Rectangle bounds)
    {
        var frame = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            using var graphics = Graphics.FromImage(frame);
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            return frame;
        }
        catch
        {
            frame.Dispose();
            throw;
        }
    }

    internal static string DefaultSettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hannah", "settings.txt");

    internal static HannahSettings LoadSettings(string? settingsPath = null)
    {
        string path = settingsPath ?? DefaultSettingsPath;
        string? sound = null;
        int volume = 100;
        string? attendLocation = null;
        bool activityExpanded = false;
        ThemeMode theme = ThemeMode.Dark;
        try
        {
            if (!File.Exists(path)) return new(sound, volume, attendLocation, activityExpanded, theme);
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.StartsWith(WarningSoundKey, StringComparison.OrdinalIgnoreCase))
                {
                    var value = line[WarningSoundKey.Length..].Trim();
                    if (value.Equals(BuiltinSentinel, StringComparison.OrdinalIgnoreCase)) sound = "";
                    else if (File.Exists(value)) sound = value;
                }
                else if (line.StartsWith(WarningVolumeKey, StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(line[WarningVolumeKey.Length..].Trim(), out int parsed))
                        volume = Math.Clamp(parsed, 0, 100);
                }
                else if (line.StartsWith(AttendOnLocationKey, StringComparison.OrdinalIgnoreCase))
                {
                    var value = line[AttendOnLocationKey.Length..].Trim();
                    if (!string.IsNullOrWhiteSpace(value)) attendLocation = value;
                }
                else if (line.StartsWith(ActivityLogExpandedKey, StringComparison.OrdinalIgnoreCase))
                {
                    if (bool.TryParse(line[ActivityLogExpandedKey.Length..].Trim(), out bool parsedExpanded))
                        activityExpanded = parsedExpanded;
                }
                else if (line.StartsWith(ThemeKey, StringComparison.OrdinalIgnoreCase))
                {
                    if (Enum.TryParse<ThemeMode>(line[ThemeKey.Length..].Trim(), ignoreCase: true, out var parsedTheme))
                        theme = parsedTheme;
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return new(sound, volume, attendLocation, activityExpanded, theme);
    }

    internal static void SaveSettings(HannahSettings settings, string? settingsPath = null)
    {
        string path = settingsPath ?? DefaultSettingsPath;
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var lines = new List<string>();
            if (File.Exists(path))
            {
                foreach (var raw in File.ReadAllLines(path))
                {
                    var trimmed = raw.Trim();
                    if (trimmed.Length == 0 ||
                        trimmed.StartsWith(WarningSoundKey, StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith(WarningVolumeKey, StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith(AttendOnLocationKey, StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith(ActivityLogExpandedKey, StringComparison.OrdinalIgnoreCase) ||
                        trimmed.StartsWith(ThemeKey, StringComparison.OrdinalIgnoreCase))
                        continue;
                    lines.Add(raw);
                }
            }
            if (settings.WarningSound != null)
                lines.Add(WarningSoundKey + (settings.WarningSound == "" ? BuiltinSentinel : settings.WarningSound));
            lines.Add(WarningVolumeKey + Math.Clamp(settings.WarningVolume, 0, 100));
            if (!string.IsNullOrWhiteSpace(settings.AttendOnLocation))
                lines.Add(AttendOnLocationKey + settings.AttendOnLocation.Trim());
            lines.Add(ActivityLogExpandedKey + (settings.ActivityLogExpanded ? "true" : "false"));
            lines.Add(ThemeKey + settings.Theme);
            File.WriteAllLines(path, lines);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

}
