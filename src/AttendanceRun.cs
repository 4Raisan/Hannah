using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Hannah;

internal sealed class AttendanceRun(CaptureWindow source, IProgress<string> status, IProgress<string>? warning = null,
    int target = 0, IProgress<int>? counts = null)
{
    private readonly Stopwatch time = Stopwatch.StartNew();
    private PinTracker pin = new();

    internal async Task RunAsync(AttendOn attend, CancellationToken cancel, bool testMode = false)
    {
        var recognition = new Recognition();
        if (testMode)
        {
            await RunOnceAsync(attend, recognition, cancel, true);
            return;
        }

        var rounds = new RoundCounter(target);
        bool needEntry = false;
        bool openedRecovery = false;
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            pin = new();
            if (needEntry)
            {
                openedRecovery = false;
                activeOtp = null;
                await WaitForPanelAsync(recognition, cancel);
                cancel.ThrowIfCancellationRequested();
                status.Report("New panel detected. Waiting for Mark Attendance.");
                if (!attend.EntryReady()) attend.OpenEntry();
                var retryAt = time.Elapsed + TimeSpan.FromSeconds(15);
                while (!attend.EntryReady())
                {
                    if (time.Elapsed >= retryAt && !openedRecovery && System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
                    {
                        cancel.ThrowIfCancellationRequested();
                        attend.OpenEntry();
                        openedRecovery = true;
                        status.Report("Reopened AttendON. Sign in if prompted. Still waiting for code entry.");
                    }
                    cancel.ThrowIfCancellationRequested();
                    await Task.Delay(750, cancel);
                }
            }
            try
            {
                await RunOnceAsync(attend, recognition, cancel, false);
                if (rounds.Confirm(activeOtp))
                {
                    counts?.Report(rounds.Count);
                    status.Report($"Attendance confirmed. {rounds.Count} of {target} rounds complete.");
                    return;
                }
                counts?.Report(rounds.Count);
                previousOtp = rounds.Last;
                needEntry = true;
            }
            catch (PanelChangedException)
            {
                previousOtp = activeOtp;
                warning?.Report("A new four-digit code appeared. The previous round was not confirmed or counted.");
                needEntry = true;
            }
            catch (ExpiredRoundException)
            {
                previousOtp = activeOtp ?? rounds.Last;
                status.Report("Session expired without confirmation. Watching for a new code.");
                needEntry = true;
            }
            catch (Exception e) when (FormState.IsTransient(e))
            {
                status.Report("Waiting for AttendON to recover. Rechecking the current step.");
                await Task.Delay(2000, cancel);
                if (!openedRecovery && attend.Read(findEntry: true) == null &&
                    System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
                {
                    attend.OpenEntry();
                    openedRecovery = true;
                }
                needEntry = false;
            }
        }
    }

    private sealed class PanelChangedException : Exception { }
    private sealed class ExpiredRoundException : Exception { }

    private string? activeOtp;
    private string? previousOtp;
    private CaptureWindow currentSource = source;
    private bool recovering;

    private async Task RunOnceAsync(AttendOn attend, Recognition recognition, CancellationToken cancel, bool testMode)
    {
        string? captured = null;
        if (testMode)
        {
            status.Report("Reading the visible attendance panel in VLC.");
            var sight = await ScanAsync(recognition, decodeQr: false);
            if (sight is not { Otp: not null, Pin: not null })
                throw new InvalidOperationException("Show both OTP Code and Verification Code in VLC, then press Test / Niva again.");
            captured = sight.Otp;
            pin.Observe(sight.Pin, time.Elapsed);
        }
        status.Report("Checking the installed AttendON app.");
        if (testMode || attend.Read(findEntry: true) == null) attend.Open();

        FormState initial;
        try
        {
            initial = await WaitForAsync(attend, form => form.CanResume,
                TimeSpan.FromSeconds(12), "Hannah could not find AttendON.", cancel, findEntry: true);
        }
        catch (TimeoutException) when (testMode)
        {
            string? currentPath = attend.Read(findEntry: true)?.Path;
            throw new InvalidOperationException(string.IsNullOrEmpty(currentPath)
                ? "Hannah could not find the AttendON attendance page. Open Mark Attendance and try again."
                : $"AttendON is open on '{currentPath}', not an active attendance step.");
        }

        if (initial.Success)
        {
            status.Report("Attendance already confirmed by AttendON.");
            return;
        }

        if (initial.SessionUnavailable)
        {
            if (initial.TryAgainButton is { } tryAgain && FormState.TryClick(tryAgain))
            {
                status.Report("Refreshing unavailable AttendON session.");
                initial = await WaitForAsync(attend, form => form.IsEntryScreen || form.IsDetails || form.IsConfirmation || form.Success,
                    TimeSpan.FromSeconds(6), "AttendON could not reload the attendance screen. Check AttendON and try again.", cancel);
                if (initial.Success)
                {
                    status.Report("Attendance already confirmed by AttendON.");
                    return;
                }
            }
            else
            {
                throw new TimeoutException("Waiting for the AttendON retry button.");
            }
        }

        string? otp = captured ?? (initial.IsEntryScreen ? null : activeOtp);
        if (initial.IsEntryScreen)
        {
            otp ??= await WaitForPanelAsync(recognition, cancel);
            activeOtp = otp;
            cancel.ThrowIfCancellationRequested();
            status.Report("Attendance panel found. Opening session details.");
            for (int attempt = 0; ; attempt++)
            {
                var entry = await WaitForAsync(attend, form => form.OtpFields.Length == 4,
                    TimeSpan.FromSeconds(2), "AttendON changed screens. Open the student form and enter the four-digit OTP.", cancel);
                var boxes = entry.OtpFields;
                try
                {
                    for (int i = 0; i < boxes.Length; i++) FormState.Enter(boxes[i], otp[i].ToString());
                    break;
                }
                catch (Exception error) when (attempt < 2 && FormState.IsTransient(error))
                {
                    await Task.Delay(150, cancel);
                }
            }
            cancel.ThrowIfCancellationRequested();
            await WaitForAsync(attend, form => form.Next is { } next && FormState.TryClick(next),
                TimeSpan.FromSeconds(2), "AttendON's Next button is unavailable.", cancel);

            status.Report("Next clicked. Waiting for AttendON's session details.");
            if (await AdvanceFromDetailsAsync(attend, recognition, otp, cancel, testMode))
                return;
        }
        else if (initial.IsDetails)
        {
            status.Report("AttendON is already on session details. Clicking Mark My Attendance.");
            if (await AdvanceFromDetailsAsync(attend, recognition, otp, cancel, testMode))
                return;
        }
        else if (initial.IsConfirmation)
        {
            status.Report("AttendON is already on Confirm Details. Checking location sync.");
            otp = await WaitForLocationSettleAsync(attend, recognition, otp, cancel, minWaitSeconds: 5);
        }
        else
        {
            throw new InvalidOperationException($"AttendON is on unexpected screen '{initial.Path}'. Open Mark Attendance and try again.");
        }

        pin = new PinTracker();
        status.Report("Waiting for AttendON's location and the next fresh PIN.");
        var window = time.Elapsed + TimeSpan.FromSeconds(45);
        string? submitted = null;

        bool warnedLocation = false;
        bool locationReady = false;
        bool controlsReady = false;
        TimeSpan? missingSince = null;
        var replacement = new PanelTracker(otp);
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            var panel = await ScanAsync(recognition, decodeQr: false);
            otp ??= panel.Pin == null ? null : panel.Otp;
            pin.Observe(panel.Otp == otp ? panel.Pin : null, time.Elapsed);
            activeOtp ??= otp;
            var form = attend.Read(findEntry: true);
            if (form == null)
            {
                missingSince ??= time.Elapsed;
                if (time.Elapsed - missingSince.Value >= TimeSpan.FromSeconds(12))
                    throw new TimeoutException("AttendON disconnected before submission.");
            }
            else missingSince = null;
            if (form?.IsEntryScreen == true && !form.Success)
                throw new TimeoutException("AttendON returned to code entry.");
            if (form?.SessionExpired == true && !form.Success)
                throw new ExpiredRoundException();
            if (time.Elapsed >= window)
            {
                status.Report(!locationReady ? "Waiting for AttendON location. Check permissions." :
                    !controlsReady ? "Waiting for the confirmation controls." :
                    "Still watching. Ask the lecturer to show both codes.");
                window = time.Elapsed + TimeSpan.FromSeconds(30);
            }
            if (form?.Success == true)
            {
                status.Report("Attendance confirmed by AttendON.");
                return;
            }
            if (!testMode && replacement.Observe(panel) is { } other && other != otp)
                throw new PanelChangedException();
            if (form?.LocationDenied == true && !warnedLocation)
            {
                const string message = "Allow location in AttendON and click retry. Hannah is still watching for a fresh PIN.";
                status.Report(message);
                warning?.Report(message);
                warnedLocation = true;
                window = time.Elapsed + TimeSpan.FromSeconds(60);
            }
            if (form?.HasLocation == true && !locationReady)
            {
                locationReady = true;
                status.Report("Location confirmed. Watching for a fresh PIN.");
            }
            controlsReady |= form?.PinField != null && form.HasMarkButton;
            if (otp != null && form?.PinField is { } pinField && form.HasMarkButton &&
                pin.Fresh(time.Elapsed) is { } current && current != submitted)
            {
                try { FormState.Enter(pinField, current); }
                catch (Exception error) when (FormState.IsTransient(error))
                {
                    await Task.Delay(150, cancel);
                    continue;
                }
                var mark = await WaitForEnabledMarkAsync(attend, cancel);
                cancel.ThrowIfCancellationRequested();
                if (mark == null)
                {
                    await Task.Delay(150, cancel);
                    continue;
                }
                await TryTrackAsync(recognition, otp);
                cancel.ThrowIfCancellationRequested();
                if (pin.Fresh(time.Elapsed) != current)
                {
                    await Task.Delay(150, cancel);
                    continue;
                }
                if (testMode)
                {
                    status.Report("Test complete. Hannah reached Confirm with a fresh PIN. No attendance submitted.");
                    return;
                }
                bool hadFailure = form.RejectedPin || form.SubmissionFailed;
                cancel.ThrowIfCancellationRequested();
                if (!FormState.TryClick(mark)) continue;
                submitted = current;
                status.Report("Submitted. Waiting for AttendON to confirm.");
                if (await WaitForOutcomeAsync(attend, recognition, otp, hadFailure, cancel))
                {
                    status.Report("Attendance confirmed by AttendON.");
                    return;
                }
                pin = new();
                status.Report("AttendON reported a failure. Retrying with a fresh PIN.");
                await Task.Delay(1500, cancel);
            }
            await Task.Delay(230, cancel);
        }

    }

    private async Task<bool> WaitForOutcomeAsync(AttendOn attend, Recognition recognition, string otp, bool hadFailure, CancellationToken cancel)
    {
        // After the click the server may have accepted the mark even if the connection dropped.
        // A stale error banner from a prior attempt is not a new failure.
        var warnAt = time.Elapsed + TimeSpan.FromSeconds(8);
        var outcome = new SubmissionOutcome(hadFailure);
        var replacement = new PanelTracker(otp);
        while (true)
        {
            cancel.ThrowIfCancellationRequested();
            try
            {
                if (attend.Read(findEntry: true) is { } state)
                {
                    if (state.Success) return true;
                    if (state.SessionExpired) throw new ExpiredRoundException();
                    if (outcome.CanRetry(state.IsConfirmation, state.RejectedPin || state.SubmissionFailed))
                        return false;
                }
            }
            catch (Exception e) when (FormState.IsTransient(e)) { }
            if (replacement.Observe(await ScanAsync(recognition, decodeQr: false)) != null)
                throw new PanelChangedException();
            if (time.Elapsed >= warnAt)
            {
                status.Report("Waiting for AttendON after submission. Check the result in the portal. No duplicate sent.");
                warnAt = time.Elapsed + TimeSpan.FromSeconds(30);
            }
            await Task.Delay(500, cancel);
        }
    }

    private async Task<bool> AdvanceFromDetailsAsync(
        AttendOn attend, Recognition recognition, string? otp, CancellationToken cancel, bool testMode)
    {
        var details = await WaitForAsync(attend, form =>
            form.Success || form.SessionExpired || form.IsConfirmation || form.SessionUnavailable ||
            (form.HasSessionDetails && form.DetailsButton is { } mark && FormState.TryClick(mark)),
            TimeSpan.FromSeconds(15), "Session details did not load. Check AttendON now.", cancel,
            onWait: testMode ? null : () => TryTrackAsync(recognition, otp));
        if (details.Success)
        {
            status.Report("Attendance confirmed by AttendON.");
            return true;
        }
        if (details.SessionExpired)
            throw new ExpiredRoundException();
        if (details.SessionUnavailable)
        {
            if (!testMode) throw new TimeoutException("Session unavailable.");
            status.Report("Test reached AttendON: OTP entered and Next clicked. AttendON could not open the recorded session.");
            return true;
        }
        if (!details.IsConfirmation)
        {
            var confirm = await WaitForAsync(attend, form => form.IsConfirmation || form.Success || form.SessionExpired,
                TimeSpan.FromSeconds(12), "AttendON did not open Confirm Details.", cancel,
                onWait: testMode ? null : () => TryTrackAsync(recognition, otp));
            if (confirm.Success)
            {
                status.Report("Attendance confirmed by AttendON.");
                return true;
            }
            if (confirm.SessionExpired)
                throw new ExpiredRoundException();
        }
        await WaitForLocationSettleAsync(attend, recognition, otp, cancel, minWaitSeconds: 5);
        return false;
    }

    private async Task<string?> WaitForLocationSettleAsync(
        AttendOn attend, Recognition recognition, string? expectedOtp, CancellationToken cancel, int minWaitSeconds)
    {
        status.Report($"Confirm Details opened. Waiting at least {minWaitSeconds} seconds for location to sync.");
        var minDeadline = time.Elapsed + TimeSpan.FromSeconds(minWaitSeconds);
        var maxDeadline = time.Elapsed + TimeSpan.FromSeconds(Math.Max(minWaitSeconds + 5, 10));
        while (time.Elapsed < maxDeadline)
        {
            cancel.ThrowIfCancellationRequested();
            expectedOtp = await TryTrackAsync(recognition, expectedOtp);
            if (time.Elapsed >= minDeadline &&
                attend.Read() is { } settled && (settled.HasLocation || settled.LocationDenied || settled.Success))
            {
                break;
            }
            await Task.Delay(250, cancel);
        }
        return expectedOtp;
    }

    private static async Task<System.Windows.Automation.AutomationElement?> WaitForEnabledMarkAsync(
        AttendOn attend, CancellationToken cancel)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            cancel.ThrowIfCancellationRequested();
            if (attend.Read()?.Mark is { } mark) return mark;
            await Task.Delay(75, cancel);
        }
        return null;
    }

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

    private async Task<FormState> WaitForAsync(AttendOn attend, Func<FormState, bool> ready, TimeSpan duration,
        string failure, CancellationToken cancel, bool findEntry = false, Func<Task>? onWait = null)
    {
        var deadline = time.Elapsed + duration;
        while (time.Elapsed < deadline)
        {
            cancel.ThrowIfCancellationRequested();
            try
            {
                if (attend.Read(findEntry) is { } form && ready(form)) return form;
            }
            catch (Exception error) when (FormState.IsTransient(error))
            {
                // Retry smoothly when Chromium tears down DOM nodes during navigation.
            }
            if (onWait != null) await onWait();
            await Task.Delay(230, cancel);
        }
        throw new TimeoutException(failure);
    }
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
