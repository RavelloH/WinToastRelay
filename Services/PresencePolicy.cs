using WinToastRelay.Models;

namespace WinToastRelay.Services;

/// <summary>Keyboard/mouse idle time and lock state of the interactive session.</summary>
public readonly record struct PresenceSnapshot(TimeSpan IdleTime, bool SessionLocked);

/// <summary>
/// Decision for the away-only gate. Kept free of Win32 and WinRT so the behaviour can be
/// unit tested without an interactive session.
/// </summary>
public static class PresencePolicy
{
    /// <summary>
    /// True when the notification should be delivered now. A disabled gate always forwards,
    /// and a missing snapshot (probe failure) forwards as well: delivery is the core job, so
    /// the gate must never become a silent way to drop notifications.
    /// </summary>
    public static bool ShouldForward(PresenceGateOptions? options, PresenceSnapshot? snapshot)
    {
        if (options is null || !options.ForwardOnlyWhenAway) return true;
        if (snapshot is not { } presence) return true;
        if (presence.SessionLocked && options.TreatLockedSessionAsAway) return true;
        return presence.IdleTime >= options.Threshold;
    }
}
