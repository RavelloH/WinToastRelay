namespace WinToastRelay.Models;

/// <summary>
/// Away-only delivery gate: forward a notification only when the signed-in user has been
/// idle for the configured threshold, or when the session is locked. Off by default so
/// existing installations keep relaying every notification.
/// </summary>
public sealed record PresenceGateOptions(bool ForwardOnlyWhenAway, int AwayThresholdMinutes, bool TreatLockedSessionAsAway)
{
    public const int MinimumThresholdMinutes = 1;
    public const int MaximumThresholdMinutes = 120;
    public const int DefaultThresholdMinutes = 5;

    public static PresenceGateOptions Disabled { get; } = new(false, DefaultThresholdMinutes, true);

    public int ThresholdMinutes =>
        Math.Clamp(AwayThresholdMinutes, MinimumThresholdMinutes, MaximumThresholdMinutes);

    public TimeSpan Threshold => TimeSpan.FromMinutes(ThresholdMinutes);
}
