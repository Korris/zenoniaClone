using Xunit;
using ZenoniaProto.Rpg;

/// <summary>Weapon monster swing pacing (Rpg.MonsterSwingTimeline, 05/12/2026): the impact pose must appear on the strike (damage) instant, the top pose only briefly before it.</summary>
public class MonsterSwingTimelineTests
{
    static MonsterSwingTimeline Knight()
    {
        return new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 90f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 190f, 200f }, SweepMs = 75f,
            CoilUnits = 1.2f, LungeUnits = 2.4f };
    }

    [Fact]
    public void WindupHoldsTheWindupPose_TopPoseOnlyAtTheEnd()
    {
        var t = Knight();
        Assert.Equal(0, t.WindupIndex(500f));
        Assert.Equal(0, t.WindupIndex(91f));
        Assert.Equal(1, t.WindupIndex(90f));
        Assert.Equal(1, t.WindupIndex(1f));
    }

    [Fact]
    public void ImpactPoseOnTheStrikeFrame_ThenRecovery_ThenStanding()
    {
        var t = Knight();
        Assert.Equal(2, t.ImpactFrame);
        Assert.Equal(2, t.AfterIndex(0f));
        Assert.Equal(2, t.AfterIndex(189f));
        Assert.Equal(3, t.AfterIndex(190f));
        Assert.Equal(-1, t.AfterIndex(390f));
        Assert.Equal(-1, t.AfterIndex(-1f));
    }

    [Fact]
    public void NoTopPose_GoesStraightFromWindupToImpact()
    {
        var t = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = -1, AfterFrames = new[] { 1, 2, 3 }, AfterMs = new[] { 210f, 130f, 190f } };
        Assert.Equal(0, t.WindupIndex(1f));
        Assert.Equal(1, t.AfterIndex(0f));
        Assert.Equal(2, t.AfterIndex(250f));
        Assert.Equal(3, t.AfterIndex(400f));
        Assert.Equal(530f, t.AfterTotalMs, 3);
    }

    [Fact]
    public void BodyLeansBackThenLungesOnTheStrike()
    {
        var t = Knight();
        Assert.Equal(0f, t.Shift(500f, 500f, -1f), 3);                 // windup start: upright
        Assert.True(t.Shift(500f, 100f, -1f) < -1.1f);                  // end of the hold: leaned back
        Assert.Equal(t.LungeUnits, t.Shift(500f, 0f, -1f), 3);          // strike: lunge reached
        Assert.Equal(t.LungeUnits, t.Shift(500f, 0f, 100f), 3);         // held through the impact pose
        Assert.Equal(0f, t.Shift(500f, 0f, 390f), 3);                   // home after the recovery
    }
}
