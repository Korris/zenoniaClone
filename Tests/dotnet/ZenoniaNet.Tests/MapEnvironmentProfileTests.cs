using System;
using Xunit;
using ZenoniaProto;

/// <summary>Per-map environment profiles (World Integration V1.1 step 3, docs/world-art-direction-rules.md section 4): every profile points at
/// real maps, colours are the agreed ones, unit shadow numbers stay inside the rule ranges, unprofiled maps get no profile.</summary>
public class MapEnvironmentProfileTests
{
    [Fact]
    public void ProfilesPointAtRegisteredMapsOnlyOnce()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (MapEnvironmentProfile p in MapEnvironmentProfile.All)
            foreach (string id in p.MapIds)
            {
                Assert.True(seen.Add(id), id + " in two profiles");
                Assert.NotNull(MapRegistry.Get(id));
            }
    }

    [Theory]
    [InlineData(SweetCitadel2Map.MapId, 0x684B58, 0x684B58)]
    [InlineData(SweetCitadel1Map.MapId, 0x684B58, 0x684B58)]
    [InlineData(SunshoreBeachMap.Beach1Id, 0x684F59, 0x73594E)]
    [InlineData(SunshoreBeachMap.Beach2Id, 0x684F59, 0x73594E)]
    [InlineData(FrostHollowLayout.MapId, 0x74849B, 0x74849B)]
    [InlineData(MapRegistry.StartMapId, 0x756052, 0x756052)]
    public void AgreedShadowColours(string map, int contact, int cast)
    {
        Assert.Equal(contact, MapEnvironmentProfile.For(map).ContactRgb);
        Assert.Equal(cast, MapEnvironmentProfile.For(map).CastRgb);
    }

    [Theory]
    [InlineData("willowbrookMeadows")]
    [InlineData("amberDunes")]
    [InlineData("")]
    [InlineData(null)]
    public void MapsWithoutAProfileKeepTheirLook(string map) { Assert.Null(MapEnvironmentProfile.For(map)); }

    [Fact]
    public void NumbersStayInsideTheRuleRanges()
    {
        foreach (MapEnvironmentProfile p in MapEnvironmentProfile.All)
        {
            Assert.InRange(p.ContactAlpha, 0.30f, 0.45f);
            Assert.InRange(p.CastAlpha, 0.15f, 0.25f);
            Assert.InRange(p.CastLength, 0.35f, 0.50f);
            Assert.InRange(p.ContactWidth, 0.50f, 0.70f);
            Assert.InRange(p.ContactHeight, 0.10f, 0.16f);
            Assert.InRange(p.AlphaCap, p.ContactAlpha, 0.60f);
            Assert.True(Math.Abs(p.DirX) + Math.Abs(p.DirY) > 0.5f);
        }
    }

    [Fact]
    public void SweetCitadelCastsTowardTheLowerRightSunshoreKeepsItsPaintedSun()
    {
        MapEnvironmentProfile sweet = MapEnvironmentProfile.For(SweetCitadel2Map.MapId), sun = MapEnvironmentProfile.For(SunshoreBeachMap.Beach1Id);
        Assert.True(sweet.DirX > 0f && sweet.DirY < 0f);
        Assert.True(sun.DirX > 0.9f && sun.DirY > 0f && sun.DirY < 0.2f);
    }

    [Fact]
    public void UnitShapeFollowsBodyAndHeight()
    {
        MapEnvironmentProfile p = MapEnvironmentProfile.For(SweetCitadel2Map.MapId);
        UnitShadowShape s = UnitShadowShape.Compute(p, 10f, 24f, 0f, 1f);
        Assert.InRange(s.ContactRx * 2f / 10f, 0.50f, 0.70f);   // contact width 50-70 % of the body
        Assert.InRange(s.ContactRy * 2f / 24f, 0.10f, 0.16f);   // contact height 10-16 % of the character
        Assert.InRange(s.CastLength / 24f, 0.35f, 0.50f);       // cast 35-50 % of the height
        Assert.InRange(s.ContactAlpha, 0.30f, 0.45f);
        Assert.InRange(s.CastAlpha, 0.15f, 0.25f);
        Assert.True(s.ContactAlpha + s.CastAlpha <= 0.60f + 1e-4f); // total alpha at most 60 %
    }

    [Fact]
    public void AirborneUnitsGetWiderLighterShorterShadows()
    {
        MapEnvironmentProfile p = MapEnvironmentProfile.For(SunshoreBeachMap.Beach1Id);
        UnitShadowShape g = UnitShadowShape.Compute(p, 10f, 24f, 0f, 1f), a = UnitShadowShape.Compute(p, 10f, 24f, 1f, 1f);
        Assert.True(a.ContactRx > g.ContactRx && a.ContactAlpha < g.ContactAlpha && a.CastLength < g.CastLength);
        Assert.Equal(0f, UnitShadowShape.Compute(p, 10f, 24f, 0f, 0f).ContactAlpha);
    }
}
