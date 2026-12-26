using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Net;

namespace ZenoniaProto
{
    /// <summary>Hero animation selection (mirrors the web player-renderer heroFrame priorities).</summary>
    public partial class HeroController
    {
        static int ByProgress(int n, float p) { return Mathf.Min(n - 1, Mathf.FloorToInt(Mathf.Clamp01(p) * n)); }

        BladeCycloneUltimate cyclone;

        internal void PlayCyclonePose(BladeCycloneUltimate cast) => cyclone = cast;

        // Twin Fang (WarriorTwinFang, from cozy-fantasy 26/12/2026): the hero plays its combo swings on the skill's strike times. View only.
        float twinFangStart = -1f;
        /// <summary>ms since the Twin Fang cast while its pose plays (-1 = none), and the two strike times it is timed on.</summary>
        internal float TwinFangMs { get; private set; } = -1f;
        internal float TwinHitA { get; private set; }
        internal float TwinHitB { get; private set; }
        /// <summary>Twin Fang V4: the snap (every monster cut at once) - the blade is lowered just before it.</summary>
        internal float TwinSnap { get; private set; }
        internal const float TwinRecoverMs = 320f;

        internal void PlayTwinFang(float hitAMs, float hitBMs, float snapMs) { twinFangStart = Time.time; TwinHitA = hitAMs; TwinHitB = hitBMs; TwinSnap = Mathf.Max(snapMs, hitBMs); }

        bool TwinFangTick()
        {
            TwinFangMs = -1f;
            if (twinFangStart < 0f) return false;
            float ms = (Time.time - twinFangStart) * 1000f;
            if (ms > TwinSnap + TwinRecoverMs) { twinFangStart = -1f; return false; }
            TwinFangMs = ms;
            return true;
        }

        // The throw sheet is front-facing. Its grip exists only on frames 0, 1 and 2.
        static int CycloneFrame(float ms)
        {
            if (ms < 80) return 0;
            if (ms < 160) return 1;
            if (ms < 240) return 2;
            if (ms < 410) return 3;
            if (ms < 600) return 4;
            if (ms < 1800) return 5 + (int)((ms-600)/200) % 2;
            if (ms < 2030) return 6;
            if (ms < 2200) return 7;
            if (ms < 2390) return 8;
            if (ms < 2490) return 7;
            if (ms < 2560) return 3;
            if (ms < 2675) return 2;
            return 1;
        }

        string skillPoseAnim;
        int skillPoseFrame, skillPoseFacing = -1;
        float skillPoseLift, skillPoseAlpha = 1f, skillPoseSideways;

        /// <summary>A hand-made skill timeline drives the figure this frame: pose frame and height above the ground. View only; the shadow stays on the ground.</summary>
        internal bool HasInfernoPose => skillPoseAnim == InfernoCrashUltimate.PoseAnim;
        internal bool HasOtherSkillPose => skillPoseAnim != null && !HasInfernoPose;
        public void SetSkillPose(string anim, int frame, float lift, int drawFacing = -1) { skillPoseAnim = anim; skillPoseFrame = frame; skillPoseLift = lift; skillPoseFacing = drawFacing; }

        public void ClearSkillPose() { skillPoseAnim = null; skillPoseLift = 0f; skillPoseFacing = -1; skillPoseAlpha = 1f; skillPoseSideways = 0f; }

        /// <summary>How the current skill pose is drawn: figure opacity (0 = dissolved) and a view-only step along x. Cleared with the pose.</summary>
        public void SetSkillPoseLook(float alpha, float sideways) { skillPoseAlpha = alpha; skillPoseSideways = sideways; }

        void Render()
        {
            if (view == null) return; // headless server hero: nothing to draw
            string anim;
            int frame, drawFacing = facing;
            Vector2 lunge = Vector2.zero;
            float rigPhase = -1f; // continuous phase for the `--hero-rig` TEST rig (HeroRenderer.Rig.cs); -1 = frame / n
            // A client proxy has no combo state machine: pose / step / progress come from the server snapshot.
            bool attacking = proxy ? proxyPose == HeroPose.Attack : combo.IsAttacking;
            int comboStep = proxy ? proxyStep : combo.Step;
            bool finisherStep = proxy ? comboStep == combo.HitCount : combo.IsFinisher;
            float phase = proxy ? proxyProgress : combo.PhaseProgress;
            TwinFangMs = -1f; // set again below only while the Twin Fang pose wins this frame
            if (dead)
            {
                anim = "death";
                int n = Mathf.Max(1, view.FrameCount(anim, facing));
                frame = ByProgress(n, deathTimer / (120f * n));
            }
            else if (hurt > 0f)
            {
                anim = "hurt";
                frame = ByProgress(Mathf.Max(1, view.FrameCount(anim, facing)), 1f - hurt / HurtMs);
            }
            else if (skillPoseAnim != null && view.FrameCount(skillPoseAnim, facing) > 0)
            {
                anim = skillPoseAnim;
                frame = skillPoseFrame;
                if (skillPoseFacing >= 0) drawFacing = skillPoseFacing;
            }
            else if (cyclone && !moving && dashLeft <= 0f && !attacking &&
                     view.IsLayered && view.LayeredView.Set.HasAnim("cyclone") &&
                     view.LayeredView.Set.Frames("cyclone") == 9)
            {
                anim = "cyclone";
                frame = CycloneFrame(cyclone.PoseMs);
                drawFacing = 0;
            }
            else if (cls.Id == HeroClass.Warrior && TwinFangTick())
            {
                // No Twin Fang pose sheet on this branch (user 26/12: "tạm thời lấy action khác thế vào"): the hero borrows its combo swings,
                // timed on the skill: swing 1 up to the rising cut, swing 2 up to the reverse cut, the finisher swing into the snap.
                float m = TwinFangMs, cut1 = TwinHitA + 100f, cut2 = TwinHitB + 150f, end = TwinSnap + TwinRecoverMs, p;
                int step;
                if (m < cut1) { step = 1; p = m / cut1; }
                else if (m < cut2) { step = 2; p = (m - cut1) / (cut2 - cut1); }
                else { step = Mathf.Max(1, cls.Hits.Length); p = (m - cut2) / Mathf.Max(1f, end - cut2); }
                p = Mathf.Clamp01(p);
                string[] steps = cls.ComboAnims;
                anim = steps != null && step <= steps.Length ? steps[step - 1] : "attack1";
                frame = ByProgress(Mathf.Max(1, view.FrameCount(anim, drawFacing)), p);
                rigPhase = p;
            }
            else if (CastPose(out anim, out frame)) { }
            else if (dashLeft > 0f)
            {
                anim = "walk"; // the walk at dash speed, with afterimages behind (HeroDashTrail); no dash sheet
                int n = Mathf.Max(1, view.FrameCount(anim, facing));
                frame = Mathf.FloorToInt(animTimer / (220f / n)) % n; // one cycle per 220 ms whatever the sheet's frame count (was 4 frames x 55 ms)
            }
            else if (attacking)
            {
                string[] steps = cls.ComboAnims;
                anim = steps != null && comboStep >= 1 && comboStep <= steps.Length ? steps[comboStep - 1]
                    : finisherStep ? "attack3" : (((comboStep - 1) % 2) + 1 == 1 ? "attack1" : "attack2");
                int n = Mathf.Max(1, view.FrameCount(anim, facing));
                ComboHit swing = proxy ? (comboStep >= 1 && comboStep <= cls.Hits.Length ? cls.Hits[comboStep - 1] : cls.Hits.Length > 0 ? cls.Hits[0] : null) : combo.CurrentHit;
                if (cls.LockTargetMelee && cls.Id == HeroClass.Warrior && swing != null) // Assassin locks too (2026-12-03) but strikes in place: even frames, no lunge
                {
                    // Warrior heavy slash (WarriorSlashFeel): impact frame on the blow, visual hit-stop, lunge toward the locked monster (else the facing)
                    float total = swing.TotalMs, vis = WarriorSlashFeel.VisualMs(swing, phase * total, !proxy && slashConnected && connectedStep == comboStep);
                    frame = WarriorSlashFeel.Frame(n, vis, total);
                    rigPhase = total > 0f ? vis / total : -1f;
                    Vector2 toward = DirVec[drawFacing];
                    if (!proxy && lockTarget != null) { Vector2 d = lockTarget.Feet - new Vector2(x, y); if (d.sqrMagnitude > 1f) toward = d.normalized; }
                    lunge = toward * WarriorSlashFeel.Lunge(vis, total);
                }
                else frame = ByProgress(n, phase);
            }
            else if (moving)
            {
                anim = "walk";
                int n = Mathf.Max(1, view.FrameCount(anim, facing));
                frame = Mathf.FloorToInt(animTimer / (cls.WalkCycleMs / n)) % n; // one full step cycle per class, regardless of frame count
                rigPhase = animTimer / cls.WalkCycleMs;
            }
            else
            {
                anim = "idle";
                frame = Mathf.FloorToInt(idleTimer / 200f) % Mathf.Max(1, view.FrameCount(anim, facing));
            }
            view.RigPhase = rigPhase;
            if (view.IsSoft) { UpdateDir8(); view.Dir8 = anim == "cyclone" ? 0 : dir8; view.ViewYaw = View25D.YawDeg; } // view-only 8-way facing (HeroController.Dir8.cs)
            if (!RenderMounted(GameConfig.OrderBase(y), CrowdFadeAlpha())) // riding: idle rider on the mount, 4 directions (HeroController.Mount.cs)
            {
                // Raised over whatever stands in front of the landing line while in the air.
                view.Show(anim, drawFacing, frame, GameConfig.OrderBase(y - skillPoseLift), (skillPoseAnim != null && anim == skillPoseAnim ? skillPoseAlpha : 1f) * CrowdFadeAlpha());
                view.Lean(anim == "walk", facing, GameClock.Dt);
                view.Lift(skillPoseLift, skillPoseSideways, lunge);
            }
            view.TickDashTrail(!dead && dashLeft > 0f, GameClock.Dt * 1000f);
            UpdateFrozenFx();
            UpdatePoisonFx();
            UpdateWantedOverlay();
            UpdateCastBar();
        }
    }
}
