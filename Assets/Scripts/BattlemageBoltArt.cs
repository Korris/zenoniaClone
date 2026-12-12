using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared flying picture of the Battlemage skill projectiles (Cryo Punch, Meteor Knuckle, Glacier Breaker; 09/12/2026), drawn on the real SkillBolt
    /// flight (SkillBoltArt) so the head is always where the hit box is and every impact lands with its damage (docs/sprite-rules.md VFX rule 1):
    /// a glow quad (soft outline, alpha body + small additive core), a head quad turned along the flight (or spinning), an optional inner core and
    /// one or two LightTrail ribbons; the skill file adds its own muzzle / impact layers through the hooks. Built once per cast, nothing allocated per
    /// frame. Another player's bolt: head dimmed, no second trail, particles thinned by ClericLightFx's LOD (rule 12).
    /// </summary>
    public abstract class BattlemageBoltArt : ISkillBoltArt
    {
        protected const float Lift = 4f;   // SkillBolt flies at feet + 6: the head sits at chest height
        protected readonly SkillContext Ctx;
        protected readonly SkillEffect Fx;
        protected readonly ClericLightLook.Pal Pal;
        protected readonly ClericLightFx Host;  // muzzle layers + particle emitter of this flight (map change clears it with the picture)
        protected readonly float Dim;
        protected readonly bool Own;
        readonly Transform root, spinner;
        readonly MeshRenderer head, glow, core;
        readonly TrailRenderer trail, trail2;
        readonly bool turnHead;
        readonly float spinDeg;
        float spin;

        /// <summary>`headMask` points UP in its texture (turned so up = flight direction); spinDeg != 0: it spins instead. trail2W > 0: a second
        /// ribbon circling the head (spiral trail).</summary>
        protected BattlemageBoltArt(SkillContext ctx, SkillEffect e, Vector2 pos, Vector2 dir, ClericLightLook.Pal pal, string headMask, float headW, float headH,
            float glowD, float coreD, float trailW, float trailS, float trail2W = 0f, ClericLightLook.Pal trail2Pal = null, float spinDegPerSec = 0f)
        {
            Ctx = ctx; Fx = e; Pal = pal; turnHead = spinDegPerSec == 0f; spinDeg = spinDegPerSec;
            Dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            Own = Dim >= 0.99f;
            Vector2 at = pos + new Vector2(0f, Lift);
            float flight = e.Range * ctx.Units / Mathf.Max(1f, e.Speed * ctx.Units) * 1000f;
            Host = ClericLightFx.Create("BmBoltHost", at, null, flight + 500f, Dim);
            root = new GameObject("BmBoltLight").transform;
            root.SetParent(Host.transform, false);
            root.position = new Vector3(at.x, at.y, 0f);
            float a = Own ? 1f : Dim >= 0.6f ? 0.85f : 0.6f;
            glow = Quad(root, "Glow", BattlemageLook.Flash(pal), glowD, glowD, -13);
            head = Quad(root, "Head", BattlemageLook.Glyph(headMask, pal), headW, headH, -12);
            core = coreD > 0f ? Quad(root, "Core", BattlemageLook.Flash(pal), coreD, coreD, -11) : null;
            LightSkillAssets.Set(glow, a * 0.55f);
            LightSkillAssets.Set(head, a);
            if (core != null) LightSkillAssets.Set(core, a * 0.8f);
            if (Dim >= 0.6f)
            {
                trail = ClericAttackLightFx.MakeTrail(root, trailW * (Own ? 1f : 0.7f), trailS, Own ? 1f : 0.6f, pal);
                trail.Clear();
                if (trail2W > 0f && Own)
                {
                    spinner = new GameObject("Spiral").transform;
                    spinner.SetParent(root, false);
                    trail2 = ClericAttackLightFx.MakeTrail(spinner, trail2W, trailS * 1.2f, 0.9f, trail2Pal ?? pal);
                    trail2.Clear();
                }
            }
            spin = Random.value * 360f;
        }

        protected static MeshRenderer Quad(Transform parent, string name, Material m, float w, float h, int order)
        {
            MeshRenderer r = LightSkillAssets.Quad(parent, name, m, false, FeelConfig.FxOrder + order);
            r.transform.localScale = new Vector3(w, h, 1f);
            return r;
        }

        public void Tick(Vector2 pos, Vector2 dir)
        {
            if (root == null) return;
            Vector2 at = pos + new Vector2(0f, Lift);
            root.position = new Vector3(at.x, at.y, 0f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, dt = GameClock.Dt;
            if (turnHead) head.transform.localRotation = Quaternion.Euler(0f, 0f, angle + HeadTurn);
            else { spin += dt * spinDeg; head.transform.localRotation = Quaternion.Euler(0f, 0f, spin); }
            if (spinner != null)
            {
                float s = Host.AgeMs * 0.02f;                      // the second ribbon circles the head: a spiral behind it
                Vector2 side = new Vector2(-dir.y, dir.x) * Mathf.Sin(s) * 4f;
                spinner.localPosition = new Vector3(side.x, side.y + Mathf.Cos(s) * 2f, 0f);
            }
            bool on = FeelConfig.FxOn;
            head.enabled = glow.enabled = on;
            if (core != null) core.enabled = on;
            if (trail != null) trail.emitting = on;
            if (trail2 != null) trail2.emitting = on;
            OnTick(at, dir);
        }

        public void Hit(Vector2 at) { if (Fx.Pierce) OnPierce(at + new Vector2(0f, Lift)); }

        public void End(Vector2 pos, bool hit, bool blast)
        {
            if (root == null) return;
            OnEnd(pos, pos + new Vector2(0f, Lift), hit, blast);
            head.enabled = glow.enabled = false;
            if (core != null) core.enabled = false;
            if (trail != null) trail.emitting = false;
            if (trail2 != null) trail2.emitting = false;
            Object.Destroy(root.gameObject, 0.35f); // the trails fade out behind the last point
        }

        /// <summary>Turn of the head mask relative to the flight: -90 for masks pointing up (fist knuckles, ice shard), 0 for masks pointing right (fire head).</summary>
        protected virtual float HeadTurn { get { return -90f; } }

        /// <summary>Every frame of the flight (`at` = head, picture height): embers, side sparks.</summary>
        protected virtual void OnTick(Vector2 at, Vector2 dir) { }

        /// <summary>A piercing bolt passed a monster at `at`.</summary>
        protected virtual void OnPierce(Vector2 at) { }

        /// <summary>Flight over: `ground` = the bolt's ground point, `at` = head height.</summary>
        protected abstract void OnEnd(Vector2 ground, Vector2 at, bool hit, bool blast);
    }
}
