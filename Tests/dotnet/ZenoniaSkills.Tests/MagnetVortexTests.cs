using Xunit;
using ZenoniaProto.Rpg;

public class MagnetVortexTests
{
    [Fact]
    public void OrbitAcceleratesAndCollapsesAtImpact()
    {
        Assert.Equal(0f,MagnetOrbit.Turns(0));
        Assert.Equal(2.5f,MagnetOrbit.Turns(1));
        Assert.Equal(48f,MagnetOrbit.Radius(48,0));
        Assert.True(MagnetOrbit.Radius(48,.5f)>40);
        Assert.Equal(7f,MagnetOrbit.Radius(48,1));
        float speed=0;
        for(int i=1;i<=90;i++)
        {
            float step=MagnetOrbit.Turns(i/90f)-MagnetOrbit.Turns((i-1)/90f);
            Assert.True(step>speed);
            speed=step;
        }
    }

    [Fact]
    public void GroundPulseFollowsThrowAndPull()
    {
        var skill=SkillTable.Get("mechanic",3);
        Assert.Equal("mechanic.magnet-vortex",skill.Id);
        Assert.Equal(SkillTargeting.Ground,skill.Targeting);
        Assert.Equal(25,skill.MpAt(1));
        Assert.Equal(12000,skill.CooldownMs);
        var pulse=Assert.Single(skill.Effects);
        Assert.Equal(AreaShape.Circle,pulse.Shape);
        Assert.Equal(3f,pulse.Radius);
        Assert.Equal(450+1500,pulse.AtMs);
        Assert.Equal(StatusKind.Knockback,pulse.Status.Kind);
        Assert.Single(SkillSchedule.Build(skill.Effects));
    }
}
