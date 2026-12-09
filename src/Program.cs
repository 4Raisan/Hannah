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
        Application.Run(new HannahWindow(showSignal));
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
}
