using System.Collections.Generic;
using Xunit;
using ZenoniaProto;
using ZenoniaProto.Rpg;

public class MechanicHammerTests
{
    [Fact]
    public void GearbreakerHitsOnceOnTheSlamAndPushesOutward()
    {
        var skill = SkillTable.Get("mechanic", 0);
        Assert.Equal(SkillTable.GearbreakerId, skill.Id);
        Assert.Equal(20, skill.MpAt(1));
        Assert.Equal(6000, skill.CooldownMs);
        Assert.Equal(SkillTargeting.AroundSelf, skill.Targeting);
        var hit = Assert.Single(skill.Effects);
        Assert.Equal(AreaShape.Circle, hit.Shape);
        Assert.Equal(230f, skill.PctAt(hit, 1));
        Assert.Equal(2.4f, hit.Radius);
        Assert.Equal(StatusKind.Knockback, hit.Status.Kind);
        Assert.True(hit.Status.Value > 0);
        var step = Assert.Single(SkillSchedule.Build(skill.Effects));
        Assert.Equal(400, step.AtMs);
        Assert.True(step.AtMs <= skill.CastLockMs);
    }

    [Fact]
    public void EachSwingHitsOnceAtTheGroundContactPose()
    {
        var hits = ComboConfigs.HammerHits;
        Assert.Equal(4, hits.Length);
        var combo = new ComboSystem(hits, 420f);
        var events = new List<ComboEvent>();
        for (int step = 1; step <= hits.Length; ++step)
        {
            Assert.True(combo.PressAttack());
            ComboHit hit = combo.CurrentHit;
            Assert.Same(hits[step-1], hit);
            Assert.Null(hit.Bolt);
            Assert.Equal(ComboConfigs.WarriorHits[0].Reach, hit.Reach);
            events.Clear();
            combo.Update(hit.WindupMs - 1, events);
            Assert.Empty(events);
            combo.Update(1, events);
            Assert.Equal(ComboEventType.Hit, Assert.Single(events).Type);
            Assert.Equal(.45f, combo.PhaseProgress, 3);
            events.Clear();
            combo.Update(hit.ActiveMs, events);
            combo.Update(hit.RecoverMs, events);
            Assert.Equal(ComboEventType.End, Assert.Single(events).Type);
        }
    }
}
