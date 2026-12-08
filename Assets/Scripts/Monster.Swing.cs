using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Weapon monster basic attack with a MonsterSwingStyle (05/12/2026, Hall of Judgement playtest): the pose pacing round the strike instant
    /// (Rpg.MonsterSwingTimeline; the server sends the same frame in the snapshot), the wind-up glint + Mesh Trail ending on the damage frame, the impact
    /// on the damage frame (Strike), the body coil / lunge / shudder and a screen kick when the blow lands on your own hero. The simulation (windup, damage,
    /// cooldown) is untouched. Online the proxy has no timers: the trail and impact follow the snapshot frame (MonsterSwingFx).
    /// </summary>
    public partial class Monster
    {
        MonsterSwingStyle swing;       // null = the old even pacing, no trail (MonsterSwingStyle.For)
        ClericLightFx swingFx;         // glint + trail of the windup in progress (dropped if a push cancels it)
        int swingStage;                // authority / offline: 0 nothing shown yet for this windup, 1 glint / trail started
        int swingLastAi = -1;          // proxy: last snapshot frame, to catch the windup start and the impact
        float swingStruckAt = -999f;   // Time.time of the last impact (the shudder)

        /// <summary>Attack frame with a swing style (see AttackIndex): the wind-up pose until the top pose / strike, the after-strike poses after it.</summary>
        int SwingAttackIndex(MonsterSwingStyle s)
        {
            if (state == State.Windup) return s.Timeline.WindupIndex(timer);
            if (state == State.Cooldown) return s.Timeline.AfterIndex(def.CooldownMs - timer);
            return -1;
        }

        /// <summary>Starts the glint / trail at the right moment of the windup (authority) or from the snapshot frames (proxy). Called by Render with the frame shown.</summary>
        void UpdateSwingFx(int ai)
        {
            if (!headless && def.Ranged != null && (JusticarSealShotFx.For(def.Ranged) || HuntressWindshotFx.For(def.Ranged) || CelestialShotFx.For(def.Ranged) || PearlPulseShotFx.For(def.Ranged) || MemoryShardShotFx.For(def.Ranged) || ErasedScriptureShotFx.For(def.Ranged) || EmberClotShotFx.For(def.Ranged))) { UpdateSealCharge(ai); return; }
            if (headless || swing == null) return;
            Rpg.MonsterSwingTimeline t = swing.Timeline;
            if (proxy)
            {
                if (ai == t.WindupFrame && swingLastAi < 0) swingFx = MonsterSwingFx.Swing(Feet, facing, DrawnHeight, swing, def.WindupMs - t.SweepMs, true); // a windup begins: sweep + impact at their usual moments
                if (ai >= 0 && ai == t.ImpactFrame && swingLastAi != ai)
                {
                    if (swingFx == null) { MonsterSwingFx.Swing(Feet, facing, DrawnHeight, swing, -t.SweepMs * 0.6f, false); MonsterSwingFx.Impact(Feet, facing, DrawnHeight, swing); } // missed the windup (joined late)
                    swingStruckAt = Time.time;
                    swingFx = null;
                }
                swingLastAi = ai;
                return;
            }
            if (state != State.Windup) return;
            float startLeft = t.SweepMs + swing.GlintMs;
            if (timer > startLeft + 1f) { swingStage = 0; return; } // a new windup, not there yet
            if (swingStage != 0) return;
            swingStage = 1;
            swingFx = MonsterSwingFx.Swing(Feet, facing, DrawnHeight, swing, timer - t.SweepMs, true); // the impact rides on it, timed on the strike
        }

        /// <summary>Veilbound Justicar: the seal gathers at her hand over the windup (JusticarSealShotFx.Charge); the shot leaves when it ends. Proxy: from the snapshot frame.</summary>
        void UpdateSealCharge(int ai)
        {
            bool starts = proxy ? ai >= 0 && swingLastAi < 0 : state == State.Windup && swingStage == 0 && timer > def.WindupMs - 60f;
            if (proxy) swingLastAi = ai;
            else if (state != State.Windup) swingStage = 0;
            if (!starts) return;
            swingStage = 1;
            Vector2 f = MonsterSwingFx.Forward(facing);
            Vector2 hand = new Vector2(f.x * (0.22f * DrawnHeight + 4f), // in front of the palm, not sunk in her robe (review r2)
                 15f + (f.y > 0f ? 2f : 0f)); // where the seal leaves: aim lift 4 + JusticarSealShotFx.Lift 11
            swingFx = CelestialShotFx.For(def.Ranged)
                ? CelestialShotFx.Charge(Feet, new Vector2(f.x * (0.24f * DrawnHeight + 3f), (def.Ranged == Rpg.MonsterRangedProfile.AsterionBolt ? 0.42f * DrawnHeight : 15f) + (f.y > 0f ? 2f : 0f)), f, proxy ? def.WindupMs : timer,
                    def.Ranged == Rpg.MonsterRangedProfile.AsterionBolt) // Celestial Archery Grounds: copper / bronze light gathers at the launcher
                : MemoryShardShotFx.For(def.Ranged)
                ? MemoryShardShotFx.Charge(Feet, new Vector2(f.x * (0.18f * DrawnHeight + 3f), 0.6f * DrawnHeight + (f.y > 0f ? 2f : 0f)), proxy ? def.WindupMs : timer) // Memory Devourer: the rhombus forms in front of its mask
                : ErasedScriptureShotFx.For(def.Ranged)
                ? ErasedScriptureShotFx.Charge(Feet, new Vector2(f.x * (0.2f * DrawnHeight + 3f), 0.5f * DrawnHeight + (f.y > 0f ? 2f : 0f)), f, proxy ? def.WindupMs : timer) // Chronicle Guardian: a slab of script slides out of its core
                : EmberClotShotFx.For(def.Ranged)
                ? EmberClotShotFx.Charge(Feet, new Vector2(f.x * (0.2f * DrawnHeight + 3f), 0.5f * DrawnHeight + (f.y > 0f ? 2f : 0f)), proxy ? def.WindupMs : timer) // Pyrewing Moth: embers off its wings swell into the coal clot
                : PearlPulseShotFx.For(def.Ranged)
                ? PearlPulseShotFx.Charge(Feet, new Vector2(f.x * (0.2f * DrawnHeight + 3f), 0.55f * DrawnHeight + (f.y > 0f ? 2f : 0f)), proxy ? def.WindupMs : timer) // Moon Eel: jade rings contract into its mouth
                : HuntressWindshotFx.For(def.Ranged)
                ? HuntressWindshotFx.Charge(Feet, new Vector2(f.x * (0.2f * DrawnHeight + 3f), 16f + (f.y > 0f ? 2f : 0f)), f, proxy ? def.WindupMs : timer) // Windveil Huntress: wind gathers on the bow string
                : JusticarSealShotFx.Charge(Feet, hand, proxy ? def.WindupMs : timer);
        }

        /// <summary>The strike instant (Strike, authority / offline): the impact shows on this frame (scheduled on the windup host, or spawned here), the same frame the damage lands; a kick if it hit your hero.</summary>
        void SwingStruck(HeroController hero, bool landed)
        {
            if (headless || swing == null) return;
            if (swingFx == null) MonsterSwingFx.Impact(Feet, facing, DrawnHeight, swing); // normally already scheduled on the windup's host for this very frame
            swingStruckAt = Time.time;
            swingFx = null;
            if (landed && hero != null && hero == LocalPlayer.Hero && !hero.IsDead) { CameraFollow.Kick(swing.KickPx, 90f); GameClock.HitStop(swing.HitStopMs); } // sprite-rules VFX 12: shake / hit-stop only for the local player
        }

        /// <summary>A push cancelled the windup (TakeHit): the trail must not swing at nothing.</summary>
        void CancelSwingFx()
        {
            if (swingFx != null) Destroy(swingFx.gameObject);
            swingFx = null;
        }

        /// <summary>Sideways body offset (world units) of the swing: lean back over the wind-up, lunge on the impact (left / right facings), shudder just after it.</summary>
        float SwingShiftX()
        {
            if (swing == null || !FeelConfig.FxOn) return 0f;
            Rpg.MonsterSwingTimeline t = swing.Timeline;
            float shudder = Time.time - swingStruckAt < t.ShudderMs / 1000f ? (Time.frameCount % 2 == 0 ? 0.45f : -0.45f) : 0f;
            float dir = facing == 2 ? -1f : facing == 3 ? 1f : 0f;
            if (dir == 0f) return shudder;
            float shift;
            if (proxy) shift = proxyAttack >= 0 && proxyAttack == t.ImpactFrame ? t.LungeUnits : 0f;
            else if (state == State.Windup) shift = t.Shift(def.WindupMs, timer, -1f);
            else if (state == State.Cooldown) shift = t.Shift(def.WindupMs, 0f, def.CooldownMs - timer);
            else shift = 0f;
            return dir * shift + shudder;
        }
    }
}
