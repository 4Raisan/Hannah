namespace Hannah;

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
