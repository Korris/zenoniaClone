using UnityEngine;

namespace ZenoniaProto
{
    public partial class HeroController
    {
        internal InfernoCrashUltimate InfernoPose;
        internal bool InterruptInferno => moving || dashLeft > 0 || hurt > 0 || IsBasicAttacking ||
            AnimalThrowMs >= 0f || HasOtherSkillPose;
    }

    /// <summary>
    /// The picture of the warrior's INFERNO CRASH; damage, burn and the leap itself stay in the skill data (SkillRun on the authority), so this runs only where RendersFx.
    /// Timeline (ms): wind-up at the take-off spot, the hero rises on an arc 0-400 (pose frames + height from here; the sim position and the shadow never
    /// leave the ground), lands at 400 (= the leap's DurationMs in SkillTable) while the Multi-Hit Barrage lands 450-1100; the finisher time is read from
    /// the skill data (last step of SkillSchedule) so the big shake can never drift from the damage.
    /// Shapes: WarriorInfernoLightFx = the V2 forge-fire picture (19/12/2026, ChatGPT "Infernal Forge Crash": a fire Mesh Trail along the leap + the
    /// painted ground rite InfernoCrashRite), laid once at the cast on the skill data's own times, with its own sounds (InfernoCrashSound).
    /// Screen effects are for the local caster only (spec: land 1-2 px 80-100 ms, finale 2-3 px 100-140 ms, no big flash).
    /// </summary>
    public class InfernoCrashUltimate : MonoBehaviour
    {
        public const string SkillId = "warrior.inferno-crash";
        public const string PoseAnim = "inferno";
        const float LandMs = 400f, TotalMs = 2600f, PoseEndMs = 700f; // the visual tail (finale + 550) outlasts the last hit (1100)
        const float LiftUnits = 30f;
        const int Land = 4;
        static readonly float[] PoseUntil = { 70f, 190f, 300f, LandMs };

        HeroController hero;
        ISkillBody body; // the zone pump finds a skill object's caster through this field: a portal transfer ends the picture with its hero
        float age;
        bool local, landed, finished, erupted;
        float finishMs, eruptMs = 940f, landMs = LandMs; // landMs: the leap's DurationMs from the skill data (400 in SkillTable)
        internal float Lift { get; private set; }
        internal float Side { get; private set; }
        // One phase per motion. Drive the body from the same clock as the landing and eruption.
        internal float Motion => age < landMs ? age / landMs :
            age < eruptMs ? 1f + Mathf.InverseLerp(landMs,eruptMs,age) :
            2f + Mathf.InverseLerp(eruptMs,finishMs,age);

        public static void Cast(SkillContext ctx)
        {
            if (!NetMode.RendersFx) return;
            var go = new GameObject("InfernoCrash");
            go.transform.SetParent(ctx.Body.Hero.transform.parent, false);
            go.AddComponent<InfernoCrashUltimate>().Begin(ctx);
        }

        /// <summary>Loads the light FX masks / shaders ahead of the first cast (class spawn) so the cast itself never hitches.</summary>
        public static void Preload() { WarriorLightLook.Load(); InfernoCrashArt.Load(); InfernoCrashSound.Preload(); InfernoCrashArt.Warm(); InfernoCrashScreenFx.Warm(); }

        void Begin(SkillContext ctx)
        {
            hero = ctx.Body.Hero;
            body = ctx.Body;
            local = body.IsLocal;
            Vector2 takeOff = hero.Position;
            float leap = ctx.Def.Effects[0].MoveTiles * ctx.Units;
            if (ctx.Ground.HasValue) leap = Mathf.Min(leap, Vector2.Distance(takeOff, ctx.Ground.Value)); // Ground (26/11): lands on the chosen point, like SkillEffects.Motion
            Vector2 landing = SkillAim.ClampToWalls(takeOff, takeOff + ctx.Dir * leap);
            finishMs = Rpg.SkillSchedule.LastStepMs(Rpg.SkillSchedule.Build(ctx.Def.Effects));
            var swBuild = System.Diagnostics.Stopwatch.StartNew();
            var prof = WarriorInfernoLightFx.Build(hero, ctx.Def, takeOff, landing, LiftUnits);
            landMs = prof.LandMs; eruptMs = prof.EruptionMs;
            Side = ctx.Dir.x < 0f ? -1f : 1f;
            hero.InfernoPose = this;
            Debug.Log("[InfernoPerf] WarriorInfernoLightFx.Build total " + swBuild.Elapsed.TotalMilliseconds.ToString("F1") + " ms");
            // V5: no grey dust / white screen speed lines at take-off (they read as cheap); the rite paints a snow puff and the leap's flame trail
            Apply();
        }

        void OnDestroy()
        {
            if (hero == null || hero.InfernoPose != this) return;
            hero.InfernoPose = null;
            if (age < PoseEndMs) hero.ClearSkillPose();
        }

        void Update()
        {
            if (hero == null || hero.IsDead || age >= TotalMs) { Destroy(gameObject); return; } // a fallen caster ends the picture
            age += GameClock.Dt * 1000f;
            if (!landed && age >= landMs) Impact();
            if (landed && !erupted && local && age >= eruptMs) { erupted = true; CameraFollow.Kick(2.5f, 90f); }
            if (landed && !finished && age >= finishMs) Finish();
            Apply();
        }

        void Impact()
        {
            landed = true;
            if (!local) return; // another player's slam never moves this player's camera
            InfernoCrashScreenFx.Land();
            CameraFollow.Kick(3.5f, 100f); // spec: 1-2 px, 80-100 ms; the landing only opens the barrage, the bigger kick waits for the finisher (Finish)
            GameClock.HitStop(40f);
        }

        /// <summary>The 350 % finisher: the strongest kick + hit-stop of the skill (spec: 2-3 px fading over 100-140 ms; no flash, no zoom pulse).</summary>
        void Finish()
        {
            finished = true;
            if (!local) return;
            InfernoCrashScreenFx.Finale();
            CameraFollow.Kick(6f, 160f);
            GameClock.HitStop(70f);
        }

        int PoseFrame()
        {
            for (int i = 0; i < PoseUntil.Length; i++) if (age < PoseUntil[i]) return i;
            return Land;
        }

        void Apply()
        {
            if (hero == null || hero.InfernoPose != this) return;
            float arc = Mathf.Clamp01(age / landMs), lift = age < landMs ? Mathf.Sin(arc * Mathf.PI) * LiftUnits : 0f;
            Lift = lift;
            if (age < PoseEndMs) hero.SetSkillPose(PoseAnim, PoseFrame(), lift);
            else
            {
                if (hero.HasInfernoPose) hero.ClearSkillPose();
                if (age >= finishMs + 140f || hero.InterruptInferno)
                    hero.InfernoPose = null;
            }
        }
    }
}
