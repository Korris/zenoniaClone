using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sounds of the Warrior's INFERNO CRASH V2 (spec section 6, ElevenLabs via server-api/scripts/generate-sound-effects.mjs, 2 variants each,
    /// Resources/Audio/sfx/skills/warrior/inferno-crash-*). One clip per beat, never 13 impact clips 35 ms apart: ignite 0, air whoosh 100, forge
    /// impact 400, ONE flame-cut run over the barrage 450-870, forge flare 940, infernal finale 1100, ember decay 1200. Crowd (ClericLightFx.Dim):
    /// the local caster loud, party about half, strangers silent. SkillSfx stays silent for this skill (it would play the old cast / impact clip on
    /// every one of the 15 strikes).
    /// </summary>
    internal static class InfernoCrashSound
    {
        public enum Beat { Ignite, Whoosh, Forge, Cuts, Flare, Finale, Embers }

        static readonly string[] Names = { "ignite", "whoosh", "forge-impact", "flame-cuts", "flare", "finale", "embers" };
        static readonly float[] Volume = { 0.6f, 0.55f, 0.95f, 0.7f, 0.75f, 1f, 0.4f };
        static readonly float[] LastAt = new float[7];
        static readonly int[] LastVariant = new int[7];
        const float GapSeconds = 0.12f; // two Warriors casting together: no pile of the same clip

        /// <summary>Loads all 14 clips at class spawn (the first cast hitched 200 ms on decoding them).</summary>
        const string BodyPath = "skills/warrior/crash-body-";
        public static void Preload()
        {
            foreach (string n in Names)
            {
                GameSfx.Warm("skills/warrior/inferno-crash-" + n + "-a");
                GameSfx.Warm("skills/warrior/inferno-crash-" + n + "-b");
            }
            foreach (string n in new[] {"leap","land","sweep","ring"}) GameSfx.Warm(BodyPath+n);
        }

        // Local movement layer. Keep the party mix on the original flame sounds.
        internal static void Body(ClericLightFx clock, InfernoCrashProfile pr)
        {
            if (!clock.Own) return;
            clock.At(0f, f => GameSfx.Play(BodyPath+"leap",.46f,.02f));
            clock.At(pr.LandMs, f => GameSfx.Play(BodyPath+"land",.59f,.025f));
            clock.At(Mathf.Lerp(pr.LandMs,pr.EruptionMs,.30f), f => GameSfx.Play(BodyPath+"sweep",.53f,.02f));
            clock.At(pr.FinaleMs, f => GameSfx.Play(BodyPath+"ring",.44f,.02f));
        }

        public static void Play(Beat beat, float dim)
        {
            if (!NetMode.RendersFx || dim < 0.6f) return; // strangers (dim 0.35) are silent
            int i = (int)beat;
            if (Time.unscaledTime - LastAt[i] < GapSeconds) return;
            LastAt[i] = Time.unscaledTime;
            int v = 1 - LastVariant[i]; // a, b, a, b: the same clip never twice in a row
            LastVariant[i] = v;
            GameSfx.Play("skills/warrior/inferno-crash-" + Names[i] + (v == 0 ? "-a" : "-b"), Volume[i] * (dim >= 0.99f ? 1f : 0.5f), 0.06f);
        }
    }
}
