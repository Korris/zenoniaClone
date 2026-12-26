using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Sound cues of the Astral Kin Battlemage skills BM01-BM08 (docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/Battlemage_SFX.md).
    /// Clips: Resources/Audio/sfx/skills/wizard/AK_SFX_BMxx_&lt;cue&gt;_vNN (made by server-api/scripts/generate-sound-effects.mjs battlemage-ak).
    /// Cues repeated many times in one cast (BM02 pierce, BM03 freeze, BM07 fall / impact) have 3 variations picked at random. The generic
    /// SkillSfx convention is muted for these skills (SkillSfx.Play / Loop skip BattlemageSkills ids): only these cues play.
    /// </summary>
    public static class BattlemageSfx
    {
        const string Root = "skills/wizard/AK_SFX_";
        const float MinGapSeconds = 0.05f;   // the same cue never stacks closer than this (a lance piercing a tight pack)
        public const float OneShotVolume = 0.8f, HitVolume = 0.85f, LoopVolume = 0.45f;

        // ---- cue keys "BMxx_<cue>" (file AK_SFX_<key>_v01) ----
        public const string CleaveCast = "BM01_cast", CleaveSwing = "BM01_swing", CleaveImpact = "BM01_impact", CleaveFade = "BM01_fade";
        public const string LanceCondense = "BM02_condense", LanceLaunch = "BM02_launch", LancePierce = "BM02_pierce", LanceTrail = "BM02_trail";
        public const string NovaCharge = "BM03_charge", NovaBurst = "BM03_nova", NovaFreeze = "BM03_freeze", NovaThaw = "BM03_thaw";
        public const string PrisonMark = "BM04_mark", PrisonRise = "BM04_rise", PrisonHold = "BM04_hold", PrisonRelease = "BM04_release";
        public const string PhaseOpen = "BM05_open", PhaseVanish = "BM05_vanish", PhaseReappear = "BM05_reappear", PhaseFade = "BM05_fade";
        public const string WardRune = "BM06_rune", WardShieldUp = "BM06_shield_up", WardBlockedHit = "BM06_blocked_hit", WardShieldLoop = "BM06_shield_loop", WardRelease = "BM06_release";
        public const string BarrageMark = "BM07_mark", BarrageSummon = "BM07_summon", BarrageFall = "BM07_fall", BarrageImpact = "BM07_impact", BarrageFade = "BM07_fade";
        public const string EclipseSeal = "BM08_seal", EclipseForm = "BM08_eclipse", EclipseBeamImpact = "BM08_beam_impact", EclipseAfterglow = "BM08_afterglow";

        /// <summary>Cues with 3 takes (_v01.._v03).</summary>
        static readonly HashSet<string> Varied = new HashSet<string> { LancePierce, NovaFreeze, BarrageFall, BarrageImpact };
        public const int Variations = 3;

        public static readonly string[] AllCues =
        {
            CleaveCast, CleaveSwing, CleaveImpact, CleaveFade, LanceCondense, LanceLaunch, LancePierce, LanceTrail,
            NovaCharge, NovaBurst, NovaFreeze, NovaThaw, PrisonMark, PrisonRise, PrisonHold, PrisonRelease,
            PhaseOpen, PhaseVanish, PhaseReappear, PhaseFade, WardRune, WardShieldUp, WardBlockedHit, WardShieldLoop, WardRelease,
            BarrageMark, BarrageSummon, BarrageFall, BarrageImpact, BarrageFade, EclipseSeal, EclipseForm, EclipseBeamImpact, EclipseAfterglow,
        };

        static readonly Dictionary<string, float> LastAt = new Dictionary<string, float>();

        /// <summary>Resources path (under Audio/sfx, no extension) of a cue's take `v` (1-based).</summary>
        public static string PathOf(string cue, int v = 1) { return Root + cue + "_v" + v.ToString("00"); }

        /// <summary>One-shot cue for a cast (silent off the view side, for far-away strangers, or when the clip is missing).</summary>
        public static void Play(SkillContext ctx, string cue, float volume = OneShotVolume)
        {
            if (!Audible(ctx)) return;
            float last;
            if (LastAt.TryGetValue(cue, out last) && Time.unscaledTime - last < MinGapSeconds) return;
            LastAt[cue] = Time.unscaledTime;
            GameSfx.Play(PathOf(cue, Varied.Contains(cue) ? Random.Range(1, Variations + 1) : 1), volume, 0.03f);
        }

        /// <summary>
        /// Looping cue (BM04 FieldActive, BM06 ShieldActive) that runs until `seconds` pass or Stop is called on the returned source (null = silent).
        /// Lives beside the caster, not under the run, so the cast ending does not cut it.
        /// </summary>
        public static AudioSource Loop(SkillContext ctx, string cue, float seconds, float volume = LoopVolume)
        {
            if (!Audible(ctx) || seconds <= 0f || !AudioPrefs.SfxOn) return null;
            AudioClip clip = Resources.Load<AudioClip>("Audio/sfx/" + PathOf(cue));
            if (clip == null) return null;
            var go = new GameObject("BattlemageSfxLoop_" + cue);
            go.transform.SetParent(ctx.Body.Hero.transform.parent, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.spatialBlend = 0f; src.volume = volume; src.playOnAwake = false;
            src.Play();
            Object.Destroy(go, seconds);
            return src;
        }

        /// <summary>Ends a loop from Loop early (shield broken, field gone). Safe on null / already gone.</summary>
        public static void Stop(AudioSource loop) { if (loop != null) Object.Destroy(loop.gameObject); }

        /// <summary>Loads every take ahead of the first cast (hero spawn) so a cast never hitches on the decode.</summary>
        public static void Warm()
        {
            foreach (string cue in AllCues)
                for (int v = 1; v <= (Varied.Contains(cue) ? Variations : 1); v++) GameSfx.Warm(PathOf(cue, v));
        }

        static bool Audible(SkillContext ctx)
        {
            if (ctx == null || !ctx.View) return false;
            if (ctx.Body.IsLocal) return true;
            HeroController me = LocalPlayer.Hero;
            return me == null || (me.Position - ctx.Feet).sqrMagnitude < 200f * 200f; // same reach as SkillSfx: strangers' casts only near you
        }
    }
}
