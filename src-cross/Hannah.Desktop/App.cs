using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace Hannah.Desktop;

internal sealed class App : Application
{
    internal static bool SmokeGuiMode { get; set; }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var win = new MainWindow();
            desktop.MainWindow = win;
            if (SmokeGuiMode)
            {
                win.Opened += async (_, _) =>
                {
                    await Task.Delay(250);
                    win.SetTheme(ThemeMode.Light, persist: false, logChange: false);
                    await Task.Delay(120);
                    win.SetTheme(ThemeMode.Leaf, persist: false, logChange: false);
                    await Task.Delay(120);
                    win.SetTheme(ThemeMode.Dark, persist: false, logChange: false);
                    if (!win.VerifyControlsForSmokeTest())
                        throw new InvalidOperationException("Avalonia GUI smoke assertion failed.");
                    Console.WriteLine("PASS: Avalonia MainWindow opened, cycled Dark -> Light -> Forest -> Dark, verified footer & controls.");
                    Dispatcher.UIThread.Post(() => win.Close());
                };
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
