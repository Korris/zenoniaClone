using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 7 Thermal Overdrive / Nhiệt Băng Bạo Phá (Battlemage, spec skill 7, concept skill-vfx-preview-7-thermal-overdrive.png). SkillTable:
    /// Ground, 2.5-tile circle, ice half + fire half both at 1050 ms (slow 40 %); the impact time and radius are read from the Strike effects.
    ///  - 0-650 ms: left gauntlet charges ice (#63DFFF), right fire (#FF8D26); 450 ms the target ring opens on the gameplay radius;
    ///  - 650-1050 ms: two blasts (ice #9DEEFF / fire #FF9A32, 0.75 H, each with its trail) fly mirrored curves and meet on the point exactly at
    ///    the impact (WizardThermalOverdriveBolts);
    ///  - 1050 ms: white convergence core 1.2 H, a two-colour blast up to the radius (#FFDD94 / #A6EAFF), ice + fire shockwaves to the rim,
    ///    ice shards and embers out, own camera punch; 1050-2100 steam (#D5E9F0, alpha-blended) and a frost-scorch decal (#A8D9E9, 0.2) fade.
    /// </summary>
    public static class WizardThermalOverdriveFx
    {
        public static void Cast(SkillContext ctx)
        {
            SkillEffect strike = WizardLightSkills.Effect(ctx.Def, EffectKind.Strike);
            if (strike == null) return;
            float H = BattlemageLook.H, r = strike.Radius * ctx.Units, d = 2f * r, hit = strike.AtMs, launch = Mathf.Max(0f, hit - 400f), end = hit + 1050f;
            Vector2 centre = ctx.Ground ?? (ctx.Feet + ctx.Dir * strike.Range * ctx.Units);
            ClericLightLook.Pal ice = BattlemageLook.Cryo, fire = BattlemageLook.Blaze, gold = BattlemageLook.Star, steam = BattlemageLook.Steam;
            Vector2 fist = WizardGauntletChargeFx.PlayAt(ctx, ice, 0.65f, 16, true, fire, launch);
            float dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            var fx = ClericLightFx.Create("BmThermal", centre, null, end, dim);
            fx.Ground(BattlemageLook.M(ElementLightLook.FrostRing, ice, ClericLightLook.Role.Arc), launch - 200f, end, d / 0.955f, d / 0.955f, 0.8f, ClericLightFx.Squash, 0f, 6).Reveal(200f).Arc(3f, 0f, 2).Env(40f, 600f)
              .Ground(BattlemageLook.M(ElementLightLook.Snowflake, ice, ClericLightLook.Role.Glyph), launch - 200f, hit + 100f, d * 0.4f, d * 0.6f, 0.4f, ClericLightFx.Squash, 30f, 5).Env(100f, 100f).Kind(LayerKind.Detail)
              .Ground(SkillLightMaterials.Smoke("war-scorch", new ClericLightLook.Pal("BmFrostScorch", 0xA8D9E9, 0xE4F4F8, 0xFFFFFF, 0x5F8A99, Color.black), 0.2f), hit, end, d * 0.9f, d, 1f, ClericLightFx.Squash, 0f, 2).Env(30f, 700f)
              .Ground(BattlemageLook.Fill(gold), hit, hit + 600f, d * 0.5f, d * 1.05f, 1f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(ice), hit, hit + 330f, 0.3f * H, d / 0.78f, 0.95f, ClericLightFx.Squash, 0f, 9).Env(0f, 120f)
              .Ground(BattlemageLook.Ring(fire), hit + 60f, hit + 400f, 0.3f * H, d / 0.78f * 1.08f, 0.85f, ClericLightFx.Squash, 0f, 10).Env(0f, 140f)
              .Upright(BattlemageLook.Glyph(ElementLightLook.FireBurst, fire), ClericLightFx.Band.Over, false, hit, hit + 420f, 0.6f * H, d * 0.75f, 0.5f * H, d * 0.6f, 0.85f, new Vector2(0f, 8f), 2).Pop(150f)
              .Upright(BattlemageLook.Glyph(ElementLightLook.Snowflake, ice), ClericLightFx.Band.Over, false, hit + 20f, hit + 420f, 0.5f * H, d * 0.55f, 0.5f * H, d * 0.55f, 0.85f, new Vector2(0f, 8f), 3).Pop(150f)
              .Upright(BattlemageLook.Flash(gold), ClericLightFx.Band.Over, false, hit, hit + 260f, 0.4f * H, 1.2f * H * 2f, 0.4f * H, 1.2f * H * 2f, 0.95f, new Vector2(0f, 8f), 4);
            for (int i = 0; i < 5; i++)                                   // ice crystals thrown up round the core
            {
                Vector2 off = ClericLightFx.GroundRing(i * Mathf.PI * 0.4f + 0.3f, r * 0.45f);
                fx.Upright(BattlemageLook.Glyph(ElementLightLook.IceShard, BattlemageLook.Glacier), ClericLightFx.Band.Over, true, hit + 20f * i, hit + 650f, 0.18f * H, 0.26f * H, 0.2f * H, 0.75f * H, 0.9f, off + new Vector2(0f, -1f), 1)
                  .Floor().Turn((i - 2) * -15f).Pop(120f).Env(0f, 300f).Dissolve().Kind(i % 2 == 0 ? LayerKind.Main : LayerKind.Detail);
            }
            WizardLightSkills.Pulses(fx, ctx.Def.Id, hit, BattlemageLook.Flash(gold), 0.5f * H, 1.2f * H, new Vector2(0f, 10f), 0.65f);
            Color shard = ice.Light, ember = fire.Light, mist = BattlemageLook.A(steam.Main, 0.18f * 2.5f);
            Vector2 c8 = centre + new Vector2(0f, 8f);
            fx.At(hit, f => f.Ring(true, c8, 12, r * 2.2f, 2f, 3.2f, shard, 0.45f))
              .At(hit + 20f, f => f.Ring(true, c8, 12, r * 2f, 2f, 3f, ember, 0.45f))
              .At(hit + 80f, f => f.Puff(false, centre, 24, r * 0.8f, 10f, 3f, 5f, mist, 1.2f))
              .At(hit, f => WizardLightSkills.MonsterFlashes(centre, r, f.Dim, ice, ElementLightLook.Snowflake))
              .At(hit, f => WizardLightSkills.Punch(ctx, 0.24f, 45f));
            WizardThermalOverdriveBolts.Launch(fx, fist, centre, launch, hit, ice, fire);
        }
    }

    /// <summary>The two mirrored blasts of Thermal Overdrive (ice left, fire right) flying a fixed 400 ms curve from the fists to the point. Built once.</summary>
    public sealed class WizardThermalOverdriveBolts : MonoBehaviour
    {
        ClericLightFx fx;
        Transform a, b;
        TrailRenderer ta, tb;
        Vector2 from, to, bend;
        float t0, t1;

        public static void Launch(ClericLightFx fx, Vector2 from, Vector2 to, float t0, float t1, ClericLightLook.Pal ice, ClericLightLook.Pal fire)
        {
            var s = fx.gameObject.AddComponent<WizardThermalOverdriveBolts>();
            s.fx = fx; s.from = from; s.to = to; s.t0 = t0; s.t1 = t1;
            Vector2 dir = to - from;
            s.bend = new Vector2(-dir.y, dir.x).normalized * Mathf.Clamp(dir.magnitude * 0.22f, 8f, 22f);
            float H = BattlemageLook.H, own = fx.Own ? 1f : 0.6f;
            s.a = Head(fx.transform, ice, ElementLightLook.Snowflake, 0.75f * H, out s.ta, own);
            s.b = Head(fx.transform, fire, ElementLightLook.FireBurst, 0.75f * H, out s.tb, own);
        }

        static Transform Head(Transform parent, ClericLightLook.Pal p, string mask, float size, out TrailRenderer trail, float own)
        {
            var t = new GameObject("BmThermalHead").transform;
            t.SetParent(parent, false);
            MeshRenderer glow = LightSkillAssets.Quad(t, "Glow", BattlemageLook.Flash(p), false, FeelConfig.FxOrder - 12);
            glow.transform.localScale = new Vector3(size * 1.3f, size * 1.3f, 1f);
            LightSkillAssets.Set(glow, 0.85f * own);
            MeshRenderer head = LightSkillAssets.Quad(t, "Head", BattlemageLook.Glyph(mask, p), false, FeelConfig.FxOrder - 11);
            head.transform.localScale = new Vector3(size * 0.8f, size * 0.8f, 1f);
            LightSkillAssets.Set(head, 0.7f * own);
            trail = ClericAttackLightFx.MakeTrail(t, 0.5f * BattlemageLook.H, 0.28f, own, p);
            t.gameObject.SetActive(false);
            return t;
        }

        void Update()
        {
            float u = (fx.AgeMs - t0) / Mathf.Max(1f, t1 - t0);
            bool on = u >= 0f && u <= 1f && FeelConfig.FxOn;
            if (on && !a.gameObject.activeSelf) { Put(a, 0f, 1f); Put(b, 0f, -1f); a.gameObject.SetActive(true); b.gameObject.SetActive(true); ta.Clear(); tb.Clear(); }
            if (!on) { if (a.gameObject.activeSelf && u > 1f) { a.gameObject.SetActive(false); b.gameObject.SetActive(false); } return; }
            float e = u * u * (3f - 2f * u) * 0.4f + u * 0.6f;          // a little faster in the middle
            Put(a, e, 1f); Put(b, e, -1f);
            a.localRotation = b.localRotation = Quaternion.Euler(0f, 0f, fx.AgeMs * 0.5f);
        }

        void Put(Transform t, float u, float side)
        {
            Vector2 p = Vector2.Lerp(from, to, u) + bend * side * 4f * u * (1f - u);  // mirrored arcs meeting at the point
            float lift = Mathf.Lerp(10f, 6f, u);
            t.position = ClericLightFx.Deep ? ClericLightFx.PicturePoint(p, new Vector2(0f, lift)) : new Vector3(p.x, p.y + lift, 0f);
        }
    }
}
