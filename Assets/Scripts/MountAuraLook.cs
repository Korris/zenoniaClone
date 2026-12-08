using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Materials of the premium mount auras (HeroRenderer.MountAura*, 06/12/2026, user: "Imperius Leon: tàn lửa sắc, Frostfang: mảnh băng,
    /// Stormwing Drake: tia sét gấp khúc, Voidfang Kirin: vệt xoáy hư không"). Particle System / line meshes only (docs/sprite-rules.md: no sprite VFX):
    /// the particle SHAPE comes from the small grey masks of Sprites/fx/light-skill (holy-diamond = sharp ember / spark, ice-shard, swirl-ice crescent,
    /// portal-mote), drawn by the LightParticle shader (alpha body + additive glow, reads on snow and on dark ground); lightning bolts and void
    /// trails use the LightTrail ribbon shader. The particle colour decides the hue; each material is made once.
    /// </summary>
    public static class MountAuraLook
    {
        public const string Ember = "holy-diamond", Shard = "ice-shard", Swirl = "swirl-ice", Mote = "portal-mote", Streak = "holy-streak", Flame = "war-flame";

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader particle;
        static bool failed;

        public static bool Ready { get { return Load(); } }

        static bool Load()
        {
            if (failed) return false;
            if (particle != null) return true;
            particle = Resources.Load<Shader>("Shaders/LightParticle");
            if (particle == null || !particle.isSupported || !LightSkillAssets.Ready) { failed = true; Debug.LogWarning("[ZenoniaProto] mount aura: shader missing, no aura"); return false; }
            return true;
        }

        /// <summary>Neutral particle material of mask `mask` (white body: the particle colour tints it).</summary>
        public static Material Particle(string mask, float coreWhite)
        {
            string key = "p|" + mask;
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            if (!Load()) return null;
            Texture2D t = Resources.Load<Texture2D>("Sprites/fx/light-skill/" + mask);
            if (t == null) { Debug.LogWarning("[ZenoniaProto] mount aura: mask " + mask + " missing"); return null; }
            t.wrapMode = TextureWrapMode.Clamp;
            m = new Material(particle) { name = "MountAura_" + mask };
            m.SetTexture("_MainTex", t);
            m.SetColor("_EmissionColor", new Color(0.32f, 0.32f, 0.3f, 1f));
            m.SetFloat("_CoreWhite", coreWhite);
            m.SetColor("_BodyColor", new Color(1f, 1f, 1f, 0.85f));
            Cache[key] = m;
            return m;
        }

        /// <summary>Ribbon material (lightning bolt / void trail): `body` = alpha-blended colour under the light, `glow` = additive tint.</summary>
        public static Material Ribbon(string name, Color body, Color glow, float coreWhite)
        {
            string key = "r|" + name;
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            if (!Load()) return null;
            m = new Material(LightSkillAssets.Trail) { name = "MountAura_" + name };
            m.SetColor("_BodyColor", body);
            m.SetColor("_EmissionColor", glow);
            m.SetFloat("_CoreWhite", coreWhite);
            m.SetFloat("_NoiseScroll", 6f);
            Cache[key] = m;
            return m;
        }
    }
}
