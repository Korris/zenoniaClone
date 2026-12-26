using Xunit;
using ZenoniaProto.Rpg;

public class RocketDashTests
{
    [Fact]
    public void BrakeHitsOnceAtEndOfFourMetreDash()
    {
        var dash = SkillTable.Get("mechanic",4);
        Assert.Equal("mechanic.rocket-dash",dash.Id);
        Assert.Equal(12,dash.MpAt(1));
        Assert.Equal(5000,dash.CooldownMs);
        Assert.Equal(SkillTargeting.Facing,dash.Targeting);
        Assert.Equal(2,dash.Effects.Length);
        var move=dash.Effects[0];
        var brake=dash.Effects[1];
        Assert.Equal(MotionKind.Dash,move.Motion);
        Assert.Equal(4f,move.MoveTiles);
        Assert.Equal(160,move.AtMs);
        Assert.Equal(EffectKind.Strike,brake.Kind);
        Assert.Equal(move.AtMs+move.DurationMs,brake.AtMs);
        Assert.Equal(420,brake.AtMs);
        Assert.Equal(AreaShape.Circle,brake.Shape);
        Assert.Equal(2,SkillSchedule.Build(dash.Effects).Length);
    }
}
