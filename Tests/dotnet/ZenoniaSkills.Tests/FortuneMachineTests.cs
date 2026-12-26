using Xunit;
using ZenoniaProto.Rpg;

public class FortuneMachineTests
{
    [Fact]
    public void LaserPopsPreserveDamage()
    {
        var split=SkillHitSplit.For(FortuneMachine.Id);
        Assert.Equal(5,split.Hits);
        Assert.Equal(120,split.IntervalMs);
        Assert.Equal(253,System.Linq.Enumerable.Sum(SkillHitSplit.Split(253,split.Hits,777)));
    }

    [Fact]
    public void ExactlyOneHundredTicketsHaveTheAdvertisedAverage()
    {
        int total=0;
        var counts=new int[5];
        for(int n=0;n<100;n++)
        {
            int result=FortuneMachine.Result(n);
            counts[result]++;
            total+=FortuneMachine.Percent(result);
        }
        Assert.Equal(new[]{35,35,20,8,2},counts);
        Assert.Equal(25300,total);
        Assert.Equal(1000,FortuneMachine.Percent(4));
    }

    [Fact]
    public void BonusIsIndependentOfEightTreeSlots()
    {
        Assert.Equal(8,SkillTable.ForClass("mechanic").Length);
        var d=SkillTable.Get("mechanic",8);
        Assert.Same(SkillTable.ById(FortuneMachine.Id),d);
        Assert.Equal(30,d.MpAt(1));
        Assert.Equal(30000,d.CooldownMs);
        Assert.Equal(3.5f,d.Effects[0].Radius);
        Assert.Equal(1850,d.Effects[0].AtMs);
        Assert.Equal(100,FortuneMachine.ImpactMs-FortuneMachine.FireMs);
        var cd=new SkillCooldowns();
        cd.Start(8,d.CooldownMs);
        cd.Tick(29999);
        Assert.False(cd.Ready(8));
        Assert.True(cd.Ready(7));
        cd.Tick(1);
        Assert.True(cd.Ready(8));
    }
}
