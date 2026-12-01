using System.Runtime.InteropServices;

namespace WinToastRelay.Services;

/// <summary>Reads presence in the relay's own interactive Windows session, on demand.</summary>
public static class UserPresenceProbe
{
    private const uint WtsCurrentSession = uint.MaxValue;
    private const int WtsSessionInfoEx = 25;
    // WTSINFOEXW: DWORD Level, 8-byte-aligned union (contains LARGE_INTEGER),
    // then SessionId, SessionState and SessionFlags.
    private const int SessionFlagsOffset = 16;

    public static PresenceSnapshot? TryRead(bool readLockState)
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info)) return null;
        var idleMilliseconds = unchecked((uint)Environment.TickCount - info.TickCount);
        bool? locked = readLockState ? TryReadLockState() : false;
        if (locked is null) return null;
        return new PresenceSnapshot(TimeSpan.FromMilliseconds(idleMilliseconds), locked.Value);
    }

    private static bool? TryReadLockState()
    {
        if (!WTSQuerySessionInformationW(IntPtr.Zero, WtsCurrentSession, WtsSessionInfoEx,
                out var buffer, out var bytes)) return null;
        try
        {
            if (buffer == IntPtr.Zero || bytes < SessionFlagsOffset + sizeof(int) ||
                Marshal.ReadInt32(buffer) != 1) return null;
            return Marshal.ReadInt32(buffer, SessionFlagsOffset) switch
            {
                0 => true,  // WTS_SESSIONSTATE_LOCK (Windows 10+)
                1 => false, // WTS_SESSIONSTATE_UNLOCK
                _ => null
            };
        }
        finally
        {
            if (buffer != IntPtr.Zero) WTSFreeMemory(buffer);
        }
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

    [DllImport("wtsapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSQuerySessionInformationW(IntPtr server, uint sessionId,
        int infoClass, out IntPtr buffer, out uint bytesReturned);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr memory);
}
