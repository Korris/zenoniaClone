using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Materials of BM08 Eclipse Cataclysm (and the crescent mark BM07 Celestial Barrage borrows): the night palette of the dark eclipse orb, the
    /// violet astral pillar (LightBeamScroll copy, streaks flowing DOWN) and the crescent glyph (own mask, generated grey on black:
    /// Resources/Sprites/classes/wizard/fx/eclipse-cataclysm/bm-eclipse-crescent.png). Everything else uses BattlemageLook (Astral violet, Star gold).
    /// </summary>
    public static class BattlemageEclipseCataclysmLook
    {
        /// <summary>Dark violet of the eclipse orb: alpha-blended body, deep rim, a lighter violet highlight (no bloom: the corona does the glow).</summary>
        public static readonly ClericLightLook.Pal Night = new ClericLightLook.Pal("BmEclipseNight", 0x2A1552, 0x5B3C9E, 0x8A6AD0, 0x12082C, new Color(0.02f, 0.01f, 0.05f));

        const string CrescentPath = "Sprites/classes/wizard/fx/eclipse-cataclysm/bm-eclipse-crescent";
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Texture2D crescent;
        static bool crescentTried;
        static Material pillar;

        /// <summary>True when the light toolkit this skill draws with is loaded (element masks for the crystals, Cleric roles, beam shader).</summary>
        public static bool Drawable { get { return ElementLightLook.Active && SkillLightMaterials.Ready; } }

        /// <summary>Crescent moon glyph in palette `p` (opens toward +x at Turn 0; bright thick side on -x). Falls back to the 4-point star mask.</summary>
        public static Material Crescent(ClericLightLook.Pal p)
        {
            string key = "crescent|" + p.Name;
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            Material baseM = ClericLightLook.M(ClericLightLook.Star, p, ClericLightLook.Role.Glyph);
            if (!crescentTried)
            {
                crescentTried = true;
                crescent = Resources.Load<Texture2D>(CrescentPath);
                if (crescent == null) Debug.LogWarning("[ZenoniaProto] Eclipse Cataclysm: crescent mask missing (" + CrescentPath + "), using the star");
                else crescent.wrapMode = TextureWrapMode.Clamp;
            }
            if (crescent == null) return baseM;
            m = new Material(baseM) { name = "BmEclipse_" + key };
            m.SetTexture("_MainTex", crescent);
            Cache[key] = m;
            return m;
        }

        /// <summary>The dark eclipse orb: a soft disc (meteor-core mask) in the night palette, alpha blended only.</summary>
        public static Material Orb() { return SkillLightMaterials.Smoke(ClericLightLook.Core, Night, 0.95f); }

        /// <summary>The astral pillar: violet light streaks pouring down, white-hot core, lavender edges.</summary>
        public static Material Pillar()
        {
            if (pillar != null) return pillar;
            pillar = new Material(LightSkillAssets.Beam) { name = "BmEclipse_Pillar" };
            pillar.SetVector("_MainTiling", new Vector4(1.4f, 0.45f, 0f, 0f));
            pillar.SetFloat("_ScrollSpeed", -2.4f);   // streaks flow down from the eclipse
            pillar.SetFloat("_StreakMin", 0.4f);
            pillar.SetFloat("_EdgeSoft", 0.55f);
            pillar.SetFloat("_BottomFade", 0.04f);
            pillar.SetFloat("_TopFade", 0.2f);
            pillar.SetColor("_EmissionColor", new Color(0.62f, 0.34f, 1.3f, 1f));
            pillar.SetFloat("_CoreWhite", 0.75f);
            pillar.SetColor("_BodyColor", new Color(0.55f, 0.36f, 1f, 0.62f));
            pillar.SetColor("_EdgeColor", new Color(1.05f, 0.8f, 1.7f, 1f));
            return pillar;
        }

        /// <summary>A ClericLightFx parented under the cast's timeline host (dies with the cast / the caster) that keeps the host alive while it plays.</summary>
        public static ClericLightFx Host(SkillContext ctx, string name, Vector2 at, HeroController follow, float endMs, float dim)
        {
            ClericLightFx fx = ClericLightFx.Create(name, at, follow, endMs, dim);
            BattlemageFxTimeline t = ctx.BmFx;
            if (t != null)
            {
                fx.transform.SetParent(t.transform, true);
                t.ExtendTo(t.AgeMs + endMs + 800f); // + the particles' life
            }
            return fx;
        }
    }
}
