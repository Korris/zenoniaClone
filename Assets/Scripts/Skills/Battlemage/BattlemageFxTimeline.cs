using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Per-cast host of a Battlemage skill's picture and sound: a GameObject that lives `lifeMs` on the game clock (GameClock.Dt, the same clock as
    /// SkillRun, so At(ms) lines up with the SkillTable AtMs of the cast), runs actions at given ms and optionally follows the caster.
    /// VFX code parents its renderers / particle systems under it (transform) so they die with the cast. Destroyed early when the caster dies.
    /// </summary>
    public sealed class BattlemageFxTimeline : MonoBehaviour
    {
        struct Cue { public float Ms; public Action Run; }
        readonly List<Cue> cues = new List<Cue>(8);
        HeroController caster;
        bool follow;
        float lifeMs;

        /// <summary>Ms since the cast started (0 at SkillExecutor's cast frame).</summary>
        public float AgeMs { get; private set; }
        public SkillContext Ctx { get; private set; }
        /// <summary>Set by a skill whose picture is swapped for another one (Frost Nova -> Absolute Frost 3D): its own hit picture is skipped.</summary>
        public bool AltLook;
        /// <summary>The newest cast (DebugCapture `--shots-skill-ms`: screenshots at given ms of THIS clock, not of real time since launch).</summary>
        public static BattlemageFxTimeline Latest { get; private set; }

        /// <summary>New host at `at` (the caster's feet when null), alive `lifeMs`; `followCaster` keeps it on the caster's feet every frame.</summary>
        public static BattlemageFxTimeline Begin(SkillContext ctx, string name, float lifeMs, bool followCaster, Vector2? at = null)
        {
            var go = new GameObject("Bm_" + name);
            go.transform.SetParent(ctx.Body.Hero.transform.parent, false);
            go.transform.position = at ?? ctx.Feet;
            var t = go.AddComponent<BattlemageFxTimeline>();
            t.Ctx = ctx; t.caster = ctx.Body.Hero; t.follow = followCaster; t.lifeMs = lifeMs;
            Latest = t;
            return t;
        }

        /// <summary>Runs `run` once `ms` after the cast started (immediately when already past).</summary>
        public BattlemageFxTimeline At(float ms, Action run)
        {
            if (run == null) return this;
            if (ms <= AgeMs) { Safe(run); return this; }
            cues.Add(new Cue { Ms = ms, Run = run });
            return this;
        }

        /// <summary>Lives at least until `ms` after the cast (a loop or a late cue scheduled from a hit).</summary>
        public void ExtendTo(float ms) { lifeMs = Mathf.Max(lifeMs, ms); }

        void Update()
        {
            if (caster == null || caster.IsDead) { Destroy(gameObject); return; }
            AgeMs += GameClock.Dt * 1000f;
            if (follow) transform.position = caster.Position;
            for (int i = 0; i < cues.Count; i++)
            {
                if (cues[i].Ms > AgeMs) continue;
                Action run = cues[i].Run;
                cues.RemoveAt(i--);
                Safe(run);
            }
            if (AgeMs >= lifeMs && cues.Count == 0) Destroy(gameObject);
        }

        void Safe(Action run)
        {
            try { run(); }
            catch (Exception ex) { Debug.LogError("[ZenoniaProto] Battlemage FX " + name + " failed: " + ex); }
        }
    }
}
