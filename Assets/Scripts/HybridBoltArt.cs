using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Flying picture of a skill projectile built with the hybrid FX kit (09/12/2026 rule: sprite + trail + particle), drawn on the real SkillBolt
    /// flight (SkillBoltArt) so the head is always on the hit box and the impact lands with the damage (VFX rule 1):
    ///  - head = a PAINTED sprite cell (HybridFxAssets.Cell) standing on the picture plane, turned along the flight as seen on screen (any camera),
    ///    over a soft glow sprite, with a small breathing pulse;
    ///  - ribbon = a TrailRenderer skinned with a painted strip (HybridRibbonTrail);
    ///  - the skill file sheds its particles (HybridFxEmitter, painted cells) in OnTick and builds the impact / aftermath in OnEnd.
    /// Host = a ClericLightFx that owns the emitters (crowd LOD by its dim, cleared on a map change). Another player's bolt: dimmer head,
    /// thinner ribbon, a fifth of the particles; strangers: no ribbon (rule 12).
    /// </summary>
    public abstract class HybridBoltArt : ISkillBoltArt
    {
        protected const float Lift = 4f;   // SkillBolt flies at feet + 6: the head sits at chest height (same as BattlemageBoltArt)
        protected readonly SkillContext Ctx;
        protected readonly SkillEffect Fx;
        protected readonly ClericLightFx Host;
        protected readonly float Dim;
        protected readonly bool Own;
        readonly Transform root;
        readonly MeshRenderer head, glow;
        readonly TrailRenderer ribbon;
        readonly float headW, headH, glowD, headA;

        /// <summary>`headMat` points RIGHT in its cell (+x = the flight); glowMat may be null; strip may be null (no ribbon).</summary>
        protected HybridBoltArt(SkillContext ctx, SkillEffect e, Vector2 pos, Material headMat, float headW, float headH, Material glowMat, float glowD,
            Material strip, float trailW, float trailS, Color trailHead, Color trailTail)
        {
            Ctx = ctx; Fx = e; this.headW = headW; this.headH = headH; this.glowD = glowD;
            Dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            Own = Dim >= 0.99f;
            float flight = e.Range * ctx.Units / Mathf.Max(1f, e.Speed * ctx.Units) * 1000f;
            Host = ClericLightFx.Create("HybridBoltHost", pos, null, flight + 1200f, Dim);
            root = new GameObject("HybridBolt").transform;
            root.SetParent(Host.transform, false);
            root.position = HybridFxAssets.Point(pos, new Vector2(0f, Lift));
            headA = Own ? 1f : Dim >= 0.6f ? 0.85f : 0.6f;
            if (glowMat != null) { glow = LightSkillAssets.Quad(root, "Glow", glowMat, false, FeelConfig.FxOrder - 13); LightSkillAssets.Set(glow, headA * 0.7f); }
            head = LightSkillAssets.Quad(root, "Head", headMat, false, FeelConfig.FxOrder - 12);
            LightSkillAssets.Set(head, headA);
            ribbon = HybridRibbonTrail.Make(root, strip, trailW, trailS, trailHead, trailTail, Host.Lod);
        }

        public void Tick(Vector2 pos, Vector2 dir)
        {
            if (root == null) return;
            root.position = HybridFxAssets.Point(pos, new Vector2(0f, Lift));
            float angle = HybridFxAssets.ScreenAngle(pos, dir), pulse = 1f + 0.06f * Mathf.Sin(Host.AgeMs * 0.03f);
            head.transform.rotation = HybridFxAssets.Billboard(angle);
            float up = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f ? -1f : 1f;       // flying left: mirror instead of turning the painting upside down
            head.transform.localScale = new Vector3(headW * pulse, headH * pulse * up, 1f);
            bool on = FeelConfig.FxOn;
            head.enabled = on;
            if (glow != null)
            {
                glow.enabled = on;
                glow.transform.rotation = HybridFxAssets.Billboard(Host.AgeMs * 0.2f);
                glow.transform.localScale = new Vector3(glowD * pulse, glowD * pulse, 1f);
            }
            if (ribbon != null) ribbon.emitting = on;
            OnTick(pos, dir, angle);
        }

        public void Hit(Vector2 at) { if (Fx.Pierce) OnPierce(at); }

        public void End(Vector2 pos, bool hit, bool blast)
        {
            if (root == null) return;
            OnEnd(pos, hit, blast);
            head.enabled = false;
            if (glow != null) glow.enabled = false;
            if (ribbon != null) ribbon.emitting = false;
            Object.Destroy(root.gameObject, 0.45f); // the ribbon fades out behind the last point
        }

        /// <summary>Every frame of the flight: `pos` = the bolt's ground point, `screenDeg` = the flight's angle on screen.</summary>
        protected virtual void OnTick(Vector2 pos, Vector2 dir, float screenDeg) { }

        protected virtual void OnPierce(Vector2 at) { }

        /// <summary>Flight over at ground point `pos`.</summary>
        protected abstract void OnEnd(Vector2 pos, bool hit, bool blast);
    }
}
