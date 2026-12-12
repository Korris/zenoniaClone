using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Battlemage basic attack: the 4-hit gauntlet combo (09/12/2026, option D, docs/reference/wizard-redesign/attack-vfx-preview-D-gauntlets.png),
    /// RO3 rule (shader quads + particles + mesh trail, no painted frames). Bolt numbers are ComboConfigs' (speed, reach, hit box, punch reach, slam
    /// radius 40). Ice-cyan (BattlemageLook.Cryo), smaller than the skills (spec: "đánh thường sử dụng chưởng băng nhỏ").
    ///  - hits 1-3: a small round ice fist leaving the punching hand (0.4 / 0.5 / 0.65 H) turned along the flight + cyan trail; hit: ice burst
    ///    (flash, crystal fan, shards), bigger each hit, hit 3 with a larger crystal breaking;
    ///  - hit 4 (10/12/2026, "Glacial Breakwave"): an ice wave flying straight ahead, piercing every monster on its line (ComboConfigs WaveSprite,
    ///    BoltDef.Pierce); drawn by WizardAttackHybridFx (the old RO3 ground slam is gone; without the painted textures the wave is a big fist head).
    /// Muzzle: flash + sparkles at the fist (HeroFx.CastTipFor). Crowd: another player's punch = head only, its hit one small flash (rule 12).
    /// </summary>
    public static class WizardAttackLightFx
    {
        public enum Shot { Punch1, Punch2, Punch3, Wave }

        static ClericLightLook.Pal P { get { return BattlemageLook.Cryo; } }
        static float H { get { return BattlemageLook.H; } }

        public static bool Active { get { return ElementLightLook.Active; } }

        public static Shot ShotFor(BoltDef bolt)
        {
            if (bolt.Pierce) return Shot.Wave;
            if (bolt.Sprite == ComboConfigs.PunchSprite3) return Shot.Punch3;
            if (bolt.Sprite == ComboConfigs.PunchSprite2) return Shot.Punch2;
            return Shot.Punch1;
        }

        static float SizeOf(Shot s) { return s == Shot.Wave ? 0.9f : 0.5f; }  // 10/12: hits 1-3 one size (hit 2)

        static bool Own(HeroController shooter) { HeroController me = LocalPlayer.Hero; return me == null || shooter == null || shooter == me; }

        /// <summary>The flying picture of one combo punch (lives on the pooled ComboProjectile, reused bolt after bolt).</summary>
        public sealed class Rig
        {
            readonly Transform root;
            readonly MeshRenderer head, glow;
            readonly TrailRenderer trail;
            Shot shot;
            Vector2 last;
            readonly WizardAttackHybridFx.Rig hybrid; // painted look (09/12/2026) when its textures are in the build

            public Rig(Transform parent)
            {
                if (WizardAttackHybridFx.Ready) { hybrid = new WizardAttackHybridFx.Rig(parent); return; }
                root = new GameObject("BmPunchLight").transform;
                root.SetParent(parent, false);
                glow = LightSkillAssets.Quad(root, "Glow", BattlemageLook.Flash(P), false, FeelConfig.FxOrder - 13);
                head = LightSkillAssets.Quad(root, "Head", BattlemageLook.Glyph(BattlemageLook.Fist, P), false, FeelConfig.FxOrder - 12);
                trail = ClericAttackLightFx.MakeTrail(root, 3f, 0.1f, 1f, P);
                root.gameObject.SetActive(false);
            }

            public void Begin(Vector2 at, Shot s, bool isOwn)
            {
                if (hybrid != null) { hybrid.Begin(at, s, isOwn); return; }
                shot = s;
                root.position = new Vector3(at.x, at.y, 0f);                      // before activating: the ribbon must not streak in from the last bolt's end
                last = at;
                float k = isOwn ? 1f : 0.8f, size = SizeOf(s) * H * k;
                head.transform.localScale = new Vector3(size, size, 1f);
                glow.transform.localScale = Vector3.one * size * 1.7f;
                LightSkillAssets.Set(head, isOwn ? 1f : 0.6f);
                LightSkillAssets.Set(glow, isOwn ? 0.55f : 0.3f);
                trail.widthMultiplier = size * 0.6f;
                trail.time = s == Shot.Wave ? 0.14f : 0.1f;
                ClericAttackLightFx.SetTrailColour(trail, 1f, P);
                root.gameObject.SetActive(true);
                trail.Clear();
                trail.emitting = isOwn;                                             // raid rule: another player's punch is only its head
            }

            public void Tick(Vector2 at, float dt)
            {
                if (hybrid != null) { hybrid.Tick(at, dt); return; }
                root.position = new Vector3(at.x, at.y, 0f);
                Vector2 d = at - last;
                if (d.sqrMagnitude > 0.01f) head.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f); // knuckles lead
                last = at;
                head.enabled = glow.enabled = FeelConfig.FxOn;
            }

            public void End() { if (hybrid != null) { hybrid.End(); return; } trail.emitting = false; root.gameObject.SetActive(false); }
        }

        /// <summary>Cast flash at the fist as the punch leaves (own shots only); `big` = the hit 4 wave launch (fists on the ground).</summary>
        public static void Muzzle(Vector2 tip, bool big, HeroController shooter, Vector2 dir = default(Vector2), int step = -1)
        {
            // cold-air aura round the Battlemage on every punch (user 10/12), stronger each hit (`step` 0-3), every rendering side (crowd LOD inside)
            if (WizardAttackHybridFx.Ready) BattlemageColdAura.Play(shooter, step >= 0 ? step : big ? 3 : 0, tip, dir);
            if (!Own(shooter)) return;
            if (WizardAttackHybridFx.Ready) { if (big) WizardAttackWaveFx.Launch(tip, dir); else WizardAttackHybridFx.Muzzle(tip); return; } // painted bursts
            Color snow = P.Light;
            var fx = ClericLightFx.Create("BmFistMuzzle", tip, null, 200f, true)
                .Upright(BattlemageLook.Flash(P), ClericLightFx.Band.Over, false, 0f, big ? 180f : 110f, 3f, big ? 0.9f * H : 0.4f * H, 3f, big ? 0.9f * H : 0.4f * H, 0.8f, Vector2.zero)
                .At(0f, f => f.Ring(true, f.Anchor, big ? 6 : 3, 26f, 1.5f, 2.4f, snow, 0.22f));
            if (big) fx.Ground(BattlemageLook.Ring(P), 0f, 200f, 0.2f * H, 1.2f * H, 0.9f, ClericLightFx.Squash, 0f, 8);
        }

        /// <summary>Combo hit with what the hybrid look needs: which hit, whether the fist itself landed (PunchReach), the punch direction.</summary>
        public static void Impact(Vector2 pos, bool blast, float radius, HeroController shooter, Shot shot, bool near, Vector2 dir)
        {
            if (!WizardAttackHybridFx.Ready) { Impact(pos, blast, radius, shooter); return; }
            if (shot == Shot.Wave) WizardAttackWaveFx.WaveHit(pos, dir, Own(shooter));
            else WizardAttackHybridFx.Punch(pos, shot, near, dir, Own(shooter));
        }

        /// <summary>RO3 fallback (no painted textures): the punch / wave hit at `pos` (ground point under the bolt).</summary>
        public static void Impact(Vector2 pos, bool blast, float radius, HeroController shooter)
        {
            Vector2 lift = new Vector2(0f, 6f);
            bool own = Own(shooter);
            if (!own)
            {
                ClericLightFx.Create("BmPunchHitFar", pos, null, 150f, false)
                    .Upright(BattlemageLook.Flash(P), ClericLightFx.Band.Over, false, 0f, 150f, 5f, 10f, 5f, 10f, 0.7f, lift);
                return;
            }
            WizardCryoPunchFx.Impact(null, pos, pos + lift, P, 1f, 0.6f);
        }
    }
}
