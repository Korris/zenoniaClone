using Xunit;
using ZenoniaProto.Rpg;

public class GearMineTests
{
    [Fact]
    public void BaseStats()
    {
        var skill = SkillTable.Get("mechanic", 6);
        Assert.Equal(24, skill.Mp);
        Assert.Equal(10000, skill.CooldownMs);
        var hit = Assert.Single(skill.Effects);
        Assert.Equal(110f, hit.Pct);
        Assert.Equal(1.2f, hit.Radius);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void FirstContactSetsOrderOnce(int first)
    {
        var chain = new GearMineChain();
        chain.Trigger(GearMineChain.Armed - 1, 0);
        Assert.Equal(-1, chain.First);
        int start = GearMineChain.Lifetime - 1;
        chain.Trigger(start, first);
        chain.Trigger(start, (first+1)%3);
        for (int i=0; i<3; i++)
        {
            int due = start + GearMineChain.Gap*i;
            Assert.Equal(-1, chain.Pop(due-1));
            Assert.Equal((first+i)%3, chain.Pop(due));
        }
        Assert.Equal(-1, chain.Pop(chain.End+500));
    }

    [Fact]
    public void NoContactBeforeTimeoutMeansNoHit()
    {
        var chain = new GearMineChain();
        chain.Trigger(GearMineChain.Lifetime, 1);
        Assert.False(chain.Waiting(GearMineChain.Lifetime));
        Assert.Equal(-1, chain.Pop(GearMineChain.Lifetime+1000));
    }
}
