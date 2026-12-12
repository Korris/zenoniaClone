using Xunit;
using ZenoniaProto;

/// <summary>
/// Battlemage (Wizard class) gauntlet combo, 09-10/12/2026 (ComboConfigs.WizardHits): hits 1-3 are ice punches (the fist itself lands within
/// PunchReach for +20 % and a short stagger, beyond it the punch launches an ice blast), hit 4 is the "Glacial Breakwave": one piercing ice wave
/// straight ahead that hits every monster on its line once. Step timing (350 ms x 3, 640 ms) and multipliers are the old staff combo's.
/// </summary>
public class WizardComboTests
{
    [Fact]
    public void ComboKeepsFourHitsAndItsTiming()
    {
        ComboHit[] h = ComboConfigs.WizardHits;
        Assert.Equal(4, h.Length);
        for (int i = 0; i < 3; i++) Assert.Equal(350f, h[i].TotalMs);
        Assert.Equal(640f, h[3].TotalMs);
        Assert.InRange(h[0].Mult / h[0].TotalMs, 0.9f / 260f * 0.97f, 0.9f / 260f * 1.03f); // damage per second as before 2026-11-10
        Assert.InRange(h[3].Mult / h[3].TotalMs, 1.6f / 470f * 0.97f, 1.6f / 470f * 1.03f);
    }

    [Fact]
    public void HitsOneToThreeArePunchesWithTheSameBox()
    {
        BoltDef first = ComboConfigs.WizardHits[0].Bolt;
        for (int i = 0; i < 3; i++)
        {
            BoltDef b = ComboConfigs.WizardHits[i].Bolt;
            Assert.Equal(10f, b.PunchReach);
            Assert.Equal(1.2f, b.PunchBonus);
            Assert.False(b.Pierce);
            Assert.Equal(0f, b.ExplodeRadius);
            Assert.Equal(first.W, b.W); Assert.Equal(first.H, b.H); Assert.Equal(first.Scale, b.Scale); // one punch size (10/12)
        }
        Assert.True(ComboConfigs.WizardHits[0].Bolt.Range < ComboConfigs.WizardHits[2].Bolt.Range); // the blasts reach further each hit
    }

    [Fact]
    public void HitFourIsAPiercingWave()
    {
        BoltDef wave = ComboConfigs.WizardHits[3].Bolt;
        Assert.True(wave.Pierce);
        Assert.Equal(ComboConfigs.WaveSprite, wave.Sprite);
        Assert.Equal(ComboConfigs.WaveRange, wave.Range);
        Assert.Equal(0f, wave.ExplodeRadius);
        Assert.Equal(78f, ComboConfigs.WizardHits[3].Knockback);
    }
}
