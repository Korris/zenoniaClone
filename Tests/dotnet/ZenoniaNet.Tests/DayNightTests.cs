using System;
using Xunit;
using ZenoniaProto;

/// <summary>Day / night cycle (07/12/2026): the shared UTC clock, the palette blend and the per-map rules.</summary>
public class DayNightTests
{
    static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ClockStartsAtEpochHourAndLoopsEveryCycle()
    {
        Assert.Equal(DayNightClock.EpochHour, DayNightClock.HourAt(Epoch), 6);
        Assert.Equal(DayNightClock.EpochHour, DayNightClock.HourAt(Epoch.AddMinutes(DayNightClock.CycleMinutes * 37)), 6);
        // a quarter of a cycle = 6 game hours
        Assert.Equal(DayNightClock.Wrap(DayNightClock.EpochHour + 6.0), DayNightClock.HourAt(Epoch.AddMinutes(DayNightClock.CycleMinutes / 4)), 6);
    }

    [Fact]
    public void ClockIsTheSameForLocalAndUtcOfTheSameMoment()
    {
        DateTime utc = new DateTime(2026, 12, 7, 12, 34, 56, DateTimeKind.Utc);
        Assert.Equal(DayNightClock.HourAt(utc), DayNightClock.HourAt(utc.ToLocalTime()), 9);
    }

    [Fact]
    public void ClockIsAlwaysInRangeEvenBeforeTheEpoch()
    {
        for (int m = -5000; m < 5000; m += 37)
        {
            double h = DayNightClock.HourAt(Epoch.AddMinutes(m));
            Assert.InRange(h, 0.0, 23.999999);
        }
    }

    [Fact]
    public void TestHourFrozenRunsAndNudges()
    {
        DateTime now = Epoch.AddDays(10);
        Assert.Equal(20.0, DayNightClock.TestHour(now, 20.0, 0.0, 999.0, 0.0), 6);           // frozen
        Assert.Equal(22.0, DayNightClock.TestHour(now, 20.0, 0.0, 0.0, 2.0), 6);             // Ctrl+F7 nudges
        double oneCycleSeconds = DayNightClock.CycleMinutes * 60.0;
        Assert.Equal(8.0, DayNightClock.TestHour(now, 20.0, 1.0, oneCycleSeconds / 2.0, 0.0), 6); // half a day later
        // negative start = the shared hour at the moment the window started, so speed 1 equals the live clock
        Assert.Equal(DayNightClock.HourAt(now), DayNightClock.TestHour(now, -1.0, 1.0, 123.0, 0.0), 6);
    }

    [Theory]
    [InlineData(0.0, "00:00")] [InlineData(6.5, "06:30")] [InlineData(23.99, "23:59")] [InlineData(25.0, "01:00")] [InlineData(-1.0, "23:00")]
    public void FormatWrapsAndPads(double hour, string expected) { Assert.Equal(expected, DayNightClock.Format(hour)); }

    [Fact]
    public void PaletteKeysAreSortedAndStartAtMidnight()
    {
        Assert.Equal(0f, DayNightPalette.Keys[0].Hour);
        for (int i = 1; i < DayNightPalette.Keys.Length; i++) Assert.True(DayNightPalette.Keys[i].Hour > DayNightPalette.Keys[i - 1].Hour);
    }

    [Fact]
    public void PaletteHitsEachKeyExactly()
    {
        foreach (DayNightPalette.Key k in DayNightPalette.Keys)
        {
            DayNightGrade g = DayNightPalette.At(k.Hour);
            Assert.Equal(k.Grade.Brightness, g.Brightness, 4);
            Assert.Equal(k.Grade.B, g.B, 4);
            Assert.Equal(k.Name, DayNightPalette.PhaseName(k.Hour));
        }
    }

    [Fact]
    public void NoonIsNeutralAndNightIsDarkButNeverBlack()
    {
        DayNightGrade noon = DayNightPalette.At(12.0);
        Assert.Equal(1f, noon.Brightness, 4);
        Assert.Equal(0f, noon.Lights, 4);
        for (double h = 0; h < 24; h += 0.25)
        {
            DayNightGrade g = DayNightPalette.At(h);
            Assert.InRange(g.Brightness, 0.6f, 1.01f); // readable night: never below 60 %
            Assert.InRange(g.Lights, 0f, 1f);
        }
        Assert.True(DayNightPalette.At(23.0).Brightness < 0.75f);
        Assert.True(DayNightPalette.At(23.0).Lights > 0.9f);
    }

    [Fact]
    public void PaletteIsContinuousAcrossMidnight()
    {
        DayNightGrade before = DayNightPalette.At(23.999), after = DayNightPalette.At(0.0);
        Assert.Equal(after.Brightness, before.Brightness, 2);
        Assert.Equal(after.B, before.B, 2);
        // and has no jump anywhere (small steps give small changes)
        for (double h = 0; h < 24; h += 0.05)
            Assert.True(Math.Abs(DayNightPalette.At(h + 0.05).Brightness - DayNightPalette.At(h).Brightness) < 0.02f, "jump at " + h);
    }

    [Fact]
    public void ScaledZeroIsNeutralAndOneIsUnchanged()
    {
        DayNightGrade night = DayNightPalette.At(0.0);
        DayNightGrade none = night.Scaled(0f), full = night.Scaled(1f), over = night.Scaled(5f);
        Assert.Equal(1f, none.Brightness, 5); Assert.Equal(0f, none.Lights, 5);
        Assert.Equal(night.Brightness, full.Brightness, 5);
        Assert.Equal(night.Brightness, over.Brightness, 5); // clamped
    }

    [Theory]
    [InlineData("rootburrow", 0f)] [InlineData("hallOfJudgement", 0f)] [InlineData("lunarReefTemple", 0f)]
    [InlineData("embermawCaldera", 0.65f)] [InlineData("aurelithCapital", 1f)] [InlineData("", 0f)] [InlineData(null, 0f)]
    public void MapStrength(string id, float expected) { Assert.Equal(expected, DayNightMapRules.Strength(id), 4); }

    [Fact]
    public void WarmGlowKeptOnlyOnLavaMaps()
    {
        Assert.True(DayNightMapRules.WarmGlowKeep("embermawCaldera") > 0.5f);
        Assert.Equal(0f, DayNightMapRules.WarmGlowKeep("gildedDunes"));
        Assert.True(DayNightMapRules.IsIndoor("nacreveilPalace"));
        Assert.False(DayNightMapRules.IsIndoor("solaraOasis"));
    }
}
