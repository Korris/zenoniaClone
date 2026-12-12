using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Palettes, masks and sizes of the Battlemage light FX (Wizard class, 09/12/2026; spec docs/reference/wizard-redesign/battlemage-skill-set-chatgpt.txt,
    /// concepts skill-vfx-preview-*.png). Built on the Cleric / element toolkit (ClericLightFx timeline, role materials): every shape is an alpha-blended
    /// body with a darker rim of its own hue and a small additive core, so it still reads on snow and on bright sand (docs/sprite-rules.md Sổ lỗi
    /// 2026-11-19 / 11-20). Spec hex colours: Main = the layer colour of the spec, Rim = a darker step of it (not in the spec: needed on bright maps; ice rims lean TEAL, a pure blue rim turns violet over sand: Sổ lỗi 09/12/2026).
    /// </summary>
    public static class BattlemageLook
    {
        /// <summary>H of the spec = the hero's height in world units.</summary>
        public const float H = HeroLayeredSet.BodyUnits;

        public static readonly ClericLightLook.Pal Cryo = new ClericLightLook.Pal("BmCryo", 0x57CFFF, 0xBDF5FF, 0xF2FBFF, 0x2C86A6, new Color(0.03f, 0.13f, 0.2f));
        public static readonly ClericLightLook.Pal Glacier = new ClericLightLook.Pal("BmGlacier", 0x68CFFF, 0xE9FBFF, 0xFFFFFF, 0x2A7FA8, new Color(0.04f, 0.13f, 0.22f));
        public static readonly ClericLightLook.Pal IceBlock = new ClericLightLook.Pal("BmIceBlock", 0x478BCB, 0xC9F7FF, 0xFFFFFF, 0x2A5F96, new Color(0.03f, 0.1f, 0.2f)); // Stellar Zero ice blocks (review 09/12)
        public static readonly ClericLightLook.Pal Frost = new ClericLightLook.Pal("BmFrost", 0x78D9FF, 0xC5F4FF, 0xFFFFFF, 0x2F86A0, new Color(0.03f, 0.12f, 0.17f));
        public static readonly ClericLightLook.Pal Blaze = new ClericLightLook.Pal("BmBlaze", 0xF5741F, 0xFFC24A, 0xFFF0A3, 0x7A2E12, new Color(0.2f, 0.08f, 0.01f));
        public static readonly ClericLightLook.Pal Star = new ClericLightLook.Pal("BmStar", 0xFFD36A, 0xFFF0B3, 0xFFFBE8, 0xA2741E, new Color(0.16f, 0.12f, 0.03f));
        public static readonly ClericLightLook.Pal Guard = new ClericLightLook.Pal("BmGuard", 0x91A8FF, 0xBFEFFF, 0xDDF7FF, 0x5A48B0, new Color(0.08f, 0.08f, 0.2f));
        public static readonly ClericLightLook.Pal Astral = new ClericLightLook.Pal("BmAstral", 0xA78BFF, 0xDCD0FF, 0xFFFFFF, 0x5B43B5, new Color(0.1f, 0.07f, 0.2f));
        public static readonly ClericLightLook.Pal Steam = new ClericLightLook.Pal("BmSteam", 0xD5E9F0, 0xF2F8FA, 0xFFFFFF, 0x8FA9B4, new Color(0.05f, 0.06f, 0.07f));

        // Masks: the Battlemage's own (Tools/light_skill_textures_battlemage.py), the element set, the Warrior ground set
        public const string Fist = "bm-fist", Star5 = "bm-star5", Crack = "war-crack", Shock = "war-shock";

        /// <summary>Any light-skill mask drawn in `p` as `role`: element masks through ElementLightLook, every other one through SkillLightMaterials.</summary>
        public static Material M(string mask, ClericLightLook.Pal p, ClericLightLook.Role role)
        {
            switch (mask)
            {
                case Fist: case Star5: case Crack: case Shock: return SkillLightMaterials.M(mask, p, role);
                default: return ElementLightLook.M(mask, p, role);
            }
        }

        public static Material Flash(ClericLightLook.Pal p) { return M(ClericLightLook.Core, p, ClericLightLook.Role.Flash); }
        public static Material Fill(ClericLightLook.Pal p) { return M(ClericLightLook.Band, p, ClericLightLook.Role.Fill); }
        public static Material Ring(ClericLightLook.Pal p) { return M(ClericLightLook.Band, p, ClericLightLook.Role.Line); }
        public static Material Glyph(string mask, ClericLightLook.Pal p) { return M(mask, p, ClericLightLook.Role.Glyph); }

        public static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

        /// <summary>Unit vector of `deg` degrees.</summary>
        public static Vector2 Dir(float deg) { float r = deg * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(r), Mathf.Sin(r)); }

        /// <summary>`n` particles drawn IN to `at` from a ring of radius `r` within `ms` (charge into a gauntlet).</summary>
        public static void Converge(ClericLightFx f, Vector2 at, int n, float r, float ms, float sizeMin, float sizeMax, Color c, bool sparkle)
        {
            n = f.Count(n);
            float life = ms / 1000f, a0 = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i * Mathf.PI * 2f / n;
                Vector2 off = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * r * Random.Range(0.75f, 1.1f);
                f.Emit(sparkle && i % 2 == 0, at + off, -off / life, Random.Range(sizeMin, sizeMax), c, life);
            }
        }
    }
}
