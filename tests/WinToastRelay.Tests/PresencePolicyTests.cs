using WinToastRelay.Models;
using WinToastRelay.Services;

namespace WinToastRelay.Tests;

public class PresencePolicyTests
{
    private static readonly PresenceGateOptions Gate = new(ForwardOnlyWhenAway: true, AwayThresholdMinutes: 5, TreatLockedSessionAsAway: true);

    [Fact]
    public void DisabledGateAlwaysForwards()
    {
        var snapshot = new PresenceSnapshot(TimeSpan.Zero, SessionLocked: false);
        Assert.True(PresencePolicy.ShouldForward(PresenceGateOptions.Disabled, snapshot));
        Assert.True(PresencePolicy.ShouldForward(null, snapshot));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(4.99, false)]
    [InlineData(5, true)]
    [InlineData(90, true)]
    public void IdleThresholdDecidesWhileUnlocked(double idleMinutes, bool expected)
    {
        var snapshot = new PresenceSnapshot(TimeSpan.FromMinutes(idleMinutes), SessionLocked: false);
        Assert.Equal(expected, PresencePolicy.ShouldForward(Gate, snapshot));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void LockedSessionFollowsLockedOption(bool treatLockedAsAway, bool expected)
    {
        var options = Gate with { TreatLockedSessionAsAway = treatLockedAsAway };
        var snapshot = new PresenceSnapshot(TimeSpan.Zero, SessionLocked: true);
        Assert.Equal(expected, PresencePolicy.ShouldForward(options, snapshot));
    }

    [Fact]
    public void LockedOptionOffStillHonorsIdleThreshold()
    {
        var options = Gate with { TreatLockedSessionAsAway = false };
        Assert.True(PresencePolicy.ShouldForward(options, new PresenceSnapshot(TimeSpan.FromMinutes(5), true)));
    }

    [Fact]
    public void MissingSnapshotForwardsInsteadOfDropping()
    {
        Assert.True(PresencePolicy.ShouldForward(Gate, null));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-10, 1)]
    [InlineData(5, 5)]
    [InlineData(120, 120)]
    [InlineData(500, 120)]
    public void ThresholdIsClampedToSupportedRange(int configured, int expected)
    {
        var options = new PresenceGateOptions(true, configured, true);
        Assert.Equal(expected, options.ThresholdMinutes);
    }
}
