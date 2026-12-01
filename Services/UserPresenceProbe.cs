using System.Runtime.InteropServices;

namespace WinToastRelay.Services;

/// <summary>
/// Reads the signed-in user's presence from the interactive session. The relay runs with
/// full trust, so both probes are available without extra capabilities or elevation.
/// </summary>
public static class UserPresenceProbe
{
    private const uint DesktopSwitchDesktop = 0x0100;

    /// <summary>
    /// Returns null when Windows does not expose input state (for example, a session without
    /// a readable input desktop), so callers can keep forwarding instead of dropping silently.
    /// </summary>
    public static PresenceSnapshot? TryRead()
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info)) return null;

        // TickCount wraps every ~49.7 days; unsigned subtraction keeps the difference correct.
        var idleMilliseconds = unchecked((uint)Environment.TickCount - info.TickCount);
        return new PresenceSnapshot(TimeSpan.FromMilliseconds(idleMilliseconds), IsSessionLocked());
    }

    /// <summary>
    /// A locked or slept session has no readable input desktop. Treating that as locked keeps
    /// notifications that arrived while away from being suppressed by a freshly reset idle timer.
    /// </summary>
    private static bool IsSessionLocked()
    {
        var desktop = OpenInputDesktop(0, false, DesktopSwitchDesktop);
        if (desktop == IntPtr.Zero) return true;
        CloseDesktop(desktop);
        return false;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint TickCount;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo plii);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr OpenInputDesktop(uint flags, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint desiredAccess);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseDesktop(IntPtr desktop);
}
