namespace Hannah;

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
