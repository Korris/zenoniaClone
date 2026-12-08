using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill FX of the two Rootburrow cave bosses (21/11/2026): the Ambercap Warden (map boss, AmbercapLightCasts) and the Aetherglyph Owl (Wanted boss,
    /// AetherglyphOwlLightCasts), "RO3 Soft Fantasy V1" (docs/sprite-rules.md lines 9-22, ChatGPT spec
    /// docs/reference/rootburrow-dark-25d/rootburrow-dark-dungeon-art-direction-chatgpt.md section E): shaders, meshes and particles only, no sprite
    /// frames. Built on the Cleric light toolkit: ClericLightFx (timeline of LightBlob quads, particles, reveal / pop / turn shaping), ClericLightLook.M
    /// (mask x palette x role materials, masks in Resources/Sprites/fx/light-skill) with the boss's own four palettes (at most 2 main colours + 1 core each).
    ///  - warning (the telegraph): WantedWarningDisc shader, the exact skill circle / cone, amber fill #E9A96E with a #FFE0A0 rim, filling to the rim at the
    ///    strike instant; the enrage circle is a 270 deg amber sector + a 90 deg teal (#5DE0C5) safe sector; the line is a LightBlob strip with two rim strips;
    ///  - the cast pieces (rune rings drawing in, glyphs lighting up) and the impact (shockwave ring, petal streaks, root spikes, flash core, sparks) are one
    ///    ClericLightFx timeline started when the telegraph arrives, its strike at the server's locked instant (AtMs - ServerNowMs at spawn).
    /// Every ground circle is round (squash 1): the 2.5D camera foreshortens the ground itself. Telegraph / FX of a boss always draw at full strength
    /// (RO3 rule 12: boss warnings come before player FX). ClearAll on a map change (WantedSkillTelegraphFx.ClearAll).
    /// </summary>
    public sealed class CaveBossLightFx : MonoBehaviour
    {
        public const string Warden = "ambercapWarden", Owl = "aetherglyphOwl", Arbiter = "libAegisArbiter"; // + Hall of Judgement boss (05/12/2026, AegisArbiterLightCasts)
        public const string Juggernaut = "libClockworkJuggernaut", Chieftain = "sagTempestChieftain"; // + the 2-skill field bosses (05/12/2026, ClockworkJuggernautLightCasts / TempestChieftainLightCasts)
        public const string Asterion = "sagAsterion"; // + Celestial Archery Grounds dungeon boss (05/12/2026, AsterionLightCasts)
        public const string Mooncarapace = "canMooncarapace"; // + Lunar Reef Temple dungeon boss (05/12/2026, MooncarapaceLightCasts)
        public const string Worldbreaker = "ophWorldbreaker"; // + Nullstar Wastes field boss (06/12/2026, WorldbreakerLightCasts)
        public const string Azrakhan = "leoAzrakhan"; // + Gilded Dunes field boss (07/12/2026, AzrakhanLightCasts)
        public const string MagmahideRavager = "ariMagmahideRavager"; // + Embermaw Caldera field boss (07/12/2026, MagmahideRavagerLightCasts)
        static readonly ClericLightLook.Pal Amber = new ClericLightLook.Pal("WardenAmber", 0xF3BA70, 0xFFE0A0, 0xFFF0C8, 0xA8673E, new Color(0.17f, 0.10f, 0.03f));
        static readonly ClericLightLook.Pal Spore = new ClericLightLook.Pal("WardenSpore", 0xB7D995, 0xE6C781, 0xFFF2C9, 0x5F8549, new Color(0.08f, 0.13f, 0.04f));
        static readonly ClericLightLook.Pal Root = new ClericLightLook.Pal("WardenRoot", 0xC99A70, 0x77DAD2, 0xFFF0CF, 0x6E4B32, new Color(0.05f, 0.13f, 0.12f));
        static readonly ClericLightLook.Pal Bloom = new ClericLightLook.Pal("WardenBloom", 0x8CDDD6, 0xF4BC7C, 0xFFF5D5, 0x3E8C86, new Color(0.06f, 0.15f, 0.14f));
        static readonly Color Fill = new Color(0.914f, 0.663f, 0.431f, 0.24f), Rim = new Color(1f, 0.878f, 0.627f, 0.8f), SafeTeal = new Color(0.365f, 0.878f, 0.773f, 0.3f);
        // Aegis Arbiter (05/12/2026): the amber warning vanished on the hall's ivory / gold paving (first in-game shots), so its warnings are a deep verdict violet
        // ChatGPT review 05/12 (7,4/10): rim #7023A6 ~95 %, fill #A23DE0 ~32 %, safe #16C9AE ~22 %
        static readonly Color ArbFill = new Color(0.635f, 0.239f, 0.878f, 0.32f), ArbRim = new Color(0.439f, 0.137f, 0.651f, 0.95f), ArbSafe = new Color(0.086f, 0.788f, 0.682f, 0.22f);
        // Clockwork Juggernaut on brass / grey stone: deep crimson (no amber: it melts into the brass, no violet: the Arbiter's); Tempest Chieftain on golden grass / pale stone:
        // storm blue (the complement of the gold), its calm eye jade
        static readonly Color JugFill = new Color(0.820f, 0.129f, 0.200f, 0.4f), JugRim = new Color(0.600f, 0.110f, 0.161f, 0.97f);
        static readonly Color ChfFill = new Color(0.275f, 0.357f, 0.612f, 0.45f), ChfRim = new Color(0.188f, 0.290f, 0.502f, 0.9f), ChfSafe = new Color(0.333f, 0.875f, 0.773f, 0.1f);
        // ChatGPT review 05/12 (8/10, then 8.8 -> ring a0.45, corridor a0.48): ring #465B9C a0.38 / #304A80, calm eye #55DFC5 barely tinted (only its rim reads), Stampede corridor #405D91 a0.40 / rim #79C9DF
        static readonly Color ChfLaneFill = new Color(0.251f, 0.365f, 0.569f, 0.48f), ChfLaneRim = new Color(0.475f, 0.788f, 0.875f, 0.9f);
        // Asterion on the court's ivory / beige paving (ChatGPT design: not pale gold / white / sky blue): wine red, fill #E63B59 ~30 %, rim #A21840 ~95 %
        static readonly Color AstFill = new Color(0.902f, 0.231f, 0.349f, 0.3f), AstRim = new Color(0.5f, 0.05f, 0.17f, 1f); // review: rim ~20 % deeper on the pink-beige paving
        // Mooncarapace on the deep-blue / jade sea floor (ChatGPT design): Lunar Undertow coral red #D84B54 a0.40 / rim #FFB0A0, Moonclaw Eclipse coral orange #D8793D a0.45 / rim #FFD1A0,
        // the safe corridor's rim jade #A1E9C9 (fill barely tinted)
        static readonly Color MoonFill = new Color(0.91f, 0.2f, 0.29f, 0.5f), MoonRim = new Color(0.48f, 0.05f, 0.13f, 1f);   // first shots: the design's pale rims melt into the teal reef => deep rims (Asterion lesson)
        static readonly Color MoonFanFill = new Color(0.851f, 0.361f, 0.212f, 0.42f), MoonFanRim = new Color(1f, 0.678f, 0.349f, 0.95f), MoonSafe = new Color(0.396f, 0.961f, 0.753f, 0.04f), MoonSafeRim = new Color(0.396f, 0.961f, 0.753f, 0.95f);   // in-game review 1: #D95C36 a0.38 / rim #FFAD59, safe rim #65F5C0, corridor not filled
        // Worldbreaker on the pale ash-silver ground of Nullstar Wastes: void red fill #9F5368 a0.45 / deep wine rim, the calm eye of Death of a Star jade (rim only)
        static readonly Color WbFill = new Color(0.72f, 0.2f, 0.33f, 0.45f), WbRim = new Color(0.36f, 0.04f, 0.14f, 1f);
        static readonly Color WbSafe = new Color(0.4f, 0.9f, 0.78f, 0.06f), WbSafeRim = new Color(0.4f, 0.95f, 0.8f, 0.95f);
        // Azrakhan on the golden sand of Gilded Dunes: gold / amber warnings vanish there => deep crimson fill #C8283C a0.42 / near-black wine rim (its FX are sun gold)
        static readonly Color AzrFill = new Color(0.902f, 0.255f, 0.314f, 0.32f), AzrRim = new Color(0.647f, 0.118f, 0.22f, 1f); // ChatGPT in-game review 1 (07/12): fill #E64150 a0.32, rim #A51E38
        // Magmahide Ravager on the dark basalt / magma of Embermaw Caldera (ChatGPT design): orange / gold melt into the magma => hot pink fill #C82E69 / rim #FF447C, calm centre rim jade #16C9AE
        static readonly Color MrvFill = new Color(0.784f, 0.18f, 0.412f, 0.42f), MrvRim = new Color(1f, 0.267f, 0.486f, 1f);
        static readonly Color MrvSafe = new Color(0.086f, 0.788f, 0.682f, 0.05f), MrvSafeRim = new Color(0.086f, 0.788f, 0.682f, 0.95f);
        static readonly List<CaveBossLightFx> Live = new List<CaveBossLightFx>(8);
        static Material warnMat, stripMat;

        WantedSkillDef skill;
        bool arbiter;
        string boss;
        readonly List<float> warnHole = new List<float>(3); // per warning quad: ring hole 0..1 (the fill grows from the hole's edge)
        Vector2 origin;
        float dirDeg;
        uint atMs;
        readonly List<MeshRenderer> warns = new List<MeshRenderer>(3);
        MaterialPropertyBlock block;

        public static bool ActiveFor(string bossId) { return (bossId == Warden || bossId == Owl || bossId == Arbiter || bossId == Juggernaut || bossId == Chieftain || bossId == Asterion || bossId == Mooncarapace || bossId == Worldbreaker || bossId == Azrakhan || bossId == MagmahideRavager) && NetMode.RendersFx && FeelConfig.FxOn && ClericLightLook.Drawable && Ready(); }

        static bool Ready()
        {
            if (warnMat != null) return true;
            Shader warn = Resources.Load<Shader>("Shaders/WantedWarningDisc");
            Texture2D noise = Resources.Load<Texture2D>("Sprites/fx/light-skill/noise-clouds");
            if (warn == null || !warn.isSupported || noise == null || !LightSkillAssets.Ready) return false;
            noise.wrapMode = TextureWrapMode.Repeat;
            warnMat = new Material(warn) { name = "Warden_Warning", hideFlags = HideFlags.DontSave };
            warnMat.SetTexture("_NoiseTex", noise);
            warnMat.SetColor("_FleckColor", new Color(1f, 0.82f, 0.55f, 1f));
            warnMat.SetFloat("_Base", 0.14f);
            stripMat = new Material(LightSkillAssets.Glow) { name = "Warden_LineStrip", hideFlags = HideFlags.DontSave };
            stripMat.SetFloat("_Falloff", 0f);
            stripMat.SetFloat("_CoreWhite", 0f);
            stripMat.SetColor("_EmissionColor", new Color(0.05f, 0.03f, 0.01f, 1f));
            return true;
        }

        public static void Spawn(string bossId, WantedSkillDef skill, Vector2 origin, float dirDeg, uint atMs)
        {
            if (Zone.Main == null) return;
            var go = new GameObject("CaveBossLightFx_" + bossId + "_" + skill.Id);
            go.transform.SetParent(Zone.Main.Root, false);
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            var fx = go.AddComponent<CaveBossLightFx>();
            fx.arbiter = bossId == Arbiter;
            fx.boss = bossId;
            fx.skill = skill; fx.origin = origin; fx.dirDeg = dirDeg; fx.atMs = atMs; fx.block = new MaterialPropertyBlock();
            fx.BuildWarning();
            float strike = Mathf.Max(200f, (float)(atMs - WantedSkillTelegraphFx.ClockMs)); // local ms to the server's strike instant
            if (bossId == Owl) AetherglyphOwlLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == Arbiter) AegisArbiterLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == Juggernaut) ClockworkJuggernautLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == Chieftain) TempestChieftainLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == Asterion) AsterionLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == Mooncarapace) MooncarapaceLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == Worldbreaker) WorldbreakerLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == Azrakhan) AzrakhanLightCasts.Play(skill, origin, dirDeg, strike);
            else if (bossId == MagmahideRavager) MagmahideRavagerLightCasts.Play(skill, origin, dirDeg, strike);
            else AmbercapLightCasts.Play(skill, origin, dirDeg, strike);
            Live.Add(fx);
        }

        public static void ClearAll()
        {
            for (int i = Live.Count - 1; i >= 0; i--) if (Live[i] != null) Destroy(Live[i].gameObject);
            Live.Clear();
        }

        void BuildWarning()
        {
            float u = WantedSkillArea.TileUnits;
            Color Fill = arbiter ? ArbFill : boss == Juggernaut ? JugFill : boss == Chieftain ? ChfFill : boss == Asterion ? AstFill : CaveBossLightFx.Fill;
            Color Rim = arbiter ? ArbRim : boss == Juggernaut ? JugRim : boss == Chieftain ? ChfRim : boss == Asterion ? AstRim : CaveBossLightFx.Rim;
            if (boss == Chieftain && skill.Shape == WantedAreaShape.Line) { Fill = ChfLaneFill; Rim = ChfLaneRim; }
            if (boss == Mooncarapace) { Fill = skill.Shape == WantedAreaShape.Cone ? MoonFanFill : MoonFill; Rim = skill.Shape == WantedAreaShape.Cone ? MoonFanRim : MoonRim; }
            if (boss == Worldbreaker) { Fill = WbFill; Rim = WbRim; }
            if (boss == Azrakhan) { Fill = AzrFill; Rim = AzrRim; }
            if (boss == MagmahideRavager) { Fill = MrvFill; Rim = MrvRim; }
            switch (skill.Shape)
            {
                case WantedAreaShape.Line:
                    float len = skill.LengthTiles * u, wid = skill.WidthTiles * u;
                    int lines = Mathf.Max(1, skill.FanLines); // Worldfracture: a fan of cracks
                    for (int i = 0; i < lines; i++)
                    {
                        float deg = dirDeg + (i - (lines - 1) * 0.5f) * skill.FanSpreadDeg;
                        Strip(len, wid, 0f, Fill, deg);
                        float rimW = boss == Azrakhan || boss == MagmahideRavager ? 2.6f : 1.2f; // Azrakhan review 1: the corridor edge must stand out on the golden sand
                        Strip(len, rimW, wid * 0.5f, Rim, deg); Strip(len, rimW, -wid * 0.5f, Rim, deg);
                    }
                    break;
                case WantedAreaShape.Cone:
                    if (skill.TwinGapDeg > 0f) // twin fans (Moonclaw Eclipse): one either side of the safe corridor straight ahead, the corridor's rim in jade
                    {
                        float off = skill.TwinGapDeg * 0.5f + skill.AngleDeg * 0.5f;
                        Disc(skill.RadiusTiles * u, skill.AngleDeg * 0.5f, dirDeg + off, Fill, Rim);
                        Disc(skill.RadiusTiles * u, skill.AngleDeg * 0.5f, dirDeg - off, Fill, Rim);
                        Disc(skill.RadiusTiles * u, skill.TwinGapDeg * 0.5f, dirDeg, MoonSafe, MoonSafeRim);
                    }
                    else Disc(skill.RadiusTiles * u, skill.AngleDeg * 0.5f, dirDeg, Fill, Rim);
                    break;
                default:
                    float r = skill.RadiusTiles * u;
                    if (skill.SafeArcCount > 0) // the enrage bloom: danger everywhere but the lane, the lane in teal
                    {
                        Disc(r, 180f - skill.SafeArcDeg * 0.5f, dirDeg + 180f, Fill, Rim);
                        Disc(r, skill.SafeArcDeg * 0.5f, dirDeg, arbiter ? ArbSafe : SafeTeal, new Color(0.62f, 1f, 0.9f, 0.9f));
                    }
                    else if (skill.InnerSafeTiles > 0f) // a ring (Gale Prison): danger band + the calm eye in the safe colour
                    {
                        Disc(r, 180f, 0f, Fill, Rim, skill.InnerSafeTiles * u / r);
                        if (boss == Worldbreaker) Disc(skill.InnerSafeTiles * u, 180f, 0f, WbSafe, WbSafeRim);
                        else if (boss == MagmahideRavager) Disc(skill.InnerSafeTiles * u, 180f, 0f, MrvSafe, MrvSafeRim);
                        else Disc(skill.InnerSafeTiles * u, 180f, 0f, ChfSafe, new Color(0.333f, 0.875f, 0.773f, 0.95f));
                    }
                    else Disc(r, 180f, 0f, Fill, Rim);
                    break;
            }
        }

        void Disc(float radius, float halfAngle, float rotDeg, Color fill, Color rim, float hole = 0f)
        {
            MeshRenderer m = LightSkillAssets.Quad(transform, "Warning", warnMat, false, UltimateFx.GroundFxOrder + 1);
            m.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            m.transform.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
            m.GetPropertyBlock(block);
            block.SetFloat("_HalfAngle", halfAngle);
            block.SetFloat("_RimWidth", Mathf.Clamp(1.2f / radius, 0.004f, 0.2f));
            block.SetColor("_FillColor", fill);
            block.SetColor("_RimColor", rim);
            block.SetColor("_RimGlow", new Color(rim.r, rim.g, rim.b, 1f) * 0.12f);
            block.SetFloat("_Inner", hole);
            m.SetPropertyBlock(block);
            warns.Add(m);
            warnHole.Add(hole);
        }

        /// <summary>A strip along the line from the boss (local +X after the rotation), `side` units off its axis.</summary>
        void Strip(float len, float wid, float side, Color c) { Strip(len, wid, side, c, dirDeg); }

        void Strip(float len, float wid, float side, Color c, float deg)
        {
            MeshRenderer m = LightSkillAssets.Quad(transform, "WarningStrip", stripMat, false, UltimateFx.GroundFxOrder + 1);
            float a = deg * Mathf.Deg2Rad;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), n = new Vector2(-d.y, d.x);
            Vector2 mid = d * len * 0.5f + n * side;
            m.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
            m.transform.localRotation = Quaternion.Euler(0f, 0f, deg);
            m.transform.localScale = new Vector3(len, wid, 1f);
            m.GetPropertyBlock(block);
            block.SetColor("_BodyColor", c);
            m.SetPropertyBlock(block);
            warns.Add(m);
            warnHole.Add(0f);
        }

        void Update()
        {
            float t = (float)(WantedSkillTelegraphFx.ClockMs - atMs); // ms relative to the strike
            float fade = t <= 0f ? 1f : 1f - Mathf.Clamp01(t / 220f);
            float progress = Mathf.Clamp01(1f + t / Mathf.Max(1f, skill.TelegraphMs));
            for (int i = 0; i < warns.Count; i++)
            {
                MeshRenderer m = warns[i];
                if (m == null) continue;
                m.GetPropertyBlock(block);
                float hole = i < warnHole.Count ? warnHole[i] : 0f;
                block.SetFloat("_Progress", hole + (1f - hole) * progress);
                block.SetFloat("_Fade", fade * Mathf.Lerp(0.75f, 1f, progress));
                m.SetPropertyBlock(block);
                m.enabled = fade > 0f;
            }
            if (t > 600f) { Live.Remove(this); Destroy(gameObject); }
        }

        void OnDestroy() { Live.Remove(this); }

        internal static ClericLightLook.Pal PalOf(int skillId) { return skillId == 0 ? Amber : skillId == 1 ? Spore : skillId == 2 ? Root : Bloom; }

        // Aetherglyph Owl (ChatGPT: rune cyan #60DDF5 / #75DDF5, crystal violet #A77DE5 / #A884EA, lavender core): one palette per skill, max 2 main colours + 1 core.
        internal static readonly ClericLightLook.Pal OwlRune = new ClericLightLook.Pal("OwlRune", 0x75DDF5, 0xC9F6FF, 0xF4FDFF, 0x2F7F9A, new Color(0.05f, 0.16f, 0.22f));
        internal static readonly ClericLightLook.Pal OwlCrystal = new ClericLightLook.Pal("OwlCrystal", 0xA884EA, 0xE2D2FF, 0xFAF4FF, 0x5B4596, new Color(0.13f, 0.07f, 0.22f));
    }
}
