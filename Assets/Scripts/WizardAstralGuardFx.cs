using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 5 Astral Guard / Hộ Thuẫn Tinh Tú (Battlemage, spec skill 5, concept skill-vfx-preview-5-astral-guard.png). SkillTable: self shield of
    /// 25 % max HP for 8000 ms, granted at 300 ms (the cast's Buff AtMs).
    ///  - Cast 0-300 ms: violet-cyan charge, both gauntlets crossed at the chest; 250-300 ms a star flash (#FFF3BA, 1.3 H) and the shield opens;
    ///  - Maintained (follows the hero): a see-through bubble 1.5 x 1.6 H BEHIND the body (#91A8FF surface, cyan rim #9FEFFF: never over the
    ///    face, old VFX rule 3), a ground ring 0.65 H (#9E90FF, alpha 0.35) and 3 gold stars (#FFE399, 0.15 H) orbiting at 60 deg / s, far
    ///    side behind the hero, near side in front;
    ///  - every hit soaked: the bubble flashes for 180 ms (ripple); broken early: 12 shards + flash, 300 ms; time out: fade 250 ms.
    /// Shield time: the real buff where this process knows it (authority / own client hero, HeroBuffs), else the full 8 s. Quads built once, moved
    /// each frame (no per-frame allocation).
    /// </summary>
    public sealed class WizardAstralGuardFx : MonoBehaviour
    {
        const float RippleMs = 180f, FadeMs = 250f, BreakSlackMs = 120f;
        static readonly List<BuffView> Views = new List<BuffView>(6);
        static readonly Dictionary<HeroController, WizardAstralGuardFx> Live = new Dictionary<HeroController, WizardAstralGuardFx>();
        HeroController hero;
        ClericLightFx fx;
        MeshRenderer bubble, rim, ring;
        readonly MeshRenderer[] stars = new MeshRenderer[3];
        byte source;
        float startMs, durMs, age, lastLeft = -1f, lastAmount = -1f, lastHp, hitAt = -1e6f, fade = 1f, k = 1f;
        bool ended;

        static float H { get { return BattlemageLook.H; } }

        public static void Cast(SkillContext ctx)
        {
            SkillEffect buff = WizardLightSkills.Effect(ctx.Def, EffectKind.Buff);
            HeroController h = ctx.Body.Hero;
            if (buff == null || h == null) return;
            WizardAstralGuardFx old;
            if (Live.TryGetValue(h, out old) && old != null) Destroy(old.gameObject); // a recast replaces the shield (spec: no stacking)
            WizardGauntletChargeFx.Play(ctx, BattlemageLook.Guard, 0.45f, 10, true, BattlemageLook.Astral);
            float dim = ClericLightFx.DimFor(h, h), t = buff.AtMs;
            var fx = ClericLightFx.Create("BmAstralGuard", h.Position, h, t + buff.Buff.Ms + 600f, dim);
            Vector2 chest = new Vector2(0f, 0.5f * H);
            fx.Upright(BattlemageLook.Glyph(BattlemageLook.Star5, BattlemageLook.Star), ClericLightFx.Band.Behind, false, t - 50f, t + 260f, 0.4f * H, 1.3f * H, 0.4f * H, 1.3f * H, 0.6f, chest, -2).Pop(120f) // behind the body: never over the face
              .Upright(BattlemageLook.Flash(BattlemageLook.Star), ClericLightFx.Band.Behind, false, t - 50f, t + 200f, 0.3f * H, 1.1f * H, 0.3f * H, 1.1f * H, 0.6f, chest, -1)
              .Ground(BattlemageLook.M(ClericLightLook.Hexagon, BattlemageLook.Guard, ClericLightLook.Role.Line), t - 100f, t + 700f, 1.0f * H, 1.4f * H, 0.85f, ClericLightFx.Squash, 20f, 5).Reveal(200f).Env(30f, 300f);
            Color mote = BattlemageLook.A(BattlemageLook.Guard.Light, 0.9f);
            fx.At(t, f => ClericBlessingLightFx.SideSparks(f, 8, mote, 0.55f));
            var s = fx.gameObject.AddComponent<WizardAstralGuardFx>();
            s.hero = h; s.fx = fx; s.startMs = t; s.durMs = buff.Buff.Ms; s.lastHp = h.Hp;
            s.source = BuffSource.Pack(ctx.Def.Class, ctx.Def.Index);
            s.k = dim >= 0.99f ? 1f : dim >= 0.6f ? 0.8f : 0.55f;
            s.Build();
            Live[h] = s;
        }

        void Build()
        {
            int o = FeelConfig.FxOrder;
            bubble = LightSkillAssets.Quad(transform, "Bubble", BattlemageLook.M(ElementLightLook.HexCells, BattlemageLook.Guard, ClericLightLook.Role.Line), false, o);
            rim = LightSkillAssets.Quad(transform, "Rim", BattlemageLook.M(ClericLightLook.Band, BattlemageLook.Cryo, ClericLightLook.Role.Line), false, o);
            ring = LightSkillAssets.Quad(transform, "Ring", BattlemageLook.M(ClericLightLook.RuneRing, BattlemageLook.Astral, ClericLightLook.Role.Line), false, o);
            for (int i = 0; i < 3; i++) stars[i] = LightSkillAssets.Quad(transform, "Star" + i, BattlemageLook.Glyph(BattlemageLook.Star5, BattlemageLook.Star), false, o);
            bubble.transform.localScale = new Vector3(1.5f * H, 1.6f * H, 1f);
            rim.transform.localScale = new Vector3(1.55f * H, 1.65f * H, 1f);
            for (int i = 0; i < 3; i++) stars[i].transform.localScale = new Vector3(0.15f * H, 0.15f * H, 1f) * 1.6f;
            Lay(0f);
        }

        void OnDestroy()
        {
            WizardAstralGuardFx s;
            if ((object)hero != null && Live.TryGetValue(hero, out s) && s == this) Live.Remove(hero);
        }

        float LeftMs()
        {
            if (hero == null || hero.IsDead) return 0f;
            float own = durMs - (age - startMs);
            if (NetMode.IsClient && hero != LocalPlayer.Hero) return Mathf.Max(0f, own);
            HeroBuffs.ActiveFor(hero, Views);
            for (int i = 0; i < Views.Count; i++) if (Views[i].Source == source && Views[i].Kind == BuffKind.Shield && Views[i].LeftMs > 0f) return Views[i].LeftMs;
            return age - startMs < 250f ? own : 0f; // the buff lands on its frame; a client's SelfState list may lag a little
        }

        void Update()
        {
            if (hero == null) { Destroy(gameObject); return; }
            age += GameClock.Dt * 1000f;
            if (age < startMs) { Lay(0f); return; }
            float left = LeftMs();
            if (left <= 0f)
            {
                if (!ended && lastLeft > BreakSlackMs && !hero.IsDead) Break();
                ended = true;
                fade = Mathf.MoveTowards(fade, 0f, GameClock.Dt * 1000f / FadeMs);
                if (fade <= 0.001f) { Destroy(gameObject); return; }
            }
            lastLeft = left;
            bool soaked = false;
            if (!NetMode.IsClient)
            {
                float amount = left > 0f ? HeroBuffs.For(hero).ShieldLeft : 0f;
                soaked = lastAmount > 0f && amount > 0f && amount < lastAmount - 0.5f;
                lastAmount = amount;
            }
            if ((hero.Hp < lastHp - 0.5f || soaked) && age - hitAt > RippleMs) hitAt = age;
            lastHp = hero.Hp;
        }

        void LateUpdate() { if (hero != null) Lay(age < startMs ? 0f : Mathf.Clamp01((age - startMs) / 200f) * fade); }

        /// <summary>Places the maintained quads round the hero at visibility `v` (0..1).</summary>
        void Lay(float v)
        {
            Vector2 feet = hero != null ? hero.Position : Vector2.zero;
            bool deep = ClericLightFx.Deep, on = v > 0.001f && FeelConfig.FxOn;
            int back = GameConfig.OrderBase(feet.y) - 3, front = back + 12;
            float ripple = age - hitAt < RippleMs ? 1f - (age - hitAt) / RippleMs : 0f;
            Place(bubble, feet, new Vector2(0f, 0.55f * H), deep, false, back, on, v * k * (0.45f + 0.4f * ripple));
            Place(rim, feet, new Vector2(0f, 0.55f * H), deep, false, back + 1, on, v * k * (0.5f + 0.45f * ripple));
            ring.transform.position = new Vector3(feet.x, feet.y, 0f);
            ring.transform.localScale = new Vector3(1.3f * H, 1.3f * H * (deep ? 1f : ClericLightFx.Squash), 1f);
            ring.transform.rotation = Quaternion.Euler(0f, 0f, age * 0.03f);
            ring.sortingOrder = UltimateFx.GroundFxOrder + 5;
            ring.enabled = on; LightSkillAssets.Set(ring, 0.35f * v * k);
            for (int i = 0; i < 3; i++)
            {
                float a = (age * 0.06f + i * 120f) * Mathf.Deg2Rad;              // 60 deg / s
                Vector2 off = new Vector2(Mathf.Cos(a) * 0.62f * H, 0.55f * H + Mathf.Sin(a) * 0.22f * H);
                Place(stars[i], feet, off, deep, true, Mathf.Sin(a) > 0f ? back - 1 : front, on, v * k * 0.95f);
                stars[i].transform.rotation = (deep ? View25D.Tilt : Quaternion.identity) * Quaternion.Euler(0f, 0f, age * 0.12f + i * 40f);
            }
        }

        static void Place(MeshRenderer r, Vector2 feet, Vector2 off, bool deep, bool keepRot, int order, bool on, float alpha)
        {
            r.transform.position = deep ? ClericLightFx.PicturePoint(feet, off) : new Vector3(feet.x + off.x, feet.y + off.y, 0f);
            if (!keepRot) r.transform.rotation = deep ? View25D.Tilt : Quaternion.identity;
            r.sortingOrder = order;
            r.enabled = on;
            if (on) LightSkillAssets.Set(r, alpha);
        }

        /// <summary>The shield broke early: 12 shards + flash (300 ms).</summary>
        void Break()
        {
            float t = fx.AgeMs;
            Vector2 chest = new Vector2(0f, 0.55f * H);
            fx.Upright(BattlemageLook.M(ElementLightLook.HexCells, BattlemageLook.Guard, ClericLightLook.Role.Line), ClericLightFx.Band.Behind, false, t, t + 300f, 1.5f * H, 2.1f * H, 1.6f * H, 2.2f * H, 0.8f, chest, -1).Dissolve()
              .Upright(BattlemageLook.Flash(BattlemageLook.Guard), ClericLightFx.Band.Behind, false, t, t + 160f, 0.4f * H, 1f * H, 0.4f * H, 1f * H, 0.75f, chest, 1);
            Color shard = BattlemageLook.Guard.Light;
            Vector2 at = hero.Position + chest;
            fx.At(t, f => f.Ring(true, at, 12, 2.2f * H, 1.6f, 2.8f, shard, 0.35f));
        }
    }
}
