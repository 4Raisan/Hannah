using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Hannah;

internal sealed class AttendanceRun(CaptureWindow source, IProgress<string> status, IProgress<string>? warning = null,
    int target = 0, IProgress<int>? counts = null)
{
    private readonly Stopwatch time = Stopwatch.StartNew();
    private PinTracker pin = new();

    private string? activeOtp;
    private string? previousOtp;
    private CaptureWindow currentSource = source;
    private bool recovering;
    internal async Task ReplayAsync(CancellationToken cancel)
    {
        var recognition = new Recognition();
        var otp = await WaitForPanelAsync(recognition, cancel, abortOnIncomplete: true);
        var detected = time.Elapsed;
        status.Report("Replay: both codes detected. Waiting for a PIN rollover.");
        while (time.Elapsed - detected < TimeSpan.FromSeconds(16))
        {
            cancel.ThrowIfCancellationRequested();
            await TryTrackAsync(recognition, otp);
            if (pin.Fresh(time.Elapsed) != null)
            {
                status.Report($"Replay passed. Fresh PIN after {(time.Elapsed - detected).TotalSeconds:F1}s. No submission.");
                return;
            }
            await Task.Delay(230, cancel);
        }
        throw new InvalidOperationException("Replay detected the panel but did not confirm a fresh PIN. Play through a visible code change.");
    }

    private async Task<string> WaitForPanelAsync(Recognition recognition, CancellationToken cancel, bool abortOnIncomplete = false)
    {
        status.Report(previousOtp != null ? "Armed. Waiting for the next four-digit code." :
            currentSource.IsReplay ? "Replay: waiting for OTP Code and Verification Code in VLC." :
            currentSource.DisplayDevice != null ? "Armed. Waiting for OTP Code and Verification Code on the selected display." :
            "Armed. Waiting for OTP Code and Verification Code in Zoom.");
        string? otp = null;
        var panel = new PanelTracker(previousOtp);
        TimeSpan fasterUntil = TimeSpan.Zero;
        TimeSpan? incompletePanelSince = null;
        TimeSpan nextIncompleteWarningAt = TimeSpan.Zero;
        while (otp == null)
        {
            cancel.ThrowIfCancellationRequested();
            var sight = await ScanAsync(recognition, decodeQr: true);
            otp = panel.Observe(sight);
            if (sight.Announcement && time.Elapsed >= fasterUntil)
            {
                status.Report("Attendance mentioned. Waiting for the lecturer to show the panel.");
                fasterUntil = time.Elapsed + TimeSpan.FromMinutes(5);
            }
            if (sight is { Otp: not null, Pin: not null })
            {
                incompletePanelSince = null;
                pin.Observe(sight.Pin, time.Elapsed);
            }
            else
            {
                pin.Observe(null, time.Elapsed);
                if (sight.HasQr || sight.Otp != null || sight.Pin != null)
                {
                    if (time.Elapsed + TimeSpan.FromSeconds(15) > fasterUntil)
                        fasterUntil = time.Elapsed + TimeSpan.FromSeconds(15);
                    incompletePanelSince ??= time.Elapsed;
                    if (time.Elapsed - incompletePanelSince.Value >= TimeSpan.FromSeconds(8))
                    {
                        if (abortOnIncomplete)
                            throw new InvalidOperationException("An attendance panel appeared, but Hannah could not read both OTP Code and Verification Code.");

                        if (time.Elapsed >= nextIncompleteWarningAt)
                        {
                            nextIncompleteWarningAt = time.Elapsed + TimeSpan.FromSeconds(30);
                            string detail = sight switch
                            {
                                { Otp: not null, Pin: null } => "Ask the lecturer to scroll to the Verification Code. Still watching.",
                                { Otp: null, Pin: not null } => "Waiting for the four-digit OTP. Still watching.",
                                _ => "Attendance QR detected, waiting for readable OTP Code and Verification Code..."
                            };
                            status.Report(detail);
                            warning?.Report(detail);
                        }
                    }
                }
                else
                {
                    incompletePanelSince = null;
                }
            }
            if (otp == null) await Task.Delay(time.Elapsed < fasterUntil ? 250 : 650, cancel);
        }

        return otp;
    }

    private async Task<Observation> ScanAsync(Recognition recognition, bool decodeQr)
    {
        try
        {
            if (!currentSource.IsReplay && currentSource.DisplayDevice == null)
            {
                var match = ResolveZoom(currentSource, Desktop.SourceWindows());
                if (match == null) return LostFrame();
                if (match.Handle != currentSource.Handle) pin = new();
                currentSource = match;
            }
            using var frame = Desktop.Capture(currentSource);
            var result = await recognition.ReadAsync(frame, decodeQr);
            if (recovering) status.Report("Capture restored. Watching for both codes.");
            recovering = false;
            return result;
        }
        catch (Exception e) when (!currentSource.IsReplay && IsTransientCaptureError(e))
        {
            return LostFrame();
        }
    }

    internal static CaptureWindow? ResolveZoom(CaptureWindow selected, List<CaptureWindow> windows)
    {
        var zoom = windows.Where(w => !w.IsReplay && w.DisplayDevice == null).ToArray();
        var exact = zoom.Where(w => w.Title == selected.Title).ToArray();
        var meetings = zoom.Where(w => IsMeeting(w.Title)).ToArray();
        if (meetings.Length == 1 && (IsMeeting(selected.Title) || exact.Length == 0)) return meetings[0];
        return exact.FirstOrDefault(w => w.Handle == selected.Handle)
            ?? (exact.Length == 1 ? exact[0] : null);
    }

    private static bool IsMeeting(string title) =>
        (title.Contains("Zoom Meeting", StringComparison.OrdinalIgnoreCase) ||
         title.Contains("Zoom Workplace Meeting", StringComparison.OrdinalIgnoreCase) ||
         title.Contains("Zoom Webinar", StringComparison.OrdinalIgnoreCase)) &&
        !new[] { "chat", "participants", "settings", "controls", "caption", "notification" }
            .Any(word => title.Contains(word, StringComparison.OrdinalIgnoreCase));

    private Observation LostFrame()
    {
        if (!recovering) status.Report("Capture unavailable. Waiting for the selected display or Zoom meeting to return.");
        recovering = true;
        pin = new();
        return new(null, null, false, false);
    }

    private async Task<string?> TrackAndUpdateAsync(Recognition recognition, string? expectedOtp)
    {
        var sight = await ScanAsync(recognition, decodeQr: false);
        if (expectedOtp == null && sight is { Otp: not null, Pin: not null })
        {
            expectedOtp = sight.Otp;
        }
        pin.Observe(expectedOtp == null || sight.Otp == expectedOtp ? sight.Pin : null, time.Elapsed);
        return expectedOtp;
    }

    private async Task<string?> TryTrackAsync(Recognition recognition, string? expectedOtp)
    {
        try
        {
            return await TrackAndUpdateAsync(recognition, expectedOtp);
        }
        catch (Exception error) when (IsTransientCaptureError(error))
        {
            pin = new();
            // Keep polling AttendON even if one background capture/OCR frame glitches.
            return expectedOtp;
        }
    }

    private static bool IsTransientCaptureError(Exception error) => error is InvalidOperationException
        or COMException
        or ExternalException;

}

internal sealed class SubmissionOutcome(bool staleFailure)
{
    internal bool CanRetry(bool confirmation, bool failed)
    {
        if (!confirmation) return false;
        if (!failed) staleFailure = false;
        return failed && !staleFailure;
    }
}

internal sealed class RoundCounter(int target)
{
    internal int Count { get; private set; }
    internal string? Last { get; private set; }

    internal bool Confirm(string? otp)
    {
        if (otp == null || otp == Last) return false;
        Last = otp;
        Count++;
        return target > 0 && Count >= target;
    }
}

internal sealed class PanelTracker(string? previousOtp)
{
    private string? candidate;

    internal string? Observe(Observation frame)
    {
        var otp = frame.Pin == null || frame.Otp == previousOtp ? null : frame.Otp;
        var stable = otp != null && candidate == otp;
        candidate = otp;
        return stable ? otp : null;
    }
}

internal sealed class PinTracker
{
    private string? current;
    private TimeSpan lastSeen;
    private TimeSpan? changed;
    private int matches;
    private bool visible;

    internal void Observe(string? value, TimeSpan now)
    {
        visible = value != null;
        if (value == null)
        {
            if (now - lastSeen > TimeSpan.FromSeconds(1.5))
            {
                current = null;
                changed = null;
                matches = 0;
            }
            return;
        }
        if (value != current)
        {
            changed = matches < 2 || now - lastSeen > TimeSpan.FromSeconds(1.5) ? null : now;
            current = value;
            matches = 0;
        }
        matches++;
        lastSeen = now;
    }

    internal string? Fresh(TimeSpan now) =>
        visible && matches >= 2 && changed is { } rollover &&
        now - rollover <= TimeSpan.FromSeconds(3) && now - lastSeen <= TimeSpan.FromMilliseconds(750) ? current : null;
}
