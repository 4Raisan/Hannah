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
        var drawer = new Button { Text = "Activity", Width = 110, Height = 36 };
        drawer.Click += (_, _) =>
        {
            log.Visible = !log.Visible;
            drawer.Text = "Activity";
        };
        activity.EntryAdded += _ => { if (!log.Visible) drawer.Text = "Activity •"; };
        bar.Controls.Add(drawer);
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
