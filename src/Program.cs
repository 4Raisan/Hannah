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
