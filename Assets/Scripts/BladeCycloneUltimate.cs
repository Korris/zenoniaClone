using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Warrior tree skill BLADE CYCLONE. Follows the caster, who can keep walking after the short cast lock.
    /// Timeline (ms): cast 0-500, spin 450-1300, peak 1250-2250, finish 2250-2750. 18 hits land around the hero (Multi-Hit Barrage, ChatGPT V3): 16 small ones
    /// every 100 ms from 500, a stronger one at 2100 and the finisher at 2250; the finisher also knocks enemies back (bosses are too heavy, Monster.TakeHit).
    /// Picture: WarriorCycloneLightFx (RO3 Soft Fantasy V1 shader FX + Mesh Trail ribbons, 2026-11-21; the painted fx/bladecyclone frames are gone),
    /// laid once at the cast on these same times. The loop sound stays here; for the local caster only a light shake on the strong hit, then hit-stop,
    /// punch-zoom and a soft flash on the last.
    /// </summary>
    public class BladeCycloneUltimate : MonoBehaviour
    {
        public const float Radius = Rpg.LegacySkillNumbers.BladeCycloneRadius, Knockback = Rpg.LegacySkillNumbers.BladeCycloneKnockback;
        const float CastMs = 500f, SpinFromMs = 450f, SpinToMs = 1300f, PeakFromMs = 1250f, PeakToMs = 2250f, FinishMs = 500f, TotalMs = PeakToMs + FinishMs;
        const string LoopClip = "Audio/sfx/skills/warrior/blade-cyclone-loop";
        const float SmallFromMs = 500f, SmallStepMs = 100f, PenultMs = 2100f; // the finisher lands at PeakToMs
        /// <summary>V2: the greatsword leaves the hands at the end of the cast lock (SkillTable lockMs; 450 when the row is missing).</summary>
        static float LaunchMs { get { Rpg.SkillDef d = Rpg.SkillTable.ById("warrior.blade-cyclone"); return d != null && d.CastLockMs > 0 ? d.CastLockMs : 450f; } }
        static readonly float[] WaveAt = BuildWaveTimes();

        static float[] BuildWaveTimes()
        {
            var t = new float[Rpg.LegacySkillNumbers.BladeCycloneHits];
            for (int i = 0; i < Rpg.LegacySkillNumbers.BladeCycloneSmallHits; i++) t[i] = SmallFromMs + i * SmallStepMs;
            t[t.Length - 2] = PenultMs;
            t[t.Length - 1] = PeakToMs;
            return t;
        }

        /// <summary>x ATK of hit i: small, then the stronger second-to-last, then the finisher.</summary>
        static float MultOf(int i)
        {
            int n = WaveAt.Length;
            return i == n - 1 ? Rpg.LegacySkillNumbers.BladeCycloneFinishMult : i == n - 2 ? Rpg.LegacySkillNumbers.BladeCyclonePenultMult : Rpg.LegacySkillNumbers.BladeCycloneSmallMult;
        }

        HeroController hero;
        ISkillBody body; // the zone pump finds a skill object's caster through this field: a portal transfer ends the cyclone with its hero
        float age, atk;
        int waves;
        bool local;
        AudioSource loop;

        public static void Cast(HeroController owner) { Cast(owner, 1f); }

        /// <summary>Skill-tree cast: `damageScale` is the rank multiplier (SkillDef.DamageMul) applied to the caster ATK of this cast.</summary>
        public static void Cast(HeroController owner, float damageScale)
        {
            var go = new GameObject("BladeCyclone");
            go.transform.SetParent(owner.transform.parent, false);
            go.AddComponent<BladeCycloneUltimate>().Begin(owner, damageScale);
        }

        /// <summary>Loads the light FX masks / shaders ahead of the first cast (class spawn) so the cast itself never hitches.</summary>
        public static void Preload() { WarriorLightLook.Load(); }

        void Begin(HeroController owner, float damageScale)
        {
            hero = owner;
            body = new HeroSkillBody(owner);
            atk = owner.SkillAtkStat * damageScale;
            local = body.IsLocal;
            if (!NetMode.RendersFx) return; // headless server: damage timeline only, no picture
            if (WarriorBladeCycloneHybridFx.Ready)
            {
                // V2 "Astral Blade Vortex" (user 11/12/2026): a two-hand sweep that throws the greatsword during the cast lock (CommandPose),
                // then it flies round him; he walks free-handed. No 4-facing spin pose: the greatsword set has no melee3 row (user: "hoạt ảnh không hợp")
                WarriorBladeCycloneHybridFx.Build(owner, Radius, WaveAt, CastMs, LaunchMs, TotalMs);
                if (local) CameraFollow.Kick(0.8f, 65f);                                           // ChatGPT 11: the launch, 0.8 px / 65 ms (lands at LaunchMs - a frame)
            }
            else
            {
                owner.PlaySpinPose(PeakToMs); // the cast lock's pose shows first, then the hero turns inside the rings until the finish
                WarriorCycloneLightFx.Build(owner, Radius, WaveAt, CastMs, SpinFromMs, SpinToMs, PeakFromMs, PeakToMs, TotalMs);
            }
            AudioClip clip = Resources.Load<AudioClip>(LoopClip);
            if (clip != null && AudioPrefs.SfxOn) // sound effects switched off in Settings: no loop
            {
                loop = gameObject.AddComponent<AudioSource>();
                loop.clip = clip; loop.loop = true; loop.volume = (local ? 0.55f : 0.25f) * AudioPrefs.SfxVolume; loop.Play();
            }
        }

        void Update()
        {
            if (hero == null || hero.IsDead || age >= TotalMs) { Destroy(gameObject); return; } // a fallen caster ends the cyclone
            age += GameClock.Dt * 1000f;
            while (waves < WaveAt.Length && age >= WaveAt[waves]) Wave(waves++);
            if (posed || (NetMode.RendersFx && WarriorBladeCycloneHybridFx.Ready)) CommandPose();
        }

        // Hero pose of V2 from the EXISTING greatsword set frames (user 11/12: "hoạt ảnh của nhân vật hiện tại ko hợp khi dùng skill"; review r2 P1.2
        // "Warrior quá thụ động"), facing kept, view only:
        //  - launch, 0 .. cast lock (always, he cannot move): attack4 f0 grip at the chest -> f1 low wind-up -> f2 / f3 arms swept out = the throw
        //    (the held blade hides at LaunchMs - 50, WarriorBladeCycloneVortex);
        //  - channel, launch .. hit 17, standing: attack2 f2 raised commanding fist; hit 17 .. finisher + 100: attack2 f3 fist punched out;
        //  - recall, finisher + 100 .. blade home + 80: attack1 f5 both hands at the chest catching the grip (the blade shows again at home);
        //  walking after the cast lock keeps the walk (no extra lock, ChatGPT). A painted 8-dir pose set is a separate job (docs/pending-tasks.md).
        Vector2 lastPos;
        bool posed;
        const string PaintedAnim = "cyclone";
        int painted; // 0 unknown, 1 the hero's set paints "cyclone", -1 fallback to the temporary attack-frame timeline below

        void CommandPose()
        {
            Vector2 p = hero.Position;
            bool still = (p - lastPos).sqrMagnitude < 0.01f;
            lastPos = p;
            float launch = LaunchMs, pen = WaveAt[WaveAt.Length - 2], fin = WaveAt[WaveAt.Length - 1], home = fin + 300f;
            string anim = null; int frame = 0;
            if (painted == 0) painted = hero.View != null && hero.View.HasPaintedAnim(PaintedAnim) ? 1 : -1;
            if (painted > 0)
            {
                // painted DOWN-only pose set V2 (user 11/12: "chỉ cần làm hướng down là được", then "giống phim chưởng quá ... ngồi xuống rồi
                // quăng kiếm giống MU Online"; Tools/warrior_greatsword_cyclone.py): drawn facing down for the whole skill; f0 idle hold,
                // f1 crouch wind-up (blade drawn back low), f2 the throw (blade swept out, it leaves the hands at launch - 50 =
                // WarriorBladeCycloneVortex), f3 follow-through, f4 / f5 low ready crouch, f6 brace (hit 17 .. finisher), f7 rising, hand out,
                // f8 catch, then f0 once the blade is home. Walking after the cast lock keeps the walk.
                if (age >= launch && !still) frame = -1;
                else if (age < launch - 350f) frame = 0;
                else if (age < launch - 200f) frame = 1;
                else if (age < launch - 50f) frame = 2;
                else if (age < launch + 150f) frame = 3;
                else if (age < pen - 80f) frame = 4 + (int)((age - launch - 150f) / 700f) % 2; // ready crouch A / B, 700 ms each (review P2)
                else if (age < fin + 70f) frame = 6;
                else if (age < home - 120f) frame = 7;
                else if (age < home) frame = 8; // V4 "Cyclone Commander" (ChatGPT's own design, user 11/12 "kêu chatgpt tự chế dáng"): the catch
                else if (age < home + 100f) frame = 0;
                else frame = -1;
                if (frame >= 0) { hero.SetSkillPose(PaintedAnim, frame, 0f, 0); posed = true; }
                else if (posed) { hero.ClearSkillPose(); posed = false; }
                return;
            }
            // ChatGPT r3 B1 (temporary, existing frames): 0-120 / 120-260 / 260-350 / 350-450 attack4 f0-f3, channel attack2 f2, hit 17 attack2 f3,
            // finisher +100 attack2 f1, recall attack1 f4 then f5 (scaled to the real cast lock / hit times)
            // user 11/12 (patch 4): "cái động tác ném kiếm trông bựa quá" -> no throw: he stands calm (idle) while the blade lifts off the hand
            // by itself (grip flash, WarriorBladeCycloneHybridFx), then the commanding pose while it flies
            if (age < launch || !still) anim = null;
            else if (age < pen) { anim = "attack2"; frame = 2; }
            else if (age < fin) { anim = "attack2"; frame = 3; }
            else if (age < fin + 100f) { anim = "attack2"; frame = 1; }
            else if (age < fin + 200f) { anim = "attack1"; frame = 4; }
            else if (age < home) { anim = "attack1"; frame = 5; }
            if (anim != null) { hero.SetSkillPose(anim, frame, 0f); posed = true; }
            else if (posed) { hero.ClearSkillPose(); posed = false; }
        }

        void OnDestroy() { if (posed && hero != null) hero.ClearSkillPose(); }

        void Wave(int i)
        {
            bool last = i == WaveAt.Length - 1, penult = i == WaveAt.Length - 2, big = last || penult;
            float mult = MultOf(i);
            // V2 review r2 P1.3: a soft, throttled white flash on the monsters (small hits 0.3 / 45 ms at most every 200 ms each, hit 17 0.55 / 65 ms,
            // finisher 0.85 / 90 ms) instead of 18 full flashes; read by Monster.HitFx for this call only
            if (NetMode.RendersFx && WarriorBladeCycloneHybridFx.Ready) Monster.SetSkillFlash(last ? 90f : penult ? 65f : 45f, last ? 0.85f : penult ? 0.55f : 0.3f, big ? 0f : 200f);
            // DEF is subtracted once per cast, split by this hit's share of the chain (small hits would otherwise lose most of their damage to it).
            SkillDamage.Radial(hero.Position, Radius, atk, mult, last ? Knockback : 0f, last, ClassPalette.Knight, 0f, hero, mult / Rpg.LegacySkillNumbers.BladeCycloneTotalMult);
            Monster.SetSkillFlash(-1f, 0f, 0f);
            if (!NetMode.RendersFx) return;
            if (last) GameSfx.Play("skills/warrior/earth-break-impact", 0.7f);
            if (!local || !big) return; // small hits: no shake, no hit-stop (ChatGPT V3); another player's cyclone never moves this camera
            if (WarriorBladeCycloneHybridFx.Ready)
            {
                // V2 (ChatGPT 11): no global hit-stop (online / auto-battle keep running); hit 17 kick 1.8 px / 100 ms; Cyclone Break 4 px / 160 ms,
                // trauma 0.2, zoom punch 1.8 % back in 200 ms, a 0.04 ivory flash
                if (penult) { CameraFollow.Kick(1.8f, 100f); return; }
                CameraFollow.KickDown(4f, 160f);
                CameraFollow.SkillShake(0.2f);
                CameraFollow.SkillZoomPulse(0.018f, 200f);
                ScreenFlash.Trigger(WarriorLightLook.IvoryFlash(0.04f), 0.12f);
                return;
            }
            if (penult) { CameraFollow.SkillShake(0.08f); GameClock.HitStop(15f); return; }
            CameraFollow.SkillShake(0.5f);
            GameClock.HitStop(65f); // grand pass 21/11 (was 45)
            CameraFollow.SkillPunch(0.5f);
            ScreenFlash.Trigger(WarriorLightLook.IvoryFlash(0.06f), 0.16f); // RO trailer style: ivory
        }
    }
}
