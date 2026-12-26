using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The maintained picture of BM06 Rune Ward (board BM06_Rune_Ward.png), laid every frame on the caster's feet by BattlemageRuneWardFx:
    ///  - phase 1 runes: three amethyst crystal runes (holy-diamond) orbiting the waist, far side behind the cat, near side in front;
    ///  - phase 2 bubble: faceted see-through amethyst sphere (hex-cells + soft rim) drawn BEHIND the body (never over the face, old VFX rule 3),
    ///    a gold equator belt, 3 gold 4-point stars orbiting along it, a gold star on top and one at the feet, a slow amethyst rune circle on the ground.
    /// Quads are built once under `parent` and only moved / faded (no per-frame allocation). Same placement as the old WizardAstralGuardFx
    /// (2.5D maps: ClericLightFx.PicturePoint billboards; the ground circle lies on the ground plane).
    /// </summary>
    sealed class BattlemageRuneWardBubble
    {
        readonly MeshRenderer[] runes = new MeshRenderer[3], stars = new MeshRenderer[3];
        readonly MeshRenderer facets, rim, belt, circle, crown, foot;
        readonly float k;

        static float H { get { return BattlemageLook.H; } }

        /// <param name="k">crowd LOD alpha scale (1 = own cast)</param>
        public BattlemageRuneWardBubble(Transform parent, float k)
        {
            this.k = k;
            ClericLightLook.Pal am = BattlemagePhaseStepFx.Amethyst, gold = BattlemageLook.Star;
            int o = FeelConfig.FxOrder;
            facets = LightSkillAssets.Quad(parent, "WardFacets", BattlemageLook.M(ElementLightLook.HexCells, am, ClericLightLook.Role.Line), false, o);
            rim = LightSkillAssets.Quad(parent, "WardRim", BattlemageLook.Ring(am), false, o);
            belt = LightSkillAssets.Quad(parent, "WardBelt", BattlemageLook.Ring(gold), false, o);
            circle = LightSkillAssets.Quad(parent, "WardCircle", BattlemageLook.M(ClericLightLook.RuneRing, am, ClericLightLook.Role.Line), false, o);
            Material star = BattlemageLook.Glyph(ClericLightLook.Star, gold), rune = BattlemageLook.Glyph(ClericLightLook.Diamond, am);
            crown = LightSkillAssets.Quad(parent, "WardCrown", star, false, o);
            foot = LightSkillAssets.Quad(parent, "WardFoot", star, false, o);
            for (int i = 0; i < 3; i++)
            {
                stars[i] = LightSkillAssets.Quad(parent, "WardStar" + i, star, false, o);
                runes[i] = LightSkillAssets.Quad(parent, "WardRune" + i, rune, false, o);
            }
            Lay(Vector2.zero, 0f, 0f, 1f, 0f, 1f, 0f);
        }

        /// <summary>
        /// Places everything round `feet` at cast age `ageMs`. runeV / runeR: rune visibility and orbit radius scale (phase 1, pulled in at the
        /// shield start); shieldV: bubble visibility; grow: bubble size scale (pop at the start, swell on release); ripple 0..1 just after a soaked hit.
        /// </summary>
        public void Lay(Vector2 feet, float ageMs, float runeV, float runeR, float shieldV, float grow, float ripple)
        {
            bool deep = ClericLightFx.Deep, fxOn = FeelConfig.FxOn;
            bool runesOn = fxOn && runeV > 0.001f, shieldOn = fxOn && shieldV > 0.001f;
            int back = GameConfig.OrderBase(feet.y) - 3, front = back + 12;
            Quaternion tilt = deep ? View25D.Tilt : Quaternion.identity;

            // runes: 300 deg / s round the waist, bobbing a little, spinning on themselves
            for (int i = 0; i < 3; i++)
            {
                float a = (ageMs * 0.3f + i * 120f) * Mathf.Deg2Rad;
                Vector2 off = new Vector2(Mathf.Cos(a) * 0.62f * H * runeR, 0.42f * H + Mathf.Sin(a) * 0.2f * H * runeR + Mathf.Sin(ageMs * 0.008f + i * 2f) * 0.04f * H);
                Place(runes[i], feet, off, deep, Mathf.Sin(a) > 0f ? back - 1 : front, runesOn, runeV * k * 0.95f);
                runes[i].transform.localScale = new Vector3(0.2f * H, 0.32f * H, 1f) * Mathf.Lerp(0.6f, 1f, runeV);
                runes[i].transform.rotation = tilt * Quaternion.Euler(0f, 0f, Mathf.Sin(ageMs * 0.006f + i) * 12f);
            }

            // ground rune circle: during both phases
            float circleV = Mathf.Max(runeV, shieldV);
            circle.transform.position = new Vector3(feet.x, feet.y, 0f);
            circle.transform.localScale = new Vector3(1.45f * H, 1.45f * H * (deep ? 1f : ClericLightFx.Squash), 1f) * Mathf.Lerp(0.7f, 1f, circleV);
            circle.transform.rotation = Quaternion.Euler(0f, 0f, ageMs * 0.025f);
            circle.sortingOrder = UltimateFx.GroundFxOrder + 5;
            circle.enabled = fxOn && circleV > 0.001f;
            if (circle.enabled) LightSkillAssets.Set(circle, 0.5f * circleV * k);

            // the bubble, behind the body
            Vector2 mid = new Vector2(0f, 0.56f * H);
            float g = grow, glow = 1f + 0.9f * ripple;
            Place(facets, feet, mid, deep, back, shieldOn, shieldV * k * 0.36f * glow);
            facets.transform.localScale = new Vector3(1.55f * H, 1.6f * H, 1f) * g;
            facets.transform.rotation = tilt;
            Place(rim, feet, mid, deep, back + 1, shieldOn, shieldV * k * 0.5f * glow);
            rim.transform.localScale = new Vector3(1.62f * H, 1.67f * H, 1f) * g;
            rim.transform.rotation = tilt;
            Vector2 eq = new Vector2(0f, 0.42f * H);
            Place(belt, feet, eq, deep, back + 2, shieldOn, shieldV * k * 0.7f);
            belt.transform.localScale = new Vector3(1.85f * H * g, 0.42f * H * g, 1f);
            belt.transform.rotation = tilt;

            // gold stars: 3 along the belt (70 deg / s), one on top, one at the feet (in front, below the face)
            for (int i = 0; i < 3; i++)
            {
                float a = (ageMs * 0.07f + i * 120f) * Mathf.Deg2Rad;
                Vector2 off = new Vector2(Mathf.Cos(a) * 0.9f * H * g, eq.y + Mathf.Sin(a) * 0.2f * H * g);
                Place(stars[i], feet, off, deep, Mathf.Sin(a) > 0f ? back - 1 : front, shieldOn, shieldV * k * 0.95f);
                stars[i].transform.localScale = new Vector3(0.22f * H, 0.22f * H, 1f) * (1f + 0.12f * Mathf.Sin(ageMs * 0.01f + i * 2f));
                stars[i].transform.rotation = tilt * Quaternion.Euler(0f, 0f, ageMs * 0.05f + i * 30f);
            }
            float twinkle = 1f + 0.15f * Mathf.Sin(ageMs * 0.007f);
            Place(crown, feet, new Vector2(0f, mid.y + 0.86f * H * g), deep, back - 1, shieldOn, shieldV * k * 0.9f);
            crown.transform.localScale = new Vector3(0.3f * H, 0.3f * H, 1f) * twinkle;
            crown.transform.rotation = tilt;
            Place(foot, feet, new Vector2(0f, 0.02f * H), deep, front + 1, shieldOn, shieldV * k * 0.9f);
            foot.transform.localScale = new Vector3(0.3f * H, 0.3f * H, 1f) * (2f - twinkle);
            foot.transform.rotation = tilt;
        }

        static void Place(MeshRenderer r, Vector2 feet, Vector2 off, bool deep, int order, bool on, float alpha)
        {
            r.transform.position = deep ? ClericLightFx.PicturePoint(feet, off) : new Vector3(feet.x + off.x, feet.y + off.y, 0f);
            r.sortingOrder = order;
            r.enabled = on;
            if (on) LightSkillAssets.Set(r, alpha);
        }
    }
}
