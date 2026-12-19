// Run the production orchestration against local stand-ins. No browser or network.
using System.Windows.Automation;

namespace System.Windows.Automation
{
    internal record AutomationElement(string Name);
}

namespace Hannah
{
    internal record CaptureWindow(nint Handle, string Title, bool IsReplay = false, string? DisplayDevice = null);
    internal record Observation(string? Otp, string? Pin, bool HasQr, bool Announcement);

    internal class ProgressSink<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    internal static class Desktop
    {
        internal static readonly Form Chat = new() { Text = "Zoom Meeting Chat" };
        internal static Form Meeting = new() { Text = "Zoom Meeting - A" };
        internal static bool Offline;
        internal static int MissingScans;
        internal static readonly HashSet<nint> Captured = new();
        internal static CaptureWindow Current => new(Meeting.Handle, Meeting.Text);
        internal static List<CaptureWindow> SourceWindows()
        {
            var windows = new List<CaptureWindow> { new(Chat.Handle, Chat.Text) };
            if (Offline) MissingScans++;
            else windows.Add(Current);
            return windows;
        }
        internal static Bitmap Capture(CaptureWindow source)
        {
            if (Offline || source.Handle != Meeting.Handle) throw new Exception("Wrong window selected");
            Captured.Add(source.Handle);
            return new Bitmap(1, 1);
        }
    }

    internal class Recognition
    {
        internal static string Code = "0123";
        internal static int Hidden;
        private int frames;
        internal Task<Observation> ReadAsync(Bitmap frame, bool decodeQr)
        {
            string? pin = Hidden > 0 ? null : ((++frames / 5) % 100).ToString("D2");
            if (Hidden > 0) Hidden--;
            return Task.FromResult(new Observation(Code, pin, true, false));
        }
    }

    internal class AttendOn
    {
        internal void Open() { }
        internal bool EntryReady() => FormState.Stage == "entry";
        internal void OpenEntry() => FormState.Stage = "entry";
        internal FormState? Read(bool findEntry = false)
        {
            if (FormState.Unreachable > 0)
            {
                FormState.Unreachable--;
                return null;
            }
            return new();
        }
    }

    internal class FormState
    {
        internal static string Stage = "entry";
        internal static int Unreachable;
        internal static readonly List<string> Submissions = new();
        private static string typed = "";
        internal string Path => Stage;
        internal bool IsEntryScreen => Stage == "entry";
        internal bool IsDetails => Stage == "details";
        internal bool IsConfirmation => Stage == "confirm";
        internal bool Success => Stage == "success";
        internal bool HasSessionDetails => IsDetails;
        internal bool HasLocation => IsConfirmation;
        internal bool HasMarkButton => IsConfirmation;
        internal bool CanResume => true;
        internal bool SessionExpired => false;
        internal bool SessionUnavailable => false;
        internal bool SubmissionFailed => false;
        internal bool LocationDenied => false;
        internal bool RejectedPin => false;
        internal AutomationElement? TryAgainButton => null;
        internal AutomationElement[] OtpFields => IsEntryScreen ? [new("digit"), new("digit"), new("digit"), new("digit")] : [];
        internal AutomationElement? Next => IsEntryScreen ? new("next") : null;
        internal AutomationElement? DetailsButton => IsDetails ? new("details") : null;
        internal AutomationElement? PinField => IsConfirmation ? new("pin") : null;
        internal AutomationElement? Mark => IsConfirmation ? new("submit") : null;
        internal static bool IsTransient(Exception error) => error is TimeoutException;
        internal static void Enter(AutomationElement box, string text)
        {
            if (box.Name == "digit") typed += text;
        }
        internal static bool TryClick(AutomationElement button)
        {
            switch (button.Name)
            {
                case "next":
                    if (typed != Recognition.Code) throw new Exception("Incorrect OTP");
                    typed = "";
                    Stage = "details";
                    break;
                case "details": Stage = "confirm"; break;
                case "submit":
                    Submissions.Add(Recognition.Code);
                    Stage = "success";
                    if (Submissions.Count == 2) Unreachable = 13;
                    break;
                default: throw new Exception("Unexpected action");
            }
            return true;
        }
    }

    internal static class Simulation
    {
        [STAThread]
        static int Main()
        {
            var result = 1;
            using var timer = new System.Windows.Forms.Timer { Interval = 50 };
            timer.Tick += async (_, _) =>
            {
                timer.Stop();
                try { await Run(); result = 0; }
                catch (Exception error) { Console.Error.WriteLine(error); }
                finally { Desktop.Meeting.Dispose(); Desktop.Chat.Dispose(); Application.ExitThread(); }
            };
            timer.Start();
            Application.Run();
            return result;
        }

        static async Task Run()
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(65));
            var counts = new List<int>();
            Task change = Task.CompletedTask;
            var run = new AttendanceRun(Desktop.Current, new ProgressSink<string>(Console.WriteLine),
                target: 3, counts: new ProgressSink<int>(count =>
                {
                    counts.Add(count);
                    if (count == 1) change = Rejoin();
                    if (count == 2) Recognition.Code = "0123";
                }));
            await run.RunAsync(new AttendOn(), limit.Token);
            await change;
            if (!counts.SequenceEqual([1, 2, 3]) || !FormState.Submissions.SequenceEqual(["0123", "7890", "0123"]) ||
                Desktop.Captured.Count != 2 || Desktop.MissingScans < 2)
                throw new Exception("Unexpected count, duplicate, or missing reconnection");
            Console.WriteLine($"PASS: 3/3, A-B-A, two real window handles, {Desktop.MissingScans} offline polls, delayed confirmation, no duplicates");
        }

        static async Task Rejoin()
        {
            await Task.Delay(1100); // Keep the completed panel visible through several scans.
            Desktop.Offline = true;
            Desktop.Meeting.Dispose();
            await Task.Delay(1800);
            Desktop.Meeting = new Form { Text = "Zoom Meeting - B" };
            Recognition.Code = "7890";
            Recognition.Hidden = 5;
            Desktop.Offline = false;
        }
    }
}
