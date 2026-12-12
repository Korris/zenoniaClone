using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill 2 Meteor Knuckle / Hỏa Tinh Quyền (Battlemage, spec skill 2, concept skill-vfx-preview-2-meteor-knuckle.png). The one fire skill
    /// (honey-orange, fire kept to the ball and the blast; never boss red). SkillTable: projectile released at 300 ms, 5.5 tiles at 10 tiles/s,
    /// explodes on contact or at the end of its range in a 1-tile circle, burn 3 s.
    ///  - 0-300 ms: orange charge on the fist (16 embers), flash at release;
    ///  - flight: fireball 0.8 H pointing along the flight (#FF721C) with a 5-point star core 0.4 H turning in it (#FFF0A3), a spiral second
    ///    trail (#FFB332) circling the main one, embers shed behind;
    ///  - blast (+0-450 ms) exactly on the impact radius: ground ring, warm pool, flame petals ~2 H, gold shockwave 0 -> radius, flash, embers,
    ///    a little soot; a scorch decal (#9B4727, alpha 0.22) fades over 600 ms;
    ///  - burn (+0-3000 ms): small flames 0.35 H over each monster caught, flaring on the 1 s ticks.
    /// </summary>
    public sealed class WizardMeteorKnuckleFx : BattlemageBoltArt
    {
        static readonly List<Vector2> Caught = new List<Vector2>(8);
        static float H { get { return BattlemageLook.H; } }
        readonly MeshRenderer star;
        float next;

        public static void Cast(SkillContext ctx) { WizardGauntletChargeFx.Play(ctx, BattlemageLook.Blaze, 0.55f, 16); }

        public WizardMeteorKnuckleFx(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir)
            : base(ctx, e, pos, dir, BattlemageLook.Blaze, ElementLightLook.FireHead, 0.8f * BattlemageLook.H, 0.8f * BattlemageLook.H,
                   1.15f * BattlemageLook.H, 0f, 0.5f * BattlemageLook.H, 0.18f, 0.22f * BattlemageLook.H, BattlemageLook.Star)
        {
            Host.Upright(BattlemageLook.Flash(Pal), ClericLightFx.Band.Over, false, 0f, 160f, 4f, 0.9f * H, 4f, 0.9f * H, 0.8f, Vector2.zero);
            // the star core rides with the head: a ClericLightFx layer can't follow the bolt, so it is a quad under the bolt root (via Host's child)
            star = Quad(Host.transform, "Star", BattlemageLook.Glyph(BattlemageLook.Star5, BattlemageLook.Star), 0.4f * H, 0.4f * H, -10);
            LightSkillAssets.Set(star, Own ? 0.95f : 0.6f);
        }

        protected override float HeadTurn { get { return 0f; } } // fire-head points +x

        protected override void OnTick(Vector2 at, Vector2 dir)
        {
            if (star != null)
            {
                star.transform.position = new Vector3(at.x + dir.x * 2f, at.y + dir.y * 2f, 0f);
                star.transform.localRotation = Quaternion.Euler(0f, 0f, Host.AgeMs * 0.3f);
                star.enabled = FeelConfig.FxOn;
            }
            if (Host.AgeMs < next) return;
            next = Host.AgeMs + 45f;                                     // embers shed behind the ball (~22 / s, LOD in Emit / Count)
            if (Host.Count(1) > 0)
                Host.Emit(Random.value < 0.35f, at - dir * 5f + Random.insideUnitCircle * 2.5f, -dir * 12f + new Vector2(0f, 10f), Random.Range(1.4f, 2.4f), Pal.Light, 0.35f);
        }

        protected override void OnEnd(Vector2 ground, Vector2 at, bool hit, bool blast)
        {
            if (star != null) star.enabled = false;
            Blast(ground);
        }

        void Blast(Vector2 pos)
        {
            float r = Mathf.Max(8f, Fx.ImpactRadius * Ctx.Units), d = 2f * r;
            Vector2 lift = new Vector2(0f, 7f);
            ClericLightLook.Pal p = Pal, gold = BattlemageLook.Star;
            var fx = ClericLightFx.Create("BmMeteorBlast", pos, null, 900f, Dim);
            fx.Ground(SkillLightMaterials.Smoke("war-scorch", p, 0.22f), 0f, 900f, d * 0.9f, d, 1f, ClericLightFx.Squash, 0f, 2).Env(30f, 600f)
              .Ground(BattlemageLook.Fill(p), 0f, 520f, d * 0.6f, d * 1.1f, 1f).Kind(LayerKind.Glow)
              .Ground(BattlemageLook.Ring(p), 20f, 460f, 8f, d / 0.78f, 0.9f, ClericLightFx.Squash, 0f, 9).Env(20f, 220f)
              .Ground(BattlemageLook.Ring(gold), 0f, 300f, 6f, d / 0.78f * 1.15f, 0.65f, ClericLightFx.Squash, 0f, 10)          // gold shockwave 0 -> radius
              .Upright(BattlemageLook.Glyph(ElementLightLook.FireBurst, p), ClericLightFx.Band.Over, false, 0f, 450f, 0.8f * H, 2f * H, 0.7f * H, 1.6f * H, 1f, lift, 1).Pop(160f)
              .Upright(BattlemageLook.Glyph(BattlemageLook.Star5, gold), ClericLightFx.Band.Over, false, 20f, 300f, 0.3f * H, 0.7f * H, 0.3f * H, 0.7f * H, 0.45f, lift, 2).Pop(120f).Kind(LayerKind.Detail)
              .Upright(BattlemageLook.Flash(p), ClericLightFx.Band.Over, false, 0f, 200f, 0.5f * H, 1.5f * H, 0.5f * H, 1.5f * H, 0.85f, lift, 3);
            WizardLightSkills.Pulses(fx, Ctx.Def.Id, 40f, BattlemageLook.Flash(p), 10f, 22f, lift, 0.65f);
            Color ember = p.Light, soot = ElementLightLook.Smoke;
            fx.At(10f, f => f.Ring(true, pos + lift, 16, r * 2.4f, 2f, 3.2f, ember, 0.45f))
              .At(30f, f => f.Ring(false, pos + lift, 10, r * 1.5f, 1.8f, 2.6f, BattlemageLook.A(p.Main, 0.9f), 0.5f))
              .At(60f, f => f.Puff(false, pos + lift, 6, r * 0.45f, 18f, 2.8f, 4f, soot, 0.75f));
            Burns(pos, r, Fx.Status.Ms > 0 ? Fx.Status.Ms : 3000);
            WizardLightSkills.Punch(Ctx, 0.18f, 35f);
        }

        /// <summary>Small flames over every monster in the blast for the burn's time, flaring at each 1 s tick (another player's cast: none).</summary>
        void Burns(Vector2 centre, float r, int ms)
        {
            if (ClericLightFx.TierOf(Dim) == FxTier.Far) return;
            Caught.Clear();
            foreach (Monster m in Monster.All)
                if (m != null && !m.IsDying && (m.Feet - centre).sqrMagnitude <= (r + 6f) * (r + 6f) && Caught.Count < 6) Caught.Add(m.Feet);
            ClericLightLook.Pal p = Pal;
            for (int i = 0; i < Caught.Count; i++)
            {
                var b = ClericLightFx.Create("BmBurn", Caught[i], null, ms, Dim);
                b.Upright(BattlemageLook.Glyph(ElementLightLook.FireBurst, p), ClericLightFx.Band.Over, true, 0f, ms, 0.3f * H, 0.35f * H, 0.3f * H, 0.35f * H, 0.7f, new Vector2(0f, 2f), 0).Env(120f, 300f);
                Color c = p.Light;
                for (int t = 1000; t <= ms; t += 1000)
                    b.At(t - 20, f => f.Puff(true, f.Anchor + new Vector2(0f, 8f), 4, 4f, 16f, 1.4f, 2.4f, c, 0.4f));
            }
        }
    }
}
