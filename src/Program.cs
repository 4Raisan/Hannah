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
        if (args is ["--check-dependencies"])
        {
            try { _ = new Recognition(); }
            catch (InvalidOperationException) { Environment.ExitCode = 20; }
            catch (Exception) { Environment.ExitCode = 21; }
            return;
        }
        if (args.Length == 3 && args[0] == "--replay-window")
        {
            var report = args[2];
            try
            {
                var video = Desktop.SourceWindows().Single(window => window.IsReplay && window.Handle == nint.Parse(args[1]));
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(38));
                using var log = new StreamWriter(report, append: false) { AutoFlush = true };
                var progress = new InlineProgress(message => log.WriteLine(message));
                var run = new AttendanceRun(video, progress);
                var task = run.ReplayAsync(timeout.Token);
                task.GetAwaiter().GetResult();
            }
            catch (Exception error)
            {
                File.AppendAllText(report, error.Message + Environment.NewLine);
                Environment.ExitCode = 1;
            }
            return;
        }
        if (args is ["--test-warning", var soundReport])
        {
            using var sample = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            File.WriteAllText(soundReport, Desktop.PlayWarning(preview: true, cancellation: sample.Token)
                ? "Source MP3 played" : "Source MP3 could not play");
            return;
        }
        if (args is ["--probe", var image, var output])
        {
            try
            {
                using var frame = new Bitmap(image);
                var clock = Stopwatch.StartNew();
                var result = new Recognition().ReadAsync(frame).GetAwaiter().GetResult();
                var pin = new PinTracker();
                pin.Observe("75", TimeSpan.Zero);
                pin.Observe("75", TimeSpan.FromMilliseconds(300));
                bool oldPinRejected = pin.Fresh(TimeSpan.FromMilliseconds(300)) == null;
                pin.Observe("03", TimeSpan.FromMilliseconds(650));
                bool oneFrameRejected = pin.Fresh(TimeSpan.FromMilliseconds(650)) == null;
                pin.Observe("03", TimeSpan.FromMilliseconds(900));
                bool freshPinAccepted = pin.Fresh(TimeSpan.FromSeconds(1)) == "03";
                bool stalePinRejected = pin.Fresh(TimeSpan.FromSeconds(2)) == null;
                pin.Observe(null, TimeSpan.FromMilliseconds(1020));
                bool missingPanelRejected = pin.Fresh(TimeSpan.FromMilliseconds(1020)) == null;
                File.WriteAllText(output, $"QR={result.HasQr}; OTP={result.Otp}; PIN={result.Pin}; elapsed={clock.ElapsedMilliseconds}ms\n" +
                    $"oldRejected={oldPinRejected}; oneFrameRejected={oneFrameRejected}; freshAccepted={freshPinAccepted}; staleRejected={stalePinRejected}; missingPanelRejected={missingPanelRejected}");
            }
            catch (Exception error)
            {
                File.WriteAllText(output, error.ToString());
                Environment.ExitCode = 1;
            }
            return;
        }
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

    private sealed class InlineProgress(Action<string> report) : IProgress<string>
    {
        public void Report(string value) => report(value);
    }
}

internal sealed class HannahWindow : Form
{
    private const int BaseLeftCol = 556;
    private const int BaseCardW = 542;
    private const string RepoUrl = "https://github.com/4Raisan/Hannah";
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/4Raisan/Hannah/releases/latest";
    private static readonly Version AppVersion = typeof(HannahWindow).Assembly.GetName().Version is { } v
        ? new Version(v.Major, v.Minor, Math.Max(0, v.Build))
        : new Version(1, 2, 0);
    private static readonly string AppVersionLabel = $"v{AppVersion.Major}.{AppVersion.Minor}.{AppVersion.Build}";
    private static readonly HttpClient UpdateHttp = CreateUpdateHttpClient();

    private readonly SourcePicker sourcePicker = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 10) };
    private readonly ModernButton arm = new() { Kind = ButtonKind.Primary, Text = "Arm Hannah", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
    private readonly ModernButton stop = new() { Kind = ButtonKind.Danger, Text = "Stop", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0), Enabled = false };
    private readonly ModernButton refresh = new() { Kind = ButtonKind.Secondary, Text = "Refresh", AccessibleName = "Refresh windows", Dock = DockStyle.Fill, Margin = new Padding(0) };

    private readonly TextBox attendLocationBox = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, AccessibleName = "AttendON location", PlaceholderText = "Paste app shortcut path or URL, or click Browse..." };
    private readonly ModernButton useBrowserBtn = new() { Kind = ButtonKind.Subtle, Text = "Main browser", AccessibleName = "Use main browser", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
    private readonly ModernButton openAttendBtn = new() { Kind = ButtonKind.Subtle, Text = "Open", AccessibleName = "Open portal", Dock = DockStyle.Fill, Margin = new Padding(0) };
    private readonly ModernButton browseAttendOn = new() { Kind = ButtonKind.Secondary, Text = "Browse...", AccessibleName = "Browse AttendON location", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
    private readonly ModernButton autoAttendOn = new() { Kind = ButtonKind.Secondary, Text = "Auto", AccessibleName = "Auto-detect AttendON location", Dock = DockStyle.Fill, Margin = new Padding(0) };

    private readonly ModernDropdown sounds = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0), AccessibleName = "Warning sound" };
    private readonly ModernButton browseSound = new() { Kind = ButtonKind.Secondary, Text = "Browse...", AccessibleName = "Browse warning sound", Dock = DockStyle.Fill, Margin = new Padding(0) };
    private readonly ModernSlider volumeSlider = new() { Minimum = 0, Maximum = 100, Value = 100, Dock = DockStyle.Fill, Margin = new Padding(6, 0, 6, 0), AccessibleName = "Warning volume" };
    private readonly Label volumeLabel = new() { Text = "100%", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, AccessibleName = "Warning volume percent", Margin = new Padding(0) };

    private readonly CardPanel testCard = new() { Margin = new Padding(0, 0, 0, 10), Visible = true };
    private readonly ModernButton test = new() { Kind = ButtonKind.Secondary, Text = "Test / Niva", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
    private readonly ModernButton testSound = new() { Kind = ButtonKind.Secondary, Text = "Test warning", Dock = DockStyle.Fill, Margin = new Padding(0) };

    private readonly Label status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Text = "Select a Zoom window, display, or VLC recording." };
    private readonly ModernButton stopAlarmQuick = new() { Kind = ButtonKind.Danger, Text = "Stop warning", AccessibleName = "Stop active warning", Dock = DockStyle.Fill, Visible = false, Margin = new Padding(8, 2, 0, 2) };
    private readonly StatusPill statusPill = new() { Dock = DockStyle.Fill, Margin = new Padding(0) };

    private readonly ModernButton darkThemeBtn = new() { Kind = ButtonKind.ThemeDark, Text = "", AccessibleName = "Dark theme", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 3, 0) };
    private readonly ModernButton lightThemeBtn = new() { Kind = ButtonKind.ThemeLight, Text = "", AccessibleName = "Light theme", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 3, 0) };
    private readonly ModernButton leafThemeBtn = new() { Kind = ButtonKind.ThemeLeaf, Text = "", AccessibleName = "Forest theme", Dock = DockStyle.Fill, Margin = new Padding(0) };

    private readonly BufferedTableLayoutPanel footerBar = new() { ColumnCount = 4, RowCount = 1, Margin = new Padding(0) };
    private readonly Label versionLabel = new() { Text = AppVersionLabel, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AccessibleName = "App version", Margin = new Padding(2, 0, 0, 0) };
    private readonly ModernButton updateBtn = new() { Kind = ButtonKind.Primary, Text = "", AccessibleName = "Update available", Dock = DockStyle.Fill, Visible = false, Margin = new Padding(0, 1, 8, 1) };
    private readonly ModernButton starBtn = new() { Kind = ButtonKind.Secondary, Text = "★ Star on GitHub", AccessibleName = "Star on GitHub", Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 1) };
    private string? latestReleaseUrl;
    private bool statusIsError;
    private bool statusIsWarning;

    private readonly ActivityLog activity = new();
    private readonly List<string> activityLines = [];
    private readonly BufferedTableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    private readonly BufferedFlowLayoutPanel leftPanel = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = false, Margin = new Padding(0) };
    private readonly BufferedTableLayoutPanel rightHost = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Margin = new Padding(0) };
    private readonly ActivityLogRail activityRail = new() { AccessibleName = "Expand activity log", Dock = DockStyle.Fill };
    private readonly BufferedTableLayoutPanel activityPanel = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
    private readonly ModernButton copyLog = new() { Kind = ButtonKind.CopyIcon, Text = "", AccessibleName = "Copy activity log", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
    private readonly ModernButton clearLog = new() { Kind = ButtonKind.Subtle, Text = "Clear", AccessibleName = "Clear activity log", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
    private readonly ModernButton collapseLog = new() { Kind = ButtonKind.CollapseIcon, Text = "", AccessibleName = "Collapse activity log", Dock = DockStyle.Fill, Margin = new Padding(0) };
    private readonly RichTextBox activityBox = new()
    {
        ReadOnly = true,
        BorderStyle = BorderStyle.None,
        ScrollBars = RichTextBoxScrollBars.Vertical,
        WordWrap = true,
        DetectUrls = false,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 8.5f),
        AccessibleName = "Activity log"
    };

    private readonly BufferedTableLayoutPanel header;
    private readonly PictureBox logo;
    private readonly Label title;
    private readonly CardPanel themeStrip;
    private readonly CardPanel sourceCard;
    private readonly BufferedTableLayoutPanel sourceFlow;
    private readonly BufferedTableLayoutPanel mainButtons;
    private readonly CardPanel attendCard;
    private readonly BufferedTableLayoutPanel attendFlow;
    private readonly BufferedTableLayoutPanel attendHeaderRow;
    private readonly BufferedTableLayoutPanel attendRow;
    private readonly CardPanel attendInputWrap;
    private readonly CardPanel soundCard;
    private readonly BufferedTableLayoutPanel soundFlow;
    private readonly BufferedTableLayoutPanel soundRow;
    private readonly BufferedTableLayoutPanel volumeRow;
    private readonly Label volumeCaption;
    private readonly BufferedTableLayoutPanel testFlow;
    private readonly BufferedTableLayoutPanel testHeaderRow;
    private readonly BufferedTableLayoutPanel testRow;
    private readonly CardPanel statusCard;
    private readonly BufferedTableLayoutPanel statusRow;
    private readonly BufferedTableLayoutPanel logHeader;
    private readonly CardPanel logCard;
    private readonly Label sourceLabel;
    private readonly Label roundsLabel = SectionLabel("Attendance rounds");
    private readonly RoundPicker rounds = new();
    private readonly Label attendLabel;
    private readonly Label soundLabel;
    private readonly Label testLabel;
    private readonly Label testHint;
    private readonly Label activityTitle;

    private readonly NotifyIcon tray = new() { Text = "Hannah", Visible = true };
    private readonly ToolTip tips = new() { AutoPopDelay = 5000, InitialDelay = 400, ReshowDelay = 200 };
    private readonly RegisteredWaitHandle? showWait;
    private CancellationTokenSource? session;
    private CancellationTokenSource? activeWarning;
    private Task activeWarningTask = Task.CompletedTask;
    private bool sessionIsTest;
    private bool updatingSounds;
    private bool loadingSettings;
    private bool activityExpanded;
    private int redrawLockDepth;
    private int lastLoggedVolume = 100;
    private string savedAttendLocation = "";
    private string runStage = "Idle";

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(nint hWnd, nint lprcUpdate, nint hrgnUpdate, uint flags);

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED eliminates Win32 child-control resize flicker
            return cp;
        }
    }

    private void BeginRedrawLock()
    {
        if (redrawLockDepth++ == 0 && IsHandleCreated)
            _ = SendMessage(Handle, 0x000B /* WM_SETREDRAW */, 0, 0);
    }

    private void EndRedrawLock()
    {
        if (redrawLockDepth <= 0) { redrawLockDepth = 0; return; }
        if (--redrawLockDepth == 0 && IsHandleCreated)
        {
            _ = SendMessage(Handle, 0x000B /* WM_SETREDRAW */, 1, 0);
            _ = RedrawWindow(Handle, 0, 0, 0x0585 /* RDW_INVALIDATE | RDW_ERASE | RDW_FRAME | RDW_ALLCHILDREN | RDW_UPDATENOW */);
        }
    }

    public HannahWindow(EventWaitHandle? showSignal = null)
    {
        Text = "Hannah";
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9.5f);

        Icon? brand = null;
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Hannah.ico");
        if (File.Exists(iconPath))
        {
            brand = new Icon(iconPath, 48, 48);
        }
        else
        {
            using var iconStream = typeof(HannahWindow).Assembly.GetManifestResourceStream("Hannah.ico");
            if (iconStream != null)
            {
                brand = new Icon(iconStream, 48, 48);
            }
            else if (!string.IsNullOrEmpty(Environment.ProcessPath) && File.Exists(Environment.ProcessPath))
            {
                brand = Icon.ExtractAssociatedIcon(Environment.ProcessPath);
            }
        }
        Icon = brand ?? SystemIcons.Information;
        tray.Icon = Icon;

        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Header: logo + title + theme switcher strip + status pill
        logo = new PictureBox { Image = brand?.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 2, 10, 0) };
        title = new Label { Text = "Hannah", AutoSize = true, Font = new Font("Segoe UI", 17.5f, FontStyle.Bold), Margin = new Padding(0, 1, 0, 0) };

        themeStrip = new CardPanel { Surface = CardSurface.Card, CornerRadius = 9f, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 8, 4), Padding = new Padding(4, 3, 4, 3) };
        var themeGrid = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        themeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        themeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        themeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        themeGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        themeGrid.Controls.Add(darkThemeBtn, 0, 0);
        themeGrid.Controls.Add(lightThemeBtn, 1, 0);
        themeGrid.Controls.Add(leafThemeBtn, 2, 0);
        themeStrip.Controls.Add(themeGrid);

        header = new BufferedTableLayoutPanel { ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, 12) };
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Controls.Add(logo, 0, 0);
        header.Controls.Add(title, 1, 0);
        header.Controls.Add(themeStrip, 2, 0);
        header.Controls.Add(statusPill, 3, 0);

        // Section 1: Capture source card
        sourceCard = new CardPanel { Margin = new Padding(0, 0, 0, 12) };
        sourceFlow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
        sourceFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sourceLabel = SectionLabel("Capture source");
        mainButtons = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        mainButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        mainButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        mainButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        mainButtons.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mainButtons.Controls.Add(arm, 0, 0);
        mainButtons.Controls.Add(stop, 1, 0);
        mainButtons.Controls.Add(refresh, 2, 0);
        var sourceHeader = new BufferedTableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty
        };
        sourceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        sourceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        sourceHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        sourceHeader.Controls.Add(sourceLabel, 0, 0);
        sourceHeader.Controls.Add(roundsLabel, 1, 0);
        sourceHeader.Controls.Add(rounds, 2, 0);
        sourceFlow.Controls.Add(sourceHeader, 0, 0);
        sourceFlow.Controls.Add(sourcePicker, 0, 1);
        sourceFlow.Controls.Add(mainButtons, 0, 2);
        sourceCard.Controls.Add(sourceFlow);

        // Section 2: AttendON location card
        attendCard = new CardPanel { Margin = new Padding(0, 0, 0, 12) };
        attendFlow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
        attendFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        attendHeaderRow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        attendHeaderRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        attendLabel = SectionLabel("AttendON location");
        useBrowserBtn.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        openAttendBtn.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        attendHeaderRow.Controls.Add(attendLabel, 0, 0);
        attendHeaderRow.Controls.Add(useBrowserBtn, 1, 0);
        attendHeaderRow.Controls.Add(openAttendBtn, 2, 0);

        attendRow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 6, 0, 0) };
        attendRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        attendInputWrap = new CardPanel { Surface = CardSurface.Input, CornerRadius = 8f, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
        attendInputWrap.Controls.Add(attendLocationBox);
        attendRow.Controls.Add(attendInputWrap, 0, 0);
        attendRow.Controls.Add(browseAttendOn, 1, 0);
        attendRow.Controls.Add(autoAttendOn, 2, 0);
        attendFlow.Controls.Add(attendHeaderRow, 0, 0);
        attendFlow.Controls.Add(attendRow, 0, 1);
        attendCard.Controls.Add(attendFlow);

        // Section 3: Warning sound & Volume card
        soundCard = new CardPanel { Margin = new Padding(0, 0, 0, 12) };
        soundFlow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
        soundFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        soundLabel = SectionLabel("Warning sound");
        soundRow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 6, 0, 8) };
        soundRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        soundRow.Controls.Add(sounds, 0, 0);
        soundRow.Controls.Add(browseSound, 1, 0);

        volumeRow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        volumeRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        volumeCaption = new Label { Text = "Volume", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0) };
        volumeLabel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        volumeRow.Controls.Add(volumeCaption, 0, 0);
        volumeRow.Controls.Add(volumeSlider, 1, 0);
        volumeRow.Controls.Add(volumeLabel, 2, 0);
        soundFlow.Controls.Add(soundLabel, 0, 0);
        soundFlow.Controls.Add(soundRow, 0, 1);
        soundFlow.Controls.Add(volumeRow, 0, 2);
        soundCard.Controls.Add(soundFlow);

        // Section 4: Side-by-side Test section
        testFlow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
        testFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        testHeaderRow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        testHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        testHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        testHeaderRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        testLabel = SectionLabel("Test");
        testHint = new Label { Text = "VLC replay & warning check", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8.5f), Margin = new Padding(0) };
        testHeaderRow.Controls.Add(testLabel, 0, 0);
        testHeaderRow.Controls.Add(testHint, 1, 0);

        testRow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 6, 0, 0) };
        testRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        testRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        testRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        testRow.Controls.Add(test, 0, 0);
        testRow.Controls.Add(testSound, 1, 0);
        testFlow.Controls.Add(testHeaderRow, 0, 0);
        testFlow.Controls.Add(testRow, 0, 1);
        testCard.Controls.Add(testFlow);

        // Status banner
        statusCard = new CardPanel { Surface = CardSurface.Terminal, Margin = new Padding(0, 0, 0, 8) };
        statusRow = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        statusRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        statusRow.Controls.Add(status, 0, 0);
        statusRow.Controls.Add(stopAlarmQuick, 1, 0);
        statusCard.Controls.Add(statusRow);

        // Bottom edge bar: version readout + update button (synced with GitHub Releases) + Star on GitHub
        versionLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        updateBtn.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        starBtn.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        footerBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        footerBar.Controls.Add(versionLabel, 0, 0);
        footerBar.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = new Padding(0) }, 1, 0);
        footerBar.Controls.Add(updateBtn, 2, 0);
        footerBar.Controls.Add(starBtn, 3, 0);

        leftPanel.Controls.AddRange([header, sourceCard, attendCard, soundCard, testCard, statusCard, footerBar]);

        // Right column: Expanded Activity log panel + Minimized expand rail
        rightHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        rightHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        activityPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        logHeader = new BufferedTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, 8) };
        logHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        activityTitle = new Label { Text = "Activity log", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Margin = new Padding(2, 0, 0, 0) };
        logHeader.Controls.Add(activityTitle, 0, 0);
        logHeader.Controls.Add(copyLog, 1, 0);
        logHeader.Controls.Add(clearLog, 2, 0);
        logHeader.Controls.Add(collapseLog, 3, 0);

        logCard = new CardPanel { Dock = DockStyle.Fill, Surface = CardSurface.Terminal, Padding = new Padding(10, 8, 8, 8), Margin = new Padding(0) };
        logCard.Controls.Add(activityBox);

        activityPanel.Controls.Add(logHeader, 0, 0);
        activityPanel.Controls.Add(logCard, 0, 1);

        rightHost.Controls.Add(activityPanel, 0, 0);
        rightHost.Controls.Add(activityRail, 0, 0);

        root.Controls.Add(leftPanel, 0, 0);
        root.Controls.Add(rightHost, 1, 0);
        Controls.Add(root);

        tips.SetToolTip(darkThemeBtn, "Dark mode");
        tips.SetToolTip(lightThemeBtn, "Light mode");
        tips.SetToolTip(leafThemeBtn, "Forest theme");
        tips.SetToolTip(copyLog, "Copy activity log");
        tips.SetToolTip(clearLog, "Clear activity log");
        tips.SetToolTip(collapseLog, "Minimize activity log");
        tips.SetToolTip(activityRail, "Click to expand activity log");
        tips.SetToolTip(refresh, "Refresh capture sources, thumbnails, and sound tracks");
        tips.SetToolTip(autoAttendOn, "Auto-detect installed shortcut or URL");
        tips.SetToolTip(useBrowserBtn, "Use & save your default main browser URL instead of a desktop app shortcut");
        tips.SetToolTip(openAttendBtn, "Open AttendON right now in your selected browser or shortcut");
        tips.SetToolTip(starBtn, "Support Hannah on GitHub");
        tips.SetToolTip(updateBtn, "Open latest GitHub Release download page");

        if (showSignal != null)
        {
            showWait = ThreadPool.RegisterWaitForSingleObject(showSignal, (_, _) =>
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    try { BeginInvoke(() => RestoreFromTray(logRestore: true)); }
                    catch (ObjectDisposedException) { }
                    catch (InvalidOperationException) { }
                }
            }, null, -1, executeOnlyOnce: false);
        }

        foreach (string line in activity.LoadRecent(80)) activityLines.Add(line);
        activity.EntryAdded += OnActivityEntryAdded;
        Shown += (_, _) =>
        {
            ScrollActivityToEnd();
            _ = CheckForUpdatesAsync();
        };

        darkThemeBtn.Click += (_, _) => SetTheme(ThemeMode.Dark, persist: true, logChange: true);
        lightThemeBtn.Click += (_, _) => SetTheme(ThemeMode.Light, persist: true, logChange: true);
        leafThemeBtn.Click += (_, _) => SetTheme(ThemeMode.Leaf, persist: true, logChange: true);
        starBtn.Click += (_, _) => OpenExternalUrl(RepoUrl);
        updateBtn.Click += (_, _) => OpenExternalUrl(latestReleaseUrl ?? $"{RepoUrl}/releases/latest");

        refresh.Click += (_, _) => { RefreshWindows(); RefreshSounds(); };
        sourcePicker.SelectedSourceChanged += (_, _) => UpdateActions();
        sounds.SelectedIndexChanged += (_, _) =>
        {
            if (loadingSettings || updatingSounds || sounds.SelectedItem is not SoundTrack track) return;
            PersistSettings();
            activity.Record($"Warning sound set to {track.Name}.");
        };
        browseSound.Click += (_, _) => BrowseWarningSound();
        volumeSlider.ValueChanged += (_, _) =>
        {
            volumeLabel.Text = $"{volumeSlider.Value}%";
            if (!loadingSettings) PersistSettings();
        };
        volumeSlider.ValueCommitted += (_, _) => LogVolumeIfChanged();
        browseAttendOn.Click += (_, _) => BrowseAttendLocation();
        autoAttendOn.Click += (_, _) => SetAttendLocation(AttendOn.FindDefaultLocation(), "auto-detected");
        useBrowserBtn.Click += (_, _) => UseMainBrowserOption();
        openAttendBtn.Click += (_, _) => OpenConfiguredAttendOn();
        attendLocationBox.Leave += (_, _) => SetAttendLocation(attendLocationBox.Text, "updated");
        attendLocationBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            SetAttendLocation(attendLocationBox.Text, "updated");
        };

        activityRail.Click += (_, _) => SetActivityExpanded(true);
        collapseLog.Click += (_, _) => SetActivityExpanded(false);

        testSound.Click += async (_, _) => await TestWarningAsync();
        stopAlarmQuick.Click += (_, _) => { CancelWarning(); activity.Record("Warning audio stopped."); };
        arm.Click += async (_, _) => await RunAsync(testMode: false);
        test.Click += async (_, _) => await RunAsync(testMode: true);
        stop.Click += (_, _) => { session?.Cancel(); CancelWarning(); };
        copyLog.Click += (_, _) =>
        {
            if (activityBox.TextLength == 0)
            {
                SetStatus("Activity log is empty.", isWarning: true);
                return;
            }
            Clipboard.SetText(string.Join(Environment.NewLine, activityBox.Lines));
            copyLog.ShowCopied();
            SetStatus("Activity log copied to clipboard.");
        };
        clearLog.Click += (_, _) =>
        {
            activity.Clear();
            activityLines.Clear();
            activityBox.Clear();
            activityRail.HasUnread = false;
            SetStatus("Activity log cleared.");
        };
        tray.DoubleClick += (_, _) => RestoreFromTray();
        Resize += (_, _) => { if (WindowState == FormWindowState.Minimized) Hide(); };
        FormClosing += (_, _) => { PopupScrim.HideAll(); showWait?.Unregister(null!); session?.Cancel(); CancelWarning(); };
        FormClosed += (_, _) =>
        {
            activity.EntryAdded -= OnActivityEntryAdded;
            logo.Image?.Dispose();
            title.Font.Dispose();
            roundsLabel.Font.Dispose();
            sourceLabel.Font.Dispose();
            attendLabel.Font.Dispose();
            soundLabel.Font.Dispose();
            testLabel.Font.Dispose();
            testHint.Font.Dispose();
            volumeLabel.Font.Dispose();
            activityTitle.Font.Dispose();
            activityBox.Font.Dispose();
            versionLabel.Font.Dispose();
            updateBtn.Font.Dispose();
            starBtn.Font.Dispose();
            useBrowserBtn.Font.Dispose();
            openAttendBtn.Font.Dispose();
            tips.Dispose();
            tray.Dispose();
            brand?.Dispose();
        };

        bool isFirstRun = !File.Exists(Desktop.DefaultSettingsPath);
        loadingSettings = true;
        try
        {
            var settings = Desktop.LoadSettings();
            Theme.Mode = settings.Theme;
            volumeSlider.Value = settings.WarningVolume;
            volumeLabel.Text = $"{settings.WarningVolume}%";
            lastLoggedVolume = settings.WarningVolume;
            savedAttendLocation = string.IsNullOrWhiteSpace(settings.AttendOnLocation)
                ? AttendOn.FindDefaultLocation()
                : settings.AttendOnLocation;
            attendLocationBox.Text = savedAttendLocation;
            UpdateAttendOptionButtons();
            activityExpanded = settings.ActivityLogExpanded;
            RefreshWindows();
            RefreshSounds(settings.WarningSound);
        }
        finally
        {
            loadingSettings = false;
        }
        ApplyTheme();
        ApplyResponsiveLayout(DeviceDpi);
        UpdateStatusPill();
        activity.Record("Hannah started.");
        if (isFirstRun)
        {
            PersistSettings();
            SetStatus("Welcome! Pick your Zoom window or display above, verify the target path, then click Arm Hannah.");
            activity.Record("First-run setup complete. Select a capture source and confirm your target shortcut or URL before arming.");
        }
        activityRail.HasUnread = false;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyTitleBar(Handle);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApplyResponsiveLayout(e.DeviceDpiNew);
        Theme.ApplyTitleBar(Handle);
    }

    internal static Size FitClient(Size work, int dpi, bool expanded) => new(
        Math.Clamp(work.Width - Theme.Scale(24, dpi), 1, Theme.Scale(expanded ? 1048 : 648, dpi)),
        Math.Clamp(work.Height - Theme.Scale(48, dpi), 1, Theme.Scale(704, dpi)));

    private int S(int px, int dpi) => Theme.Scale(px, dpi);

    private void SetTheme(ThemeMode mode, bool persist, bool logChange)
    {
        if (Theme.Mode == mode) return;
        Theme.Mode = mode;
        ApplyTheme();
        if (persist && !loadingSettings) PersistSettings();
        if (logChange) activity.Record($"Theme switched to {mode}.");
    }

    private void ApplyTheme()
    {
        var p = Theme.Current;
        BeginRedrawLock();
        try
        {
            if (IsHandleCreated) Theme.ApplyTitleBar(Handle);

            BackColor = p.Canvas;
            ForeColor = p.TextPrimary;
            root.BackColor = p.Canvas;
            leftPanel.BackColor = p.Canvas;
            rightHost.BackColor = p.Canvas;
            header.BackColor = p.Canvas;
            activityPanel.BackColor = p.Canvas;
            logHeader.BackColor = p.Canvas;

            sourceFlow.BackColor = p.Card;
            mainButtons.BackColor = p.Card;
            attendFlow.BackColor = p.Card;
            attendHeaderRow.BackColor = p.Card;
            attendRow.BackColor = p.Card;
            soundFlow.BackColor = p.Card;
            soundRow.BackColor = p.Card;
            volumeRow.BackColor = p.Card;
            testFlow.BackColor = p.Card;
            testHeaderRow.BackColor = p.Card;
            testRow.BackColor = p.Card;

            statusRow.BackColor = p.Terminal;
            status.BackColor = p.Terminal;
            status.ForeColor = statusIsError ? p.DangerHover : statusIsWarning ? p.Warn : p.TextPrimary;
            footerBar.BackColor = p.Canvas;
            versionLabel.ForeColor = p.TextMuted;

            attendLocationBox.BackColor = p.Input;
            attendLocationBox.ForeColor = p.TextPrimary;

            title.ForeColor = p.TextPrimary;
            activityTitle.ForeColor = p.TextPrimary;
            roundsLabel.ForeColor = sourceLabel.ForeColor = p.TextMuted;
            rounds.Invalidate();
            attendLabel.ForeColor = p.TextMuted;
            soundLabel.ForeColor = p.TextMuted;
            testLabel.ForeColor = p.TextMuted;
            testHint.ForeColor = p.TextMuted;
            volumeCaption.ForeColor = p.TextMuted;
            volumeLabel.ForeColor = p.Accent;

            darkThemeBtn.Selected = Theme.Mode == ThemeMode.Dark;
            lightThemeBtn.Selected = Theme.Mode == ThemeMode.Light;
            leafThemeBtn.Selected = Theme.Mode == ThemeMode.Leaf;

            activityBox.BackColor = p.Terminal;
            activityBox.ForeColor = p.TextPrimary;
            RerenderActivityBox();
            UpdateStatusPill();
        }
        finally
        {
            EndRedrawLock();
        }
    }

    private void ApplyResponsiveLayout(int dpi)
    {
        BeginRedrawLock();
        SuspendLayout();
        try
        {
            int padX = S(16, dpi);
            int padTop = S(12, dpi);
            int padBottom = S(9, dpi);
            int leftColW = S(BaseLeftCol, dpi);
            int cardW = S(BaseCardW, dpi);
            int cardPadX = S(16, dpi);
            int cardPadY = S(11, dpi);
            int gap = S(10, dpi);

            root.Padding = new Padding(padX, padTop, padX, padBottom);
            root.ColumnStyles.Clear();
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, leftColW));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            rightHost.Padding = new Padding(S(10, dpi), 0, 0, 0);

            // Header sizing
            logo.Size = new Size(S(36, dpi), S(36, dpi));
            header.Size = new Size(cardW, S(44, dpi));
            header.Margin = new Padding(0, 0, 0, gap);
            header.ColumnStyles.Clear();
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(46, dpi)));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(120, dpi)));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(116, dpi)));
            themeStrip.Margin = new Padding(0, S(4, dpi), S(10, dpi), S(4, dpi));
            themeStrip.Padding = new Padding(S(4, dpi), S(3, dpi), S(4, dpi), S(3, dpi));
            statusPill.Margin = new Padding(0, S(4, dpi), 0, S(4, dpi));

            // Capture source card
            sourceCard.Size = new Size(cardW, S(194, dpi));
            sourceCard.Padding = new Padding(cardPadX, cardPadY, cardPadX, cardPadY);
            sourceCard.Margin = new Padding(0, 0, 0, gap);
            sourceFlow.RowStyles.Clear();
            sourceFlow.RowStyles.Add(new RowStyle(SizeType.Absolute, S(29, dpi)));
            sourceFlow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            sourceFlow.RowStyles.Add(new RowStyle(SizeType.Absolute, S(38, dpi)));
            sourcePicker.SetScale(dpi);

            // AttendON location card
            attendCard.Size = new Size(cardW, S(96, dpi));
            attendCard.Padding = new Padding(cardPadX, cardPadY, cardPadX, cardPadY);
            attendCard.Margin = new Padding(0, 0, 0, gap);
            attendFlow.RowStyles.Clear();
            attendFlow.RowStyles.Add(new RowStyle(SizeType.Absolute, S(28, dpi)));
            attendFlow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            attendHeaderRow.ColumnStyles.Clear();
            attendHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            attendHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(104, dpi)));
            attendHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(68, dpi)));
            attendRow.ColumnStyles.Clear();
            attendRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            attendRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(92, dpi)));
            attendRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(68, dpi)));
            attendInputWrap.Padding = new Padding(S(10, dpi), S(8, dpi), S(10, dpi), S(6, dpi));

            // Warning sound card
            soundCard.Size = new Size(cardW, S(124, dpi));
            soundCard.Padding = new Padding(cardPadX, cardPadY, cardPadX, cardPadY);
            soundCard.Margin = new Padding(0, 0, 0, gap);
            soundFlow.RowStyles.Clear();
            soundFlow.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22, dpi)));
            soundFlow.RowStyles.Add(new RowStyle(SizeType.Absolute, S(50, dpi)));
            soundFlow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            soundRow.ColumnStyles.Clear();
            soundRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            soundRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(92, dpi)));
            sounds.SetScale(dpi);
            volumeRow.ColumnStyles.Clear();
            volumeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(62, dpi)));
            volumeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            volumeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(50, dpi)));
            volumeSlider.SetScale(dpi);

            // Side-by-side Test card
            testCard.Size = new Size(cardW, S(86, dpi));
            testCard.Padding = new Padding(cardPadX, S(10, dpi), cardPadX, S(10, dpi));
            testCard.Margin = new Padding(0, 0, 0, gap);
            testFlow.RowStyles.Clear();
            testFlow.RowStyles.Add(new RowStyle(SizeType.Absolute, S(22, dpi)));
            testFlow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Status bar
            statusCard.Size = new Size(cardW, S(54, dpi));
            statusCard.Padding = new Padding(S(14, dpi), S(8, dpi), S(14, dpi), S(8, dpi));
            statusCard.Margin = new Padding(0, 0, 0, S(6, dpi));
            statusRow.ColumnStyles.Clear();
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, stopAlarmQuick.Visible ? S(112, dpi) : 0));

            // Bottom edge bar: version label + optional update button + Star on GitHub button
            footerBar.Size = new Size(cardW, S(28, dpi));
            footerBar.Margin = new Padding(0);
            footerBar.ColumnStyles.Clear();
            footerBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(64, dpi)));
            footerBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footerBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, updateBtn.Visible ? S(128, dpi) : 0));
            footerBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(132, dpi)));

            // Activity panel header
            activityPanel.RowStyles.Clear();
            activityPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, S(42, dpi)));
            activityPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            logHeader.ColumnStyles.Clear();
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(40, dpi)));
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(70, dpi)));
            logHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(34, dpi)));

            activityPanel.Visible = activityExpanded;
            activityRail.Visible = !activityExpanded;

            var fit = FitClient(Screen.FromControl(this).WorkingArea.Size, dpi, activityExpanded);
            int finalW = fit.Width;
            int finalH = fit.Height;
            leftPanel.AutoScroll = finalH < S(704, dpi);

            if (ClientSize.Width != finalW || ClientSize.Height != finalH)
                ClientSize = new Size(finalW, finalH);
        }
        finally
        {
            ResumeLayout(true);
            PerformLayout();
            EndRedrawLock();
        }
    }

    private void ApplyActivityExpansionFast()
    {
        BeginRedrawLock();
        SuspendLayout();
        try
        {
            activityPanel.Visible = activityExpanded;
            activityRail.Visible = !activityExpanded;

            int dpi = DeviceDpi;
            int finalW = FitClient(Screen.FromControl(this).WorkingArea.Size, dpi, activityExpanded).Width;

            if (ClientSize.Width != finalW)
                ClientSize = new Size(finalW, ClientSize.Height);
        }
        finally
        {
            ResumeLayout(true);
            PerformLayout();
            EndRedrawLock();
        }
    }

    private static Label SectionLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        Margin = new Padding(0)
    };

    private void SetActivityExpanded(bool expand)
    {
        if (activityExpanded == expand) return;
        activityExpanded = expand;
        ApplyActivityExpansionFast();
        if (expand)
        {
            activityRail.HasUnread = false;
            ScrollActivityToEnd();
        }
        if (!loadingSettings) PersistSettings();
    }

    private void UpdateStatusPill(string? overrideText = null, Color? overrideColor = null)
    {
        if (overrideText != null && overrideColor != null)
        {
            statusPill.SetState(overrideText, overrideColor.Value);
            return;
        }
        var p = Theme.Current;
        if (session != null)
        {
            statusPill.SetState(sessionIsTest ? "Testing" : "Armed", sessionIsTest ? p.Info : p.ActiveGreen);
            return;
        }
        if (activeWarning != null)
        {
            statusPill.SetState("Warning", p.Warn);
            return;
        }
        statusPill.SetState("Idle", null);
    }

    private void RestoreFromTray(bool logRestore = false)
    {
        if (IsDisposed) return;
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
        Desktop.SetForegroundWindow(Handle);
        if (logRestore) activity.Record("Window restored.");
    }

    private void OnActivityEntryAdded(string line)
    {
        if (IsDisposed) return;
        if (IsHandleCreated)
        {
            try { BeginInvoke(() => AppendActivityLine(line)); }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            return;
        }
        if (!InvokeRequired) AppendActivityLine(line);
    }

    private void AppendActivityLine(string line, bool scroll = true)
    {
        if (IsDisposed) return;
        if (!activityExpanded) activityRail.HasUnread = true;

        activityLines.Add(line);
        if (activityLines.Count > 200)
            activityLines.RemoveRange(0, activityLines.Count - 160);

        RenderLineToBox(line);
        if (scroll) ScrollActivityToEnd();
    }

    private void RerenderActivityBox()
    {
        if (IsDisposed) return;
        bool wasReadOnly = activityBox.ReadOnly;
        activityBox.ReadOnly = false;
        try
        {
            activityBox.Clear();
            foreach (var line in activityLines)
                RenderLineToBox(line);
        }
        finally
        {
            activityBox.ReadOnly = wasReadOnly;
        }
        ScrollActivityToEnd();
    }

    private void RenderLineToBox(string line)
    {
        var p = Theme.Current;
        bool wasReadOnly = activityBox.ReadOnly;
        activityBox.ReadOnly = false;
        try
        {
            if (activityBox.Lines.Length >= 200)
            {
                int cutIndex = activityBox.GetFirstCharIndexFromLine(40);
                if (cutIndex > 0)
                {
                    activityBox.Select(0, cutIndex);
                    activityBox.SelectedText = "";
                }
            }
            if (activityBox.TextLength > 0)
            {
                activityBox.Select(activityBox.TextLength, 0);
                activityBox.SelectedText = Environment.NewLine;
            }
            activityBox.Select(activityBox.TextLength, 0);

            int bracketOpen = line.IndexOf('[');
            int bracketClose = bracketOpen >= 0 ? line.IndexOf(']', bracketOpen) : -1;
            if (bracketOpen > 0 && bracketClose > bracketOpen)
            {
                string ts = line[..bracketOpen];
                string tag = line[bracketOpen..(bracketClose + 1)];
                string body = line[(bracketClose + 1)..];
                Color tagColor = tag switch
                {
                    "[WARN]" => p.Warn,
                    "[ERROR]" => p.DangerHover,
                    _ => p.Accent
                };
                activityBox.SelectionColor = p.TextMuted;
                activityBox.AppendText(ts);
                activityBox.SelectionColor = tagColor;
                activityBox.AppendText(tag);
                activityBox.SelectionColor = p.TextPrimary;
                activityBox.AppendText(body);
            }
            else
            {
                activityBox.SelectionColor = p.TextPrimary;
                activityBox.AppendText(line);
            }
        }
        finally
        {
            activityBox.ReadOnly = wasReadOnly;
        }
    }

    private void ScrollActivityToEnd()
    {
        if (IsDisposed) return;
        activityBox.SelectionStart = activityBox.TextLength;
        activityBox.ScrollToCaret();
    }

    private void RefreshSounds(string? preferredPath = null)
    {
        updatingSounds = true;
        try
        {
            string? currentSelection = preferredPath ?? (sounds.SelectedItem is SoundTrack track ? (track.FilePath ?? "") : null);
            var tracks = Desktop.DiscoverSounds(string.IsNullOrEmpty(currentSelection) ? null : currentSelection);
            int index = currentSelection == ""
                ? tracks.FindIndex(item => item.FilePath == null)
                : currentSelection != null
                    ? tracks.FindIndex(item => string.Equals(item.FilePath, currentSelection, StringComparison.OrdinalIgnoreCase))
                    : 0;
            sounds.SetItems(tracks, index >= 0 ? index : 0);
        }
        finally
        {
            updatingSounds = false;
        }
    }

    private void PersistSettings()
    {
        string? soundPath = sounds.SelectedItem is SoundTrack track ? (track.FilePath ?? "") : null;
        string? attend = string.IsNullOrWhiteSpace(attendLocationBox.Text) ? null : attendLocationBox.Text.Trim();
        Desktop.SaveSettings(new HannahSettings(soundPath, volumeSlider.Value, attend, activityExpanded, Theme.Mode));
    }

    private void LogVolumeIfChanged()
    {
        if (volumeSlider.Value == lastLoggedVolume) return;
        lastLoggedVolume = volumeSlider.Value;
        activity.Record($"Warning volume set to {lastLoggedVolume}%.");
    }

    private void BrowseAttendLocation()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select AttendON shortcut, browser, or executable",
            Filter = "Shortcuts & Apps (*.lnk;*.url;*.exe)|*.lnk;*.url;*.exe|All files (*.*)|*.*",
            DereferenceLinks = false,
            CheckFileExists = true
        };
        var current = attendLocationBox.Text.Trim();
        if (!string.IsNullOrEmpty(current) && File.Exists(current))
            dialog.InitialDirectory = Path.GetDirectoryName(current);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        SetAttendLocation(dialog.FileName, "custom path");
    }

    private static bool IsWebUrl(string? value) =>
        Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private void UpdateAttendOptionButtons()
    {
        useBrowserBtn.Selected = IsWebUrl(attendLocationBox.Text);
    }

    private void UseMainBrowserOption()
    {
        string current = attendLocationBox.Text.Trim();
        string url = IsWebUrl(current) ? current : AttendOn.DefaultUrl;
        SetAttendLocation(url, "main browser");
        SetStatus("Saved main browser URL. Click Open to sign in on your default browser before arming.");
    }

    private void OpenConfiguredAttendOn()
    {
        string target = attendLocationBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(target))
            target = AttendOn.DefaultUrl;
        try
        {
            new AttendOn(target).Open();
            string msg = IsWebUrl(target)
                ? "Opened attendance portal in your main browser."
                : "Opened configured attendance app.";
            SetStatus(msg);
            activity.Record(msg);
        }
        catch (Exception error)
        {
            string detail = FormatError(error);
            SetStatus(detail, isError: true);
            activity.Record($"Could not open portal: {detail}", ActivityLevel.Warning);
        }
    }

    private void SetAttendLocation(string value, string source)
    {
        string resolved = string.IsNullOrWhiteSpace(value) ? AttendOn.FindDefaultLocation() : value.Trim();
        attendLocationBox.Text = resolved;
        UpdateAttendOptionButtons();
        if (string.Equals(resolved, savedAttendLocation, StringComparison.Ordinal)) return;
        savedAttendLocation = resolved;
        if (!loadingSettings) PersistSettings();
        activity.Record($"AttendON location ({source}): {resolved}");
    }

    private void BrowseWarningSound()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select warning sound track",
            Filter = "Audio files|*.mp3;*.wav;*.flac;*.m4a;*.ogg;*.aac;*.wma;*.opus|All files|*.*",
            CheckFileExists = true
        };
        if (sounds.SelectedItem is SoundTrack current && current.FilePath != null && File.Exists(current.FilePath))
            dialog.InitialDirectory = Path.GetDirectoryName(current.FilePath);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        RefreshSounds(dialog.FileName);
        PersistSettings();
        if (sounds.SelectedItem is SoundTrack chosen)
            activity.Record($"Warning sound set to {chosen.Name}.");
    }

    private void CancelWarning()
    {
        try { activeWarning?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    private async Task TestWarningAsync()
    {
        if (activeWarning != null)
        {
            CancelWarning();
            activity.Record("Warning audio stopped.");
            return;
        }
        string trackName = sounds.SelectedItem is SoundTrack track ? track.Name : "default warning";
        activity.Record($"Warning preview started ({trackName}, {volumeSlider.Value}%).");
        await StartWarningAsync(preview: true);
    }

    private async Task StartWarningAsync(bool preview)
    {
        var previousTask = activeWarningTask;
        CancelWarning();
        string? soundPath = sounds.SelectedItem is SoundTrack selected ? (selected.FilePath ?? "") : null;
        int volume = volumeSlider.Value;
        using var cts = new CancellationTokenSource();
        activeWarning = cts;
        if (!IsDisposed)
        {
            testSound.Text = "Stop warning";
            stopAlarmQuick.Visible = true;
            statusRow.ColumnStyles[1].Width = S(112, DeviceDpi);
            UpdateStatusPill();
        }
        var playTask = PlayQueuedWarningAsync(preview, soundPath, volume, cts, previousTask);
        activeWarningTask = playTask;
        try
        {
            await playTask;
        }
        finally
        {
            if (ReferenceEquals(activeWarning, cts))
            {
                activeWarning = null;
                if (!IsDisposed)
                {
                    testSound.Text = "Test warning";
                    stopAlarmQuick.Visible = false;
                    statusRow.ColumnStyles[1].Width = 0;
                    UpdateStatusPill();
                }
            }
        }
    }

    private async Task PlayQueuedWarningAsync(bool preview, string? soundPath, int volume, CancellationTokenSource cts, Task previousTask)
    {
        try { await previousTask; }
        catch (Exception) { }
        if (cts.IsCancellationRequested) return;
        bool played = await Task.Run(() => Desktop.PlayWarning(soundPath, preview: preview, cancellation: cts.Token, volumePercent: volume));
        if (preview && !played && !cts.IsCancellationRequested && !IsDisposed)
        {
            string label = string.IsNullOrEmpty(soundPath) ? "built-in alert pulse" : Path.GetFileName(soundPath);
            string message = $"Could not play warning sound: {label}. Pick another audio file or click Built-in alert pulse.";
            SetStatus(message, isWarning: true);
            activity.Record(message, ActivityLevel.Warning);
        }
    }

    private void RefreshWindows()
    {
        var sources = Desktop.CaptureSources();
        sourcePicker.SetSources(sources);
        if (sources.Count == 0)
            SetStatus("No Zoom meeting or VLC window found. Open it, then click Refresh.", isWarning: true);
        UpdateActions();
    }

    private void UpdateActions()
    {
        bool active = session != null;
        arm.Text = active && !sessionIsTest ? "Armed" : "Arm Hannah";
        test.Text = active && sessionIsTest ? "Testing..." : "Test / Niva";
        arm.Enabled = !active && sourcePicker.SelectedWindow is { IsReplay: false };
        rounds.Enabled = !active;
        refresh.Enabled = !active;
        test.Enabled = !active;
        UpdateStatusPill();
    }

    private async Task RunAsync(bool testMode)
    {
        var selected = sourcePicker.SelectedWindow;
        var window = testMode
            ? Desktop.SourceWindows().Where(item => item.IsReplay)
                .OrderByDescending(item => item.Handle == selected?.Handle).FirstOrDefault()
            : selected is { IsReplay: false } ? selected : null;
        if (window == null)
        {
            SetStatus(testMode
                ? "Open a recording in VLC first, then press Test / Niva."
                : "Select a Zoom window or display showing the lecture before arming.", isWarning: true);
            return;
        }
        if (string.IsNullOrWhiteSpace(attendLocationBox.Text))
        {
            SetStatus("Enter or browse to your attendance shortcut/URL (or click Auto) first.", isError: true);
            return;
        }

        using var source = new CancellationTokenSource();
        session = source;
        sessionIsTest = testMode;
        UpdateActions();
        sourcePicker.Enabled = false;
        attendLocationBox.Enabled = false;
        useBrowserBtn.Enabled = false;
        openAttendBtn.Enabled = false;
        browseAttendOn.Enabled = false;
        autoAttendOn.Enabled = false;
        stop.Enabled = true;
        runStage = "Starting attendance";
        SetStatus(testMode ? "Starting VLC replay test..." : "Starting monitor...");
        activity.Record(testMode ? $"Started Test / Niva · {window}" : $"Armed · {window}");
        string lastLoggedStatus = "";
        var progress = new Progress<string>(message =>
        {
            if (IsDisposed || session != source || source.IsCancellationRequested) return;
            runStage = message;
            if (message.StartsWith("Attendance panel found", StringComparison.Ordinal))
                CancelWarning();
            SetStatus(message);
            if (message != lastLoggedStatus)
            {
                lastLoggedStatus = message;
                activity.Record(message);
            }
        });
        var attend = new AttendOn(attendLocationBox.Text.Trim());
        var warning = new Progress<string>(message =>
        {
            if (!IsDisposed && session == source && !source.IsCancellationRequested)
                Warn(message, attend, logEntry: false);
        });
        try
        {
            int target = rounds.Value;
            var counts = new Progress<int>(count =>
            {
                if (IsDisposed || session != source) return;
                roundsLabel.Text = target == 0 ? $"Confirmed rounds: {count}" : $"Confirmed rounds: {count} / {target}";
            });
            if (!testMode) ((IProgress<int>)counts).Report(0);
            var run = new AttendanceRun(window, progress, warning, target, counts);
            await Task.Run(() => run.RunAsync(attend, source.Token, testMode));
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested)
        {
            if (!IsDisposed && runStage != "UI error")
                SetStatus(window.IsReplay ? "Replay stopped." : "Hannah stopped. Check your browser if a submission was in progress.");
            activity.Record("Session stopped by user.");
        }
        catch (Exception error)
        {
            string detail = FormatError(error);
            SaveFailure(runStage, error);
            activity.Record($"Failed at '{runStage}': {detail}", ActivityLevel.Error);
            if (!IsDisposed) Warn(detail, attend, logEntry: false, isError: true);
        }
        finally
        {
            session = null;
            sessionIsTest = false;
            if (!IsDisposed)
            {
                UpdateActions();
                roundsLabel.Text = "Attendance rounds";
                sourcePicker.Enabled = true;
                attendLocationBox.Enabled = true;
                useBrowserBtn.Enabled = true;
                openAttendBtn.Enabled = true;
                browseAttendOn.Enabled = true;
                autoAttendOn.Enabled = true;
                stop.Enabled = false;
            }
        }
    }

    internal void HandleUiFailure(Exception error)
    {
        string detail = FormatError(error);
        SaveFailure(runStage, error);
        activity.Record($"Windows UI error at '{runStage}': {detail}", ActivityLevel.Error);
        runStage = "UI error";
        session?.Cancel();
        if (!IsDisposed) Warn("Hannah stopped on a Windows UI error. Please continue manually; details saved in logs.", logEntry: false, isError: true);
    }

    internal static string FormatError(Exception error)
    {
        if (error is FileNotFoundException fnf)
        {
            string target = string.IsNullOrWhiteSpace(fnf.FileName) ? "the configured target file" : Path.GetFileName(fnf.FileName);
            return $"Could not open {target}. Click Browse... or Auto to point Hannah to a valid shortcut/browser.";
        }
        if (error is UnauthorizedAccessException)
            return "Windows blocked access to the target window or app. Make sure it runs at the same user permission level.";
        if (error is System.ComponentModel.Win32Exception w32 && !string.IsNullOrWhiteSpace(w32.Message))
            return $"Windows launch error: {w32.Message.Trim()} (check your app location or click Auto).";
        if (error is COMException com && string.IsNullOrWhiteSpace(error.Message))
            return $"Windows UI Automation busy or page reloaded mid-step (0x{com.HResult:X8}). Try again once the page finishes loading.";
        if (!string.IsNullOrWhiteSpace(error.Message)) return error.Message.Trim();
        if (!string.IsNullOrWhiteSpace(error.InnerException?.Message)) return error.InnerException!.Message.Trim();
        return error.GetType().Name;
    }

    private void SetStatus(string message, bool isError = false, bool isWarning = false)
    {
        if (IsDisposed) return;
        statusIsError = isError;
        statusIsWarning = !isError && isWarning;
        status.Text = message;
        var p = Theme.Current;
        status.ForeColor = statusIsError ? p.DangerHover : statusIsWarning ? p.Warn : p.TextPrimary;
    }

    private void Warn(string message, AttendOn? attend = null, bool logEntry = true, bool isError = false)
    {
        string safe = string.IsNullOrWhiteSpace(message) ? "Hannah needs your attention. Check your browser window." : message.Trim();
        SetStatus(safe, isError: isError, isWarning: !isError);
        if (logEntry) activity.Record(safe, isError ? ActivityLevel.Error : ActivityLevel.Warning);
        string tip = safe.Length > 250 ? safe[..247] + "..." : safe;
        try { tray.ShowBalloonTip(10000, "Hannah needs your help", tip, isError ? ToolTipIcon.Error : ToolTipIcon.Warning); }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        _ = StartWarningAsync(preview: false);
        attend?.BringForward();
    }

    private static HttpClient CreateUpdateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"Hannah/{AppVersion.Major}.{AppVersion.Minor}.{AppVersion.Build}");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            using var response = await UpdateHttp.GetAsync(LatestReleaseApiUrl).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return;

            await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(stream).ConfigureAwait(false);
            var rootEl = doc.RootElement;
            if (rootEl.TryGetProperty("draft", out var draftEl) && draftEl.ValueKind == JsonValueKind.True) return;
            if (rootEl.TryGetProperty("prerelease", out var preEl) && preEl.ValueKind == JsonValueKind.True) return;

            string? tag = rootEl.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString()?.Trim() : null;
            string? htmlUrl = rootEl.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString()?.Trim() : null;
            if (string.IsNullOrWhiteSpace(tag) || !TryParseReleaseTag(tag, out var remoteVersion) || remoteVersion <= AppVersion)
                return;

            string safeUrl = !string.IsNullOrWhiteSpace(htmlUrl) &&
                             htmlUrl.StartsWith(RepoUrl, StringComparison.OrdinalIgnoreCase)
                ? htmlUrl
                : $"{RepoUrl}/releases/latest";

            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(() =>
            {
                if (IsDisposed) return;
                latestReleaseUrl = safeUrl;
                string displayTag = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag : "v" + tag;
                updateBtn.Text = $"Update {displayTag}";
                updateBtn.Visible = true;
                if (footerBar.ColumnStyles.Count >= 4)
                    footerBar.ColumnStyles[2].Width = S(128, DeviceDpi);
                activity.Record($"Update available on GitHub Releases: {displayTag}");
            });
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Offline or no published release yet — ignore quietly without interrupting startup.
        }
    }

    internal static bool TryParseReleaseTag(string tag, out Version version)
    {
        version = new Version(0, 0, 0);
        string cleaned = tag.Trim().TrimStart('v', 'V');
        int dash = cleaned.IndexOf('-');
        if (dash > 0) cleaned = cleaned[..dash];
        if (!Version.TryParse(cleaned, out var parsed)) return false;
        version = new Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build));
        return true;
    }

    private static void OpenExternalUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) return;
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException) { }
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

    internal static string? LoadSavedSoundPath(string? settingsPath = null) => LoadSettings(settingsPath).WarningSound;

    internal static void SaveSoundPath(string? soundPath, string? settingsPath = null)
    {
        var current = LoadSettings(settingsPath);
        SaveSettings(current with { WarningSound = soundPath ?? "" }, settingsPath);
    }

    internal static double VolumeGain(int volumePercent)
    {
        int clamped = Math.Clamp(volumePercent, 0, 100);
        return clamped == 0 ? 0.0 : Math.Pow(clamped / 100.0, 1.5);
    }

    internal static void ScalePcm16(byte[] pcm, int length, double gain) =>
        ScalePcm16(pcm.AsSpan(0, length), gain);

    private static void ScalePcm16(Span<byte> pcm, double gain)
    {
        if (gain >= 0.999) return;
        int sampleEnd = pcm.Length - (pcm.Length & 1);
        for (int i = 0; i < sampleEnd; i += 2)
        {
            short sample = BinaryPrimitives.ReadInt16LittleEndian(pcm.Slice(i, 2));
            int scaled = (int)Math.Round(sample * gain);
            short clamped = (short)Math.Clamp(scaled, short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.Slice(i, 2), clamped);
        }
    }

    internal static List<SoundTrack> DiscoverSounds(string? selectedPath = null)
    {
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAdd(string? file)
        {
            if (string.IsNullOrWhiteSpace(file) || !File.Exists(file)) return;
            string ext = Path.GetExtension(file);
            if (!SupportedAudioExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase)) return;
            if (seen.Add(file)) found.Add(file);
        }

        string defaultSiren = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Nuclear Alarm Siren.mp3");
        TryAdd(defaultSiren);
        TryAdd(selectedPath);

        var extra = new List<string>();
        var enumOptions = new EnumerationOptions { IgnoreInaccessible = true, RecurseSubdirectories = true, MaxRecursionDepth = 1 };
        foreach (var folder in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) is { Length: > 0 } profile ? Path.Combine(profile, "Downloads") : "",
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)
        })
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) continue;
            try
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*.*", enumOptions))
                {
                    string ext = Path.GetExtension(file);
                    if (SupportedAudioExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase) && seen.Add(file))
                        extra.Add(file);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        extra.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(Path.GetFileName(a), Path.GetFileName(b)));
        found.AddRange(extra);

        var tracks = found.Select(file => new SoundTrack(Path.GetFileName(file), file)).ToList();
        tracks.Add(new SoundTrack("Built-in alert pulse", null));
        return tracks;
    }

    internal static bool PlayWarning(string? soundPath = null, bool preview = false, CancellationToken cancellation = default, int? volumePercent = null)
    {
        var settings = LoadSettings();
        int volume = Math.Clamp(volumePercent ?? settings.WarningVolume, 0, 100);
        if (volume == 0) return true;
        double gain = VolumeGain(volume);

        if (soundPath == "")
        {
            PlayFallbackWarning(gain, cancellation);
            return true;
        }
        string? file = soundPath ?? settings.WarningSound;
        if (file == "")
        {
            PlayFallbackWarning(gain, cancellation);
            return true;
        }
        file ??= Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Nuclear Alarm Siren.mp3");
        try
        {
            if (File.Exists(file))
            {
                if (PlayMediaFoundation(file, preview, gain, cancellation)) return true;
                if (Path.GetExtension(file).Equals(".wav", StringComparison.OrdinalIgnoreCase) &&
                    PlayWavFile(file, preview, gain, cancellation))
                    return true;
                if (PlaySiren(file, preview, gain, cancellation)) return true;
            }
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or System.ComponentModel.Win32Exception or COMException)
        {
            // The preview reports the unavailable source. The live warning retains its fallback.
        }
        if (!preview) PlayFallbackWarning(gain, cancellation);
        return false;
    }

    private static bool PlayMediaFoundation(string file, bool preview, double gain, CancellationToken cancellation)
    {
        if (cancellation.IsCancellationRequested) return true;
        try
        {
            using var player = new Windows.Media.Playback.MediaPlayer();
            using var source = Windows.Media.Core.MediaSource.CreateFromUri(new Uri(Path.GetFullPath(file)));
            using var opened = new ManualResetEventSlim(false);
            using var ended = new ManualResetEventSlim(false);
            using var failed = new ManualResetEventSlim(false);

            Windows.Foundation.TypedEventHandler<Windows.Media.Playback.MediaPlayer, object> onOpened = (_, _) => opened.Set();
            Windows.Foundation.TypedEventHandler<Windows.Media.Playback.MediaPlayer, object> onEnded = (_, _) => ended.Set();
            Windows.Foundation.TypedEventHandler<Windows.Media.Playback.MediaPlayer, Windows.Media.Playback.MediaPlayerFailedEventArgs> onFailed = (_, _) => failed.Set();

            player.AutoPlay = false;
            player.Volume = Math.Clamp(gain, 0.0, 1.0);
            player.MediaOpened += onOpened;
            player.MediaEnded += onEnded;
            player.MediaFailed += onFailed;
            try
            {
                player.Source = source;
                int openResult = WaitHandle.WaitAny([opened.WaitHandle, failed.WaitHandle, cancellation.WaitHandle], TimeSpan.FromSeconds(4));
                if (openResult == 2) return true;
                if (openResult != 0) return false;

                player.Play();
                int playResult = WaitHandle.WaitAny([ended.WaitHandle, failed.WaitHandle, cancellation.WaitHandle],
                    preview ? TimeSpan.FromSeconds(180) : TimeSpan.FromSeconds(12));
                return playResult != 1;
            }
            finally
            {
                player.MediaOpened -= onOpened;
                player.MediaEnded -= onEnded;
                player.MediaFailed -= onFailed;
                try { player.Pause(); player.Source = null; }
                catch (Exception error) when (error is InvalidOperationException or COMException) { }
            }
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or ArgumentException or UriFormatException or NotSupportedException)
        {
            return false;
        }
    }

    private static bool PlayWavFile(string file, bool preview, double gain, CancellationToken cancellation)
    {
        if (cancellation.IsCancellationRequested) return true;
        byte[] bytes = File.ReadAllBytes(file);
        if (TryFindPcm16DataChunk(bytes, out int offset, out int size))
            ScalePcm16(bytes.AsSpan(offset, size), gain);

        using var stream = new MemoryStream(bytes, writable: false);
        using var player = new System.Media.SoundPlayer(stream);
        player.Load();
        if (cancellation.IsCancellationRequested) return true;
        player.Play();
        try { cancellation.WaitHandle.WaitOne(preview ? TimeSpan.FromSeconds(30) : TimeSpan.FromSeconds(12)); }
        finally { player.Stop(); }
        return true;
    }

    private static bool TryFindPcm16DataChunk(byte[] wav, out int dataOffset, out int dataSize)
    {
        dataOffset = 0;
        dataSize = 0;
        if (wav.Length < 44 || !wav.AsSpan(0, 4).SequenceEqual("RIFF"u8) || !wav.AsSpan(8, 4).SequenceEqual("WAVE"u8))
            return false;

        bool isPcm16 = false;
        int pos = 12;
        while (pos + 8 <= wav.Length)
        {
            var chunkId = wav.AsSpan(pos, 4);
            int chunkSize = BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(pos + 4, 4));
            if (chunkSize < 0 || pos + 8L + chunkSize > wav.Length) break;
            if (chunkId.SequenceEqual("fmt "u8) && chunkSize >= 16)
            {
                short format = BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(pos + 8, 2));
                short bits = BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(pos + 22, 2));
                isPcm16 = format == 1 && bits == 16;
            }
            else if (chunkId.SequenceEqual("data"u8))
            {
                dataOffset = pos + 8;
                dataSize = chunkSize;
                return isPcm16;
            }
            pos += 8 + chunkSize + (chunkSize & 1);
        }
        return false;
    }

    private static bool PlaySiren(string file, bool preview, double gain, CancellationToken cancellation)
    {
        const int rate = 44100;
        const short channels = 2;
        const short frameBytes = channels * sizeof(short);
        var start = new ProcessStartInfo("ffmpeg.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true
        };
        foreach (string argument in new[] { "-nostdin", "-loglevel", "quiet", "-i", file, "-vn" })
            start.ArgumentList.Add(argument);
        if (!preview)
        {
            start.ArgumentList.Add("-t");
            start.ArgumentList.Add("12");
        }
        foreach (string argument in new[] { "-ac", "2", "-ar", "44100", "-f", "s16le", "pipe:1" })
            start.ArgumentList.Add(argument);

        using var decoder = Process.Start(start);
        if (decoder == null) return false;
        using var pcm = new MemoryStream();
        try
        {
            decoder.StandardOutput.BaseStream.CopyToAsync(pcm, cancellation).GetAwaiter().GetResult();
            decoder.WaitForExitAsync(cancellation).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            try { if (!decoder.HasExited) decoder.Kill(); }
            catch (InvalidOperationException) { }
            return true;
        }
        if (decoder.ExitCode != 0 || pcm.Length == 0) return false;

        byte[] pcmBytes = pcm.ToArray();
        ScalePcm16(pcmBytes, pcmBytes.Length, gain);

        using var wav = new MemoryStream();
        using var header = new BinaryWriter(wav, System.Text.Encoding.ASCII, leaveOpen: true);
        int bytes = pcmBytes.Length;
        header.Write("RIFF"u8); header.Write(36 + bytes); header.Write("WAVEfmt "u8);
        header.Write(16); header.Write((short)1); header.Write(channels); header.Write(rate);
        header.Write(rate * frameBytes); header.Write(frameBytes); header.Write((short)16);
        header.Write("data"u8); header.Write(bytes);
        wav.Write(pcmBytes, 0, bytes);
        wav.Position = 0;

        using var player = new System.Media.SoundPlayer(wav);
        player.Load();
        if (cancellation.IsCancellationRequested) return true;
        player.Play();
        try { cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(bytes / (double)(rate * frameBytes))); }
        finally { player.Stop(); }
        return true;
    }

    private static void PlayFallbackWarning(double gain, CancellationToken cancellation)
    {
        if (cancellation.IsCancellationRequested || gain <= 0) return;
        const int rate = 22050;
        const int samples = rate * 2;
        using var buffer = new MemoryStream();
        using var wave = new BinaryWriter(buffer, System.Text.Encoding.ASCII, leaveOpen: true);
        wave.Write("RIFF"u8); wave.Write(36 + samples * 2); wave.Write("WAVEfmt "u8);
        wave.Write(16); wave.Write((short)1); wave.Write((short)1); wave.Write(rate);
        wave.Write(rate * 2); wave.Write((short)2); wave.Write((short)16);
        wave.Write("data"u8); wave.Write(samples * 2);
        for (int i = 0; i < samples; i++)
        {
            double t = i / (double)rate % 1;
            double volume = Math.Min(1, t * 80) * Math.Exp(-4 * t);
            double tone = Math.Sin(2 * Math.PI * 82 * t) + .55 * Math.Sin(2 * Math.PI * 164 * t) +
                .3 * Math.Sin(2 * Math.PI * 330 * t);
            int sample = (int)Math.Round(16000 * gain * volume * tone);
            wave.Write((short)Math.Clamp(sample, short.MinValue, short.MaxValue));
        }
        buffer.Position = 0;
        try
        {
            using var player = new System.Media.SoundPlayer(buffer);
            player.Load();
            if (cancellation.IsCancellationRequested) return;
            player.Play();
            try { cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(2)); }
            finally { player.Stop(); }
        }
        catch (InvalidOperationException)
        {
            if (!cancellation.IsCancellationRequested)
                System.Media.SystemSounds.Exclamation.Play();
        }
    }
}
