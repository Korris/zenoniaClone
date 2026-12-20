using System;
using System.Collections.Generic;
using Xunit;
using ZenoniaProto.Rpg;

/// <summary>Crowd steering (16/12/2026, Sweet Citadel 2: ten Sugar Knights piled into one blob on the hero): separation + attack slots round the hero.</summary>
public class MonsterCrowdRulesTests
{
    [Theory]
    [InlineData(6f, 21.5f)]
    [InlineData(10f, 25.5f)]
    [InlineData(16f, 31.5f)]
    public void MeleeStanceLeavesRoomForTheHeroToAnswer(float halfWidth, float expected)
    {
        float ring = MonsterCrowdRules.StandOff(halfWidth, 8, 12);
        Assert.Equal(expected, ring);
        Assert.InRange(ring - halfWidth, 12f, 12f + LockTargetRules.ReachSlack);
        Assert.False(MonsterCrowdRules.CanSettle(ring - 5, ring, true));
        Assert.False(MonsterCrowdRules.CanSettle(ring - 2, ring, false));
        Assert.True(MonsterCrowdRules.CanSettle(ring - 2, ring, true));
        Assert.True(MonsterCrowdRules.CanSettle(ring, ring, false));
        Assert.False(MonsterCrowdRules.CanSettle(ring + 1, ring, false));
        Assert.True(MonsterCrowdRules.CanSettle(ring + 1, ring, true));
        Assert.False(MonsterCrowdRules.CanSettle(ring + 3, ring, true));
    }

    [Fact]
    public void SmallAndLargeMeleeUseTheirOwnRadiiInTheSameGroup()
    {
        var agents = new List<CrowdAgent>();
        foreach (float ring in new[] {20f, 24f, 30f, 22f})
            agents.Add(new CrowdAgent { Group=0, X=40, Y=ring, Radius=6, Ring=ring });
        MonsterCrowdRules.AssignSlots(agents);
        foreach (var a in agents)
        {
            Assert.True(a.HasSlot);
            Assert.Equal(a.Ring, Math.Sqrt(a.SlotX*a.SlotX+a.SlotY*a.SlotY), 3);
        }
    }

    // Sugar Knight after the 16/12 resize: hit width 12, painted 22.25 units x RenderScale 0.93, drawn 1.5x on the Vivid maps, reach 20.
    const float KnightHitW = 12f, KnightDrawn = 20.7f, UnitScale = 1.5f, Reach = 20f;
    static readonly float HeroContact = BodyCollisionRules.ContactDistance(BodyCollisionRules.FootRadius(KnightHitW, KnightDrawn, false, false), false);

    static CrowdAgent Knight(float x, float y, float hx, float hy)
    {
        return new CrowdAgent
        {
            X = x, Y = y, HitW = KnightHitW, Radius = MonsterCrowdRules.CrowdRadius(KnightHitW, KnightDrawn, UnitScale),
            Group = 0, HX = hx, HY = hy, Ring = MonsterCrowdRules.RingRadius(Reach, HeroContact),
        };
    }

    /// <summary>The Monster.Step loop in miniature: walk to the slot at chase speed, add separation, never walk into the hero's feet.</summary>
    static List<CrowdAgent> Simulate(List<CrowdAgent> agents, float seconds, float speed = 27f)
    {
        const float dt = 1f / 30f;
        for (int step = 0; step < seconds / dt; step++)
        {
            MonsterCrowdRules.AssignSlots(agents);
            var moved = new List<CrowdAgent>(agents);
            for (int i = 0; i < agents.Count; i++)
            {
                CrowdAgent a = agents[i];
                float mx = 0f, my = 0f;
                if (a.HasSlot)
                {
                    float sx = a.SlotX - a.X, sy = a.SlotY - a.Y, d = (float)Math.Sqrt(sx * sx + sy * sy);
                    MonsterCrowdRules.SeekPoint(a, out float tx, out float ty);
                    float gx = tx - a.X, gy = ty - a.Y, g = (float)Math.Sqrt(gx * gx + gy * gy);
                    if (d > MonsterCrowdRules.SlotArrive && g > 0.001f) { mx = gx / g * speed * dt; my = gy / g * speed * dt; }
                }
                MonsterCrowdRules.Separation(agents, i, out float vx, out float vy);
                mx += vx * dt; my += vy * dt;
                BodyCollisionRules.ClipMove(a.X - a.HX, a.Y - a.HY, HeroContact, ref mx, ref my);
                a.X += mx; a.Y += my;
                moved[i] = a;
            }
            agents.Clear(); agents.AddRange(moved);
        }
        return agents;
    }

    static float MinPairDistance(List<CrowdAgent> a)
    {
        float best = float.MaxValue;
        for (int i = 0; i < a.Count; i++)
            for (int j = i + 1; j < a.Count; j++)
                best = Math.Min(best, (float)Math.Sqrt((a[i].X - a[j].X) * (a[i].X - a[j].X) + (a[i].Y - a[j].Y) * (a[i].Y - a[j].Y)));
        return best;
    }

    [Fact]
    public void TenKnightsChasingOneHeroSpreadOutInsteadOfStacking()
    {
        // all ten start in a tight clump north-east of the hero (the field-f5 blob)
        var rnd = new Random(7);
        var agents = new List<CrowdAgent>();
        for (int i = 0; i < 10; i++) agents.Add(Knight(40f + (float)rnd.NextDouble() * 4f, 40f + (float)rnd.NextDouble() * 4f, 0f, 0f));
        Simulate(agents, 8f);

        float gap = MonsterCrowdRules.PairGap(agents[0], agents[1]);
        Assert.True(MinPairDistance(agents) >= gap * 0.8f, $"min pair {MinPairDistance(agents):0.0} vs wanted {gap:0.0}");
        int inReach = 0, south = 0;
        foreach (CrowdAgent a in agents)
        {
            Assert.True(BodyCollisionRules.GroundDist(a.X, a.Y) >= HeroContact - 0.5f, "a knight stands on the hero's feet");
            float d = (float)Math.Sqrt(a.X * a.X + a.Y * a.Y);
            if (d <= Reach) inReach++;
            if (MonsterCrowdRules.Bearing(a.X, a.Y) < MonsterCrowdRules.SouthGap * 0.8f || MonsterCrowdRules.Bearing(a.X, a.Y) > 2f * Math.PI - MonsterCrowdRules.SouthGap * 0.8f) south++;
        }
        Assert.InRange(inReach, 3, 6);  // the inner ring fights, the rest wait outside
        Assert.Equal(0, south);         // nobody right in front of (below) the hero on screen
        // they surround: bearings cover both sides of the hero
        Assert.Contains(agents, a => a.X < -5f);
        Assert.Contains(agents, a => a.X > 5f);
    }

    [Fact]
    public void KnightsComingFromTheSouthWalkRoundAndLeaveTheHerosFrontClear()
    {
        var agents = new List<CrowdAgent>();
        for (int i = 0; i < 7; i++) agents.Add(Knight(-12f + i * 4f, -45f - (i % 2) * 3f, 0f, 0f));
        Simulate(agents, 10f);
        foreach (CrowdAgent a in agents)
        {
            float b = MonsterCrowdRules.Bearing(a.X, a.Y);
            Assert.False(b < MonsterCrowdRules.SouthGap * 0.8f || b > 2f * Math.PI - MonsterCrowdRules.SouthGap * 0.8f, $"knight left in front of the hero at {a.X:0.0},{a.Y:0.0}");
        }
        Assert.True(MinPairDistance(agents) >= MonsterCrowdRules.PairGap(agents[0], agents[1]) * 0.7f);
    }

    [Fact]
    public void ALoneMonsterAttacksFromTheSideItCameFrom()
    {
        var agents = new List<CrowdAgent> { Knight(60f, 0f, 0f, 0f) };
        MonsterCrowdRules.AssignSlots(agents);
        Assert.True(agents[0].HasSlot);
        Assert.True(agents[0].SlotX > 10f && Math.Abs(agents[0].SlotY) < 1f, $"slot {agents[0].SlotX:0.0},{agents[0].SlotY:0.0}");
    }

    [Fact]
    public void TwoMonstersOnTheSameSpotArePushedApart()
    {
        var agents = new List<CrowdAgent> { Knight(5f, 5f, 0f, 0f), Knight(5f, 5f, 0f, 0f) };
        for (int i = 0; i < agents.Count; i++) { CrowdAgent a = agents[i]; a.Group = -1; agents[i] = a; }
        MonsterCrowdRules.Separation(agents, 0, out float ax, out float ay);
        MonsterCrowdRules.Separation(agents, 1, out float bx, out float by);
        Assert.True(ax * ax + ay * ay > 1f && bx * bx + by * by > 1f);
        Assert.True(ax * bx + ay * by < 0f); // opposite-ish headings
    }

    [Fact]
    public void BossIsNotShovedByNormalMonsters()
    {
        var boss = Knight(0f, 0f, 0f, 0f); boss.Heavy = true; boss.Group = -1;
        var mob = Knight(1f, 0f, 0f, 0f); mob.Group = -1;
        var agents = new List<CrowdAgent> { boss, mob };
        MonsterCrowdRules.Separation(agents, 0, out float vx, out float vy);
        Assert.Equal(0f, vx); Assert.Equal(0f, vy);
        MonsterCrowdRules.Separation(agents, 1, out vx, out vy);
        Assert.True(vx > 0f);
    }

    [Fact]
    public void BearingIsMeasuredFromSouth()
    {
        Assert.Equal(0f, MonsterCrowdRules.Bearing(0f, -1f), 3);
        Assert.Equal((float)Math.PI / 2f, MonsterCrowdRules.Bearing(1f, 0f), 3);
        Assert.Equal((float)Math.PI, MonsterCrowdRules.Bearing(0f, 1f), 3);
    }
}
