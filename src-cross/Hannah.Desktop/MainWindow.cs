using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Hannah.Desktop;

internal sealed class MainWindow : Window
{
    private readonly ActivityLogStore log = new();
    private readonly List<string> logLines = [];

    private ThemeMode currentTheme = ThemeMode.Dark;
    private bool loadingSettings;
    private bool activityExpanded;
    private string latestReleaseUrl = $"{ReleaseChecker.RepoUrl}/releases/latest";
    private CancellationTokenSource? watchCts;
    private CancellationTokenSource? warnCts;

    private readonly Border rootBorder = new();
    private readonly Border headerLogoTile = new() { Width = 38, Height = 38, CornerRadius = new CornerRadius(9) };
    private readonly TextBlock titleText = new() { Text = "Hannah", FontSize = 22, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button darkBtn = new() { Content = "◐", Width = 34, Height = 28, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Button lightBtn = new() { Content = "☀", Width = 34, Height = 28, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Button forestBtn = new() { Content = "🌿", Width = 34, Height = 28, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly Border statusPill = new() { CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 5), BorderThickness = new Thickness(1) };
    private readonly TextBlock statusPillText = new() { Text = "Idle", FontSize = 12, FontWeight = FontWeight.SemiBold };

    private readonly Border sourceCard = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(14, 12) };
    private readonly ComboBox sourceBox = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button armBtn = new() { Content = "Arm Hannah", Height = 36, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button stopBtn = new() { Content = "Stop", Height = 36, IsEnabled = false, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button refreshBtn = new() { Content = "Refresh", Height = 36, HorizontalAlignment = HorizontalAlignment.Stretch };

    private readonly Border portalCard = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(14, 12) };
    private readonly TextBox portalBox = new() { Watermark = "Paste portal shortcut path or URL, or click Main browser...", VerticalAlignment = VerticalAlignment.Center };
    private readonly Button useMainBrowserBtn = new() { Content = "Main browser", Height = 26, Padding = new Thickness(10, 0), FontSize = 11.5, FontWeight = FontWeight.SemiBold };
    private readonly Button openPortalBtn = new() { Content = "Open", Height = 26, Padding = new Thickness(10, 0), FontSize = 11.5, FontWeight = FontWeight.SemiBold };
    private readonly Button browsePortalBtn = new() { Content = "Browse...", Height = 34, Width = 86 };
    private readonly Button autoPortalBtn = new() { Content = "Auto", Height = 34, Width = 64 };

    private readonly Border soundCard = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(14, 12) };
    private readonly ComboBox soundBox = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button browseSoundBtn = new() { Content = "Browse...", Height = 34, Width = 86 };
    private readonly Slider volumeSlider = new() { Minimum = 0, Maximum = 100, Value = 100, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock volumeLabel = new() { Text = "100%", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };

    private readonly Border testCard = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10) };
    private readonly Button testProbeBtn = new() { Content = "Test / Screen Probe", Height = 36, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button testWarnBtn = new() { Content = "Test warning", Height = 36, HorizontalAlignment = HorizontalAlignment.Stretch };

    private readonly Border statusCard = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(14, 10) };
    private readonly TextBlock statusText = new() { Text = "Select a display or media source, then click Arm Hannah.", TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

    private readonly TextBlock versionText = new() { Text = ReleaseChecker.CurrentVersionLabel, FontSize = 12, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button updateBtn = new() { Content = "Update", Height = 28, Padding = new Thickness(10, 0), IsVisible = false, FontWeight = FontWeight.SemiBold, FontSize = 12 };
    private readonly Button starBtn = new() { Content = "★ Star on GitHub", Height = 28, Padding = new Thickness(12, 0), FontWeight = FontWeight.SemiBold, FontSize = 12 };

    private readonly Grid mainGrid = new();
    private readonly Border logColumnCard = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(12) };
    private readonly TextBox logBox = new() { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new Thickness(0), FontFamily = new FontFamily("monospace"), FontSize = 11.5 };
    private readonly Button toggleLogBtn = new() { Content = "Log >>", Height = 28, Padding = new Thickness(10, 0), FontSize = 12 };
    private readonly Button clearLogBtn = new() { Content = "Clear", Height = 28, Padding = new Thickness(10, 0), FontSize = 12 };

    private readonly List<TextBlock> sectionLabels = [];

    public MainWindow()
    {
        Title = "Hannah";
        Width = 620;
        Height = 670;
        CanResize = false;

        BuildLayout();
        WireEvents();
        LoadInitialState();
    }

    private void BuildLayout()
    {
        // Minimal crisp geometric emblem inside headerLogoTile matching download.svg silhouette
        var logoRing = new Border
        {
            Margin = new Thickness(5),
            CornerRadius = new CornerRadius(18),
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(2.2),
            Child = new TextBlock
            {
                Text = "▲",
                Foreground = Brushes.White,
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        headerLogoTile.Background = Brushes.Black;
        headerLogoTile.Child = logoRing;

        ToolTip.SetTip(darkBtn, "Dark mode");
        ToolTip.SetTip(lightBtn, "Light mode");
        ToolTip.SetTip(forestBtn, "Forest theme");
        ToolTip.SetTip(starBtn, "Support Hannah on GitHub");
        ToolTip.SetTip(updateBtn, "Open latest GitHub Release download page");

        statusPill.Child = statusPillText;

        var themeStrip = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        themeStrip.Children.Add(darkBtn);
        themeStrip.Children.Add(lightBtn);
        themeStrip.Children.Add(forestBtn);

        var headerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto,Auto"), Margin = new Thickness(0, 0, 0, 10) };
        Grid.SetColumn(headerLogoTile, 0);
        Grid.SetColumn(titleText, 1); titleText.Margin = new Thickness(10, 0, 0, 0);
        Grid.SetColumn(themeStrip, 2); themeStrip.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(statusPill, 3); statusPill.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(toggleLogBtn, 4);
        headerGrid.Children.AddRange([headerLogoTile, titleText, themeStrip, statusPill, toggleLogBtn]);

        // Capture source card
        var srcBtns = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,*,*"), Margin = new Thickness(0, 8, 0, 0) };
        Grid.SetColumn(armBtn, 0); armBtn.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(stopBtn, 1); stopBtn.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(refreshBtn, 2);
        srcBtns.Children.AddRange([armBtn, stopBtn, refreshBtn]);
        var srcLbl = SectionLabel("Capture source");
        sourceCard.Child = new StackPanel { Spacing = 6, Children = { srcLbl, sourceBox, srcBtns } };

        // Portal location card
        var portalHdr = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        var portalLbl = SectionLabel("Portal location");
        Grid.SetColumn(portalLbl, 0);
        Grid.SetColumn(useMainBrowserBtn, 1); useMainBrowserBtn.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(openPortalBtn, 2);
        portalHdr.Children.AddRange([portalLbl, useMainBrowserBtn, openPortalBtn]);

        var portalRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        Grid.SetColumn(portalBox, 0); portalBox.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(browsePortalBtn, 1); browsePortalBtn.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(autoPortalBtn, 2);
        portalRow.Children.AddRange([portalBox, browsePortalBtn, autoPortalBtn]);
        portalCard.Child = new StackPanel { Spacing = 6, Children = { portalHdr, portalRow } };

        // Warning sound card
        var soundRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(soundBox, 0); soundBox.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(browseSoundBtn, 1);
        soundRow.Children.AddRange([soundBox, browseSoundBtn]);

        var volRow = new Grid { ColumnDefinitions = new ColumnDefinitions("56,*,46") };
        var volCap = SectionLabel("Volume"); volCap.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(volCap, 0);
        Grid.SetColumn(volumeSlider, 1); volumeSlider.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(volumeLabel, 2);
        volRow.Children.AddRange([volCap, volumeSlider, volumeLabel]);
        var soundLbl = SectionLabel("Warning sound");
        soundCard.Child = new StackPanel { Spacing = 8, Children = { soundLbl, soundRow, volRow } };

        // Side-by-side Test card
        var testRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        Grid.SetColumn(testProbeBtn, 0); testProbeBtn.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(testWarnBtn, 1);
        testRow.Children.AddRange([testProbeBtn, testWarnBtn]);
        var testLbl = SectionLabel("Test");
        testCard.Child = new StackPanel { Spacing = 6, Children = { testLbl, testRow } };

        statusCard.MinHeight = 48;
        statusCard.Child = statusText;

        // Footer edge bar (Version + GitHub Release Update button + Star on GitHub)
        var footerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), Margin = new Thickness(0, 4, 0, 0) };
        Grid.SetColumn(versionText, 0);
        Grid.SetColumn(updateBtn, 2); updateBtn.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(starBtn, 3);
        footerGrid.Children.AddRange([versionText, updateBtn, starBtn]);

        var leftCol = new StackPanel
        {
            Spacing = 10,
            Children = { headerGrid, sourceCard, portalCard, soundCard, testCard, statusCard, footerGrid }
        };

        // Activity log drawer column
        var logHdr = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        var logTitle = new TextBlock { Text = "Activity log", FontWeight = FontWeight.Bold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(logTitle, 0);
        Grid.SetColumn(clearLogBtn, 1);
        logHdr.Children.AddRange([logTitle, clearLogBtn]);
        var logDock = new DockPanel();
        DockPanel.SetDock(logHdr, Dock.Top);
        logDock.Children.Add(logHdr);
        logDock.Children.Add(logBox);
        logColumnCard.Child = logDock;
        logColumnCard.IsVisible = false;
        logColumnCard.Margin = new Thickness(12, 0, 0, 0);

        mainGrid.ColumnDefinitions = new ColumnDefinitions("*,Auto");
        Grid.SetColumn(leftCol, 0);
        Grid.SetColumn(logColumnCard, 1);
        mainGrid.Children.AddRange([leftCol, logColumnCard]);

        rootBorder.Padding = new Thickness(16);
        rootBorder.Child = mainGrid;
        Content = rootBorder;
    }

    private TextBlock SectionLabel(string text)
    {
        var lbl = new TextBlock { Text = text, FontSize = 12, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center };
        sectionLabels.Add(lbl);
        return lbl;
    }

    private void WireEvents()
    {
        darkBtn.Click += (_, _) => SetTheme(ThemeMode.Dark, persist: true, logChange: true);
        lightBtn.Click += (_, _) => SetTheme(ThemeMode.Light, persist: true, logChange: true);
        forestBtn.Click += (_, _) => SetTheme(ThemeMode.Leaf, persist: true, logChange: true);
        starBtn.Click += (_, _) => PlatformBackend.OpenUrl(ReleaseChecker.RepoUrl);
        updateBtn.Click += (_, _) => PlatformBackend.OpenUrl(latestReleaseUrl);

        refreshBtn.Click += (_, _) => { RefreshSources(); RefreshSounds(); SetStatus("Capture sources and sound tracks refreshed."); };
        autoPortalBtn.Click += (_, _) =>
        {
            portalBox.Text = PlatformBackend.DefaultPortalHint();
            PersistSettings();
        };
        useMainBrowserBtn.Click += (_, _) =>
        {
            string url = Uri.TryCreate(portalBox.Text?.Trim(), UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http")
                ? u.AbsoluteUri
                : PlatformBackend.DefaultPortalHint();
            portalBox.Text = url;
            PersistSettings();
            log.Record($"Portal saved as main browser URL: {url}");
            SetStatus("Saved main browser URL. Click Open to sign in on your default browser before arming.");
        };
        openPortalBtn.Click += (_, _) =>
        {
            string url = string.IsNullOrWhiteSpace(portalBox.Text) ? PlatformBackend.DefaultPortalHint() : portalBox.Text!.Trim();
            PlatformBackend.OpenUrl(url);
            SetStatus("Opened portal location in your main browser.");
        };
        browsePortalBtn.Click += async (_, _) => await BrowseFileAsync("Select portal shortcut or browser", false);
        browseSoundBtn.Click += async (_, _) => await BrowseFileAsync("Select warning audio track", true);

        volumeSlider.PropertyChanged += (_, e) =>
        {
            if (e.Property != Slider.ValueProperty) return;
            int val = (int)Math.Round(volumeSlider.Value);
            volumeLabel.Text = $"{val}%";
            if (!loadingSettings) PersistSettings();
        };

        toggleLogBtn.Click += (_, _) => SetActivityExpanded(!activityExpanded);
        clearLogBtn.Click += (_, _) =>
        {
            log.Clear();
            logLines.Clear();
            logBox.Text = "";
            SetStatus("Activity log cleared.");
        };

        armBtn.Click += async (_, _) => await StartMonitoringAsync();
        stopBtn.Click += (_, _) => StopMonitoring();
        testProbeBtn.Click += async (_, _) => await RunScreenProbeAsync();
        testWarnBtn.Click += async (_, _) => await ToggleTestWarningAsync();

        log.EntryAdded += entry => Dispatcher.UIThread.Post(() => AppendLogLine(entry));
        Opened += (_, _) => _ = CheckGitHubUpdateAsync();
        Closed += (_, _) => { watchCts?.Cancel(); warnCts?.Cancel(); };
    }

    private void LoadInitialState()
    {
        bool firstRun = !File.Exists(DesktopConfig.DefaultSettingsPath);
        loadingSettings = true;
        try
        {
            var settings = DesktopConfig.LoadSettings();
            currentTheme = settings.Theme;
            volumeSlider.Value = settings.WarningVolume;
            volumeLabel.Text = $"{settings.WarningVolume}%";
            portalBox.Text = !string.IsNullOrWhiteSpace(settings.PortalLocation)
                ? settings.PortalLocation
                : PlatformBackend.DefaultPortalHint();
            activityExpanded = settings.ActivityLogExpanded;
            foreach (var entry in log.LoadRecent(60)) logLines.Add(entry);
            logBox.Text = string.Join(Environment.NewLine, logLines);
            RefreshSources();
            RefreshSounds(settings.WarningSound);
        }
        finally
        {
            loadingSettings = false;
        }
        ApplyTheme();
        SetActivityExpanded(activityExpanded, persist: false);
        log.Record("Hannah started.");
        if (firstRun)
        {
            PersistSettings();
            SetStatus("Welcome! Pick your lecture window or display, confirm portal URL, then click Arm Hannah.");
        }
    }

    internal void SetTheme(ThemeMode mode, bool persist, bool logChange)
    {
        currentTheme = mode;
        ApplyTheme();
        if (persist && !loadingSettings) PersistSettings();
        if (logChange) log.Record($"Theme switched to {(mode == ThemeMode.Leaf ? "Forest" : mode.ToString())}.");
    }

    private void ApplyTheme()
    {
        var p = Themes.Get(currentTheme);
        if (Application.Current is { } app)
            app.RequestedThemeVariant = currentTheme == ThemeMode.Light ? ThemeVariant.Light : ThemeVariant.Dark;

        var canvasBrush = Brush.Parse(p.CanvasHex);
        var cardBrush = Brush.Parse(p.CardHex);
        var cardBorder = Brush.Parse(p.CardBorderHex);
        var inputBrush = Brush.Parse(p.InputHex);
        var inputBorder = Brush.Parse(p.InputBorderHex);
        var terminalBrush = Brush.Parse(p.TerminalHex);
        var primaryBrush = Brush.Parse(p.PrimaryHex);
        var primaryInk = Brush.Parse(p.PrimaryInkHex);
        var secondaryBrush = Brush.Parse(p.SecondaryHex);
        var secondaryBorder = Brush.Parse(p.SecondaryBorderHex);
        var textBrush = Brush.Parse(p.TextPrimaryHex);
        var mutedBrush = Brush.Parse(p.TextMutedHex);
        var dangerBrush = Brush.Parse(p.DangerHex);
        var accentBrush = Brush.Parse(p.AccentHex);

        rootBorder.Background = canvasBrush;
        titleText.Foreground = textBrush;
        versionText.Foreground = mutedBrush;
        volumeLabel.Foreground = accentBrush;

        foreach (var card in new[] { sourceCard, portalCard, soundCard, testCard })
        {
            card.Background = cardBrush;
            card.BorderBrush = cardBorder;
        }
        statusCard.Background = terminalBrush;
        statusCard.BorderBrush = cardBorder;
        statusText.Foreground = textBrush;
        logColumnCard.Background = terminalBrush;
        logColumnCard.BorderBrush = cardBorder;
        logBox.Background = terminalBrush;
        logBox.Foreground = textBrush;

        portalBox.Background = inputBrush;
        portalBox.Foreground = textBrush;
        portalBox.BorderBrush = inputBorder;

        foreach (var lbl in sectionLabels) lbl.Foreground = mutedBrush;

        armBtn.Background = primaryBrush;
        armBtn.Foreground = primaryInk;
        updateBtn.Background = primaryBrush;
        updateBtn.Foreground = primaryInk;
        stopBtn.Background = dangerBrush;
        stopBtn.Foreground = Brushes.White;

        foreach (var btn in new[] { refreshBtn, useMainBrowserBtn, openPortalBtn, browsePortalBtn, autoPortalBtn, browseSoundBtn, testProbeBtn, testWarnBtn, starBtn, toggleLogBtn, clearLogBtn })
        {
            btn.Background = secondaryBrush;
            btn.Foreground = textBrush;
            btn.BorderBrush = secondaryBorder;
            btn.BorderThickness = new Thickness(1);
        }

        foreach (var (btn, mode) in new[] { (darkBtn, ThemeMode.Dark), (lightBtn, ThemeMode.Light), (forestBtn, ThemeMode.Leaf) })
        {
            bool active = currentTheme == mode;
            btn.Background = active ? primaryBrush : cardBrush;
            btn.Foreground = active ? primaryInk : mutedBrush;
            btn.BorderBrush = active ? primaryBrush : cardBorder;
            btn.BorderThickness = new Thickness(1);
        }

        statusPill.Background = cardBrush;
        statusPill.BorderBrush = cardBorder;
        statusPillText.Foreground = mutedBrush;
    }

    private void SetActivityExpanded(bool expanded, bool persist = true)
    {
        activityExpanded = expanded;
        logColumnCard.IsVisible = expanded;
        logColumnCard.Width = expanded ? 340 : 0;
        Width = expanded ? 972 : 620;
        toggleLogBtn.Content = expanded ? "<< Log" : "Log >>";
        if (persist && !loadingSettings) PersistSettings();
    }

    private void SetStatus(string message, bool isError = false)
    {
        var p = Themes.Get(currentTheme);
        statusText.Text = message;
        statusText.Foreground = Brush.Parse(isError ? p.DangerHex : p.TextPrimaryHex);
    }

    private void AppendLogLine(string entry)
    {
        logLines.Add(entry);
        if (logLines.Count > 150) logLines.RemoveAt(0);
        logBox.Text = string.Join(Environment.NewLine, logLines);
        logBox.CaretIndex = logBox.Text?.Length ?? 0;
    }

    private void RefreshSources()
    {
        var sources = PlatformBackend.DiscoverCaptureSources();
        sourceBox.ItemsSource = sources;
        if (sources.Count > 0) sourceBox.SelectedIndex = 0;
    }

    private void RefreshSounds(string? preferred = null)
    {
        var tracks = PlatformBackend.DiscoverSounds(preferred);
        soundBox.ItemsSource = tracks;
        int idx = string.IsNullOrEmpty(preferred) ? tracks.FindIndex(t => t.FilePath == null) : tracks.FindIndex(t => string.Equals(t.FilePath, preferred, StringComparison.OrdinalIgnoreCase));
        soundBox.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private void PersistSettings()
    {
        string? soundPath = soundBox.SelectedItem is SoundTrackItem s ? (s.FilePath ?? "") : null;
        DesktopConfig.SaveSettings(new HannahSettings(soundPath, (int)Math.Round(volumeSlider.Value), portalBox.Text?.Trim(), activityExpanded, currentTheme));
    }

    private async Task BrowseFileAsync(string title, bool audio)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, AllowMultiple = false });
        var file = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(file)) return;
        if (audio)
        {
            RefreshSounds(file);
            PersistSettings();
            log.Record($"Warning sound set to {Path.GetFileName(file)}.");
        }
        else
        {
            portalBox.Text = file;
            PersistSettings();
            log.Record($"Portal location set to {file}.");
        }
    }

    private async Task ToggleTestWarningAsync()
    {
        if (warnCts != null)
        {
            warnCts.Cancel();
            warnCts = null;
            testWarnBtn.Content = "Test warning";
            return;
        }
        using var cts = new CancellationTokenSource();
        warnCts = cts;
        testWarnBtn.Content = "Stop warning";
        string? filePath = soundBox.SelectedItem is SoundTrackItem s ? s.FilePath : null;
        int vol = (int)Math.Round(volumeSlider.Value);
        bool ok = await PlatformBackend.PlayWarningAsync(filePath, vol, cts.Token);
        if (ReferenceEquals(warnCts, cts))
        {
            warnCts = null;
            testWarnBtn.Content = "Test warning";
            statusPillText.Text = "Idle";
        }
        if (!ok && !cts.IsCancellationRequested)
            SetStatus("No compatible Linux/macOS audio player (afplay/paplay/aplay/ffplay) found.", isError: true);
    }

    private async Task RunScreenProbeAsync()
    {
        SetStatus("Capturing display to run local QR + OCR probe...");
        var bmp = await Task.Run(PlatformBackend.CapturePrimaryScreen);
        if (bmp == null)
        {
            SetStatus("Screen capture tool missing or denied (install grim/scrot on Linux, or grant Screen Recording on macOS).", isError: true);
            return;
        }
        using (bmp)
        {
            var res = await Task.Run(() => PlatformBackend.ProbeImage(bmp));
            SetStatus($"Probe complete: QR={res.HasQr}, OTP={res.Otp ?? "none"}, PIN={res.Pin ?? "none"}.");
            log.Record($"Screen probe: QR={res.HasQr}, OTP={res.Otp ?? "-"}, PIN={res.Pin ?? "-"}");
        }
    }

    private async Task StartMonitoringAsync()
    {
        if (string.IsNullOrWhiteSpace(portalBox.Text))
        {
            SetStatus("Enter or browse to your attendance portal shortcut or URL first.", isError: true);
            return;
        }
        using var cts = new CancellationTokenSource();
        watchCts = cts;
        armBtn.IsEnabled = false;
        stopBtn.IsEnabled = true;
        statusPillText.Text = "Armed";
        SetStatus("Monitoring selected display for attendance panel...");
        log.Record($"Armed · {sourceBox.SelectedItem}");
        var tracker = new PinTracker();
        try
        {
            var started = DateTimeOffset.UtcNow;
            while (!cts.IsCancellationRequested)
            {
                using var bmp = await Task.Run(PlatformBackend.CapturePrimaryScreen, cts.Token);
                if (bmp != null)
                {
                    var probe = await Task.Run(() => PlatformBackend.ProbeImage(bmp), cts.Token);
                    var at = DateTimeOffset.UtcNow - started;
                    tracker.Observe(probe.Pin, at);
                    if (probe.Otp != null && tracker.Fresh(at) is { } freshPin)
                    {
                        log.Record($"Detected OTP={probe.Otp}, PIN={freshPin}. Opening portal.");
                        SetStatus($"Captured OTP {probe.Otp} & PIN {freshPin}; opening portal URL.");
                        PlatformBackend.OpenUrl(portalBox.Text!.Trim());
                        break;
                    }
                }
                await Task.Delay(500, cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            SetStatus("Monitoring stopped.");
            log.Record("Monitoring stopped by user.");
        }
        finally
        {
            watchCts = null;
            armBtn.IsEnabled = true;
            stopBtn.IsEnabled = false;
            statusPillText.Text = "Idle";
        }
    }

    private void StopMonitoring()
    {
        watchCts?.Cancel();
        warnCts?.Cancel();
    }

    private async Task CheckGitHubUpdateAsync()
    {
        var update = await ReleaseChecker.CheckForUpdateAsync();
        if (update == null) return;
        Dispatcher.UIThread.Post(() =>
        {
            latestReleaseUrl = update.Value.Url;
            updateBtn.Content = $"Update {update.Value.Tag}";
            updateBtn.IsVisible = true;
            log.Record($"Update available on GitHub Releases: {update.Value.Tag}");
        });
    }

    internal bool VerifyControlsForSmokeTest() =>
        darkBtn.IsVisible && lightBtn.IsVisible && forestBtn.IsVisible &&
        useMainBrowserBtn.IsVisible && openPortalBtn.IsVisible &&
        starBtn.IsVisible && versionText.IsVisible && armBtn.IsVisible && testWarnBtn.IsVisible;
}
