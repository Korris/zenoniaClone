using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM06 Rune Ward (board .../Battlemage/BM06_Rune_Ward.png): personal amethyst shield worth 20 % of max HP for 4 s, then a small reflect pulse
    /// of 80 % round the caster (radius 2.2 tiles). Gameplay = SkillTable (MaxHpShield Buff at BmWardShieldMs, Circle strike at BmWardPulseMs).
    /// This component watches the real shield on the caster (HeroBuffs, like the old WizardAstralGuardFx) for its sounds and picture.
    /// Timeline: 0 CastStart (runes) -> BmWardShieldMs ShieldStart (+ ShieldActive loop) -> OnShieldHit (every soaked hit)
    ///   -> ShieldEnd (time out or broken: release) -> BmWardPulseMs pulse (OnStrike).
    /// Available: Hero (caster), ShieldUp / Ended, AgeMs (ms since the cast), ctx.BmFx (cast host, follows the caster; this component sits on it).
    /// Soaked hits are seen where the shield amount is known (offline, host, server-side view); a remote client sees only start / end.
    /// Picture (light quads + particles, amethyst body, gold stars; maintained parts in BattlemageRuneWardBubble, bursts in BattlemageRuneWardBursts):
    ///  1 Khắc ấn: three crystal runes orbit the waist over a rune circle, motes drawn in; 2 Kích hoạt: the runes pull in, flash, the faceted
    ///  bubble pops up behind the body with a gold belt and stars; 3 Chặn đòn: the bubble brightens, a ripple ring + a gold spark on its edge;
    ///  release: the bubble swells and dissolves into stars; 4 Phản lực: an amethyst pulse ring runs out to the strike radius, sparks on each hit.
    /// </summary>
    public sealed class BattlemageRuneWardFx : MonoBehaviour
    {
        const float HitGapMs = 120f, StartGraceMs = 250f, RuneInMs = 120f, PopMs = 200f, RippleMs = 240f, FadeMs = 260f;
        static readonly List<BuffView> Views = new List<BuffView>(6);
        static readonly Dictionary<HeroController, BattlemageRuneWardFx> Live = new Dictionary<HeroController, BattlemageRuneWardFx>();

        SkillContext ctx;
        BattlemageFxTimeline host;
        AudioSource loop;
        byte source;
        float lastAmount = -1f, lastHitAt = -1e6f, shieldAt = -1f, endAt = -1f;
        ClericLightFx fx;                 // bursts (runes phase, flash, ripple, release), follows the caster
        BattlemageRuneWardBubble look;    // maintained runes / bubble (old picture), null when the light FX cannot draw
        BattlemageRuneWardPainted painted; // hybrid picture (default): painted shell / orbit / runes / hits, null with `--ward-old`
        bool released;

        public HeroController Hero { get; private set; }
        public bool ShieldUp { get; private set; }
        public bool Ended { get; private set; }
        public float AgeMs { get { return host != null ? host.AgeMs : 0f; } }

        public static void Cast(SkillContext ctx)
        {
            HeroController h = ctx.Body.Hero;
            BattlemageRuneWardFx old;
            if (Live.TryGetValue(h, out old) && old != null) old.End(false); // a recast replaces the shield (BuffState keeps one shield per source)
            BattlemageFxTimeline t = ctx.BmFx = BattlemageFxTimeline.Begin(ctx, "RuneWard", SkillTable.BmWardPulseMs + 900f, true);
            var w = t.gameObject.AddComponent<BattlemageRuneWardFx>();
            w.ctx = ctx; w.host = t; w.Hero = h; w.source = BuffSource.Pack(ctx.Def.Class, ctx.Def.Index);
            Live[h] = w;
            // SFX CastStart: AK_SFX_BM06_rune (0.65 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.WardRune);
            // VFX phase 1 "Khắc ấn" (0 .. BmWardShieldMs): three crystal runes orbit the caster.
            w.BuildLook(h);
            t.At(SkillTable.BmWardShieldMs, w.Raise);
        }

        /// <summary>Phase 1 pieces + the maintained picture (only where the light FX can draw).</summary>
        void BuildLook(HeroController h)
        {
            float dim = ClericLightFx.DimFor(h, h);
            // Hybrid picture (23/12/2026, default): painted sprites + RuneWardSprite shader, drawn in LateUpdate; `--ward-old` keeps the light quads below
            if (BattlemageRuneWardArt.Ready)
            {
                painted = new BattlemageRuneWardPainted(transform, dim >= 0.99f ? 1f : dim >= 0.6f ? 0.8f : 0.55f);
                return;
            }
            if (!SkillLightMaterials.Ready || !ElementLightLook.Ready) return;
            fx = ClericLightFx.Create("BmRuneWard", h.Position, h, SkillTable.BmWardPulseMs + 400f, dim);
            look = new BattlemageRuneWardBubble(transform, dim >= 0.99f ? 1f : dim >= 0.6f ? 0.8f : 0.55f);
            BattlemageRuneWardBursts.Runes(fx, h);
        }

        /// <summary>ShieldStart: the buff lands this frame.</summary>
        void Raise()
        {
            if (Ended) return;
            ShieldUp = true;
            // SFX ShieldStart: AK_SFX_BM06_shield_up (0.7 s)
            BattlemageSfx.Play(ctx, BattlemageSfx.WardShieldUp);
            // SFX ShieldActive: AK_SFX_BM06_shield_loop while the shield lasts (stopped in End)
            loop = BattlemageSfx.Loop(ctx, BattlemageSfx.WardShieldLoop, SkillTable.BmWardDurationMs / 1000f + 0.3f);
            // VFX phase 2 "Kích hoạt": the faceted violet bubble forms round the caster, gold ring + 4-point stars.
            shieldAt = AgeMs;
            if (fx != null && Hero != null) BattlemageRuneWardBursts.Raise(fx, Hero);
        }

        /// <summary>The pulse at BmWardPulseMs (SkillEffects.Strike). `hit` = monsters inside 2.2 tiles of the caster.</summary>
        public static void OnStrike(SkillContext ctx, SkillEffect e, Vector2 center, List<Monster> hit)
        {
            // VFX phase 4 "Phản lực": small expanding mana pulse ring (radius e.Radius * ctx.Units) round `center`; a spark on each of `hit`.
            // (Its sound is the ShieldEnd release, already played when the shield went.)
            if (BattlemageRuneWardArt.Ready) BattlemageRuneWardRebound.Pulse(ctx, e.Radius * ctx.Units, center, hit); // hybrid: T06 ring + T07 shards
            else BattlemageRuneWardBursts.Pulse(ctx, e.Radius * ctx.Units, center, hit);
        }

        void Update()
        {
            if (!ShieldUp || Ended || Hero == null) return;
            float left = ShieldLeftMs();
            if (left <= 0f) { End(true); return; }
            if (NetMode.IsClient) return;
            float amount = HeroBuffs.For(Hero).ShieldLeft;
            if (lastAmount > 0f && amount < lastAmount - 0.5f && AgeMs - lastHitAt > HitGapMs)
            {
                lastHitAt = AgeMs;
                // SFX OnShieldHit: AK_SFX_BM06_blocked_hit (0.5 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.WardBlockedHit, BattlemageSfx.HitVolume);
                // VFX phase 3 "Chặn đòn": ripple flash on the bubble surface (+ the bubble brightens in LateUpdate).
                if (fx != null) BattlemageRuneWardBursts.Ripple(fx, Hero);
                if (painted != null) painted.Hit(AgeMs); // T04 flash + T05 crack on the shell rim (no blow direction hook yet: random side)
            }
            lastAmount = amount;
        }

        /// <summary>Lays the maintained runes / bubble on the caster after they moved this frame.</summary>
        void LateUpdate()
        {
            if (Hero == null) return;
            float age = AgeMs;
            if (painted != null) { painted.Lay(Hero.Position, age, shieldAt, endAt, released); return; }
            if (look == null) return;
            // runes: in over RuneInMs, pulled into the bubble at the shield start (gone at once when replaced before it)
            float runeV = Mathf.Clamp01(age / RuneInMs), runeR = 1f;
            if (shieldAt >= 0f) { float u = Mathf.Clamp01((age - shieldAt) / 160f); runeV *= 1f - u; runeR = 1f - 0.6f * u; }
            else if (Ended) runeV = 0f;
            else if (age > SkillTable.BmWardShieldMs) runeV *= Mathf.Clamp01(1f - (age - SkillTable.BmWardShieldMs) / 200f);
            float shieldV = 0f, grow = 1f;
            if (shieldAt >= 0f)
            {
                float p = Mathf.Clamp01((age - shieldAt) / PopMs);
                shieldV = Mathf.Clamp01(p * 2f);
                grow = Mathf.Lerp(0.35f, 1f, p) + 0.1f * Mathf.Sin(p * Mathf.PI);
                if (Ended)
                {
                    float q = released ? Mathf.Clamp01((age - endAt) / FadeMs) : 1f; // released: swell + fade; replaced by a recast: gone now
                    shieldV *= 1f - q;
                    grow *= 1f + 0.2f * q;
                }
            }
            float ripple = age - lastHitAt < RippleMs ? 1f - (age - lastHitAt) / RippleMs : 0f;
            look.Lay(Hero.Position, age, runeV, runeR, shieldV, grow, ripple);
        }

        /// <summary>Shield time left: the real buff where this process knows it, else the designed 4 s from the shield start.</summary>
        float ShieldLeftMs()
        {
            if (Hero.IsDead) return 0f;
            float own = SkillTable.BmWardDurationMs - (AgeMs - SkillTable.BmWardShieldMs);
            if (NetMode.IsClient && Hero != LocalPlayer.Hero) return Mathf.Max(0f, own);
            HeroBuffs.ActiveFor(Hero, Views);
            for (int i = 0; i < Views.Count; i++) if (Views[i].Source == source && Views[i].Kind == BuffKind.Shield && Views[i].LeftMs > 0f) return Views[i].LeftMs;
            return AgeMs - SkillTable.BmWardShieldMs < StartGraceMs ? own : 0f; // the buff lands on its frame; a client's list may lag a little
        }

        /// <summary>ShieldEnd: time out or broken (`release` = play the release; false = silently replaced by a recast).</summary>
        void End(bool release)
        {
            if (Ended) return;
            Ended = true;
            endAt = AgeMs;
            released = release && ShieldUp;
            BattlemageSfx.Stop(loop);
            if (!release && fx != null) { Destroy(fx.gameObject); fx = null; } // replaced by a recast: the new cast draws its own
            if (release && ShieldUp)
            {
                // SFX ShieldEnd: AK_SFX_BM06_release (0.75 s)
                BattlemageSfx.Play(ctx, BattlemageSfx.WardRelease);
                // VFX: the bubble disperses into a soft energy pulse + little stars.
                if (fx != null && Hero != null) BattlemageRuneWardBursts.Release(fx, Hero);
                // hybrid: the shell erodes in painted.Lay (300 ms), a few shards fly off its rim (the pulse adds more at the rebound)
                if (painted != null && Hero != null) BattlemageRuneWardRebound.Shards(Hero.Position + new Vector2(0f, 0.56f * BattlemageLook.H), 6, 0.75f * BattlemageLook.H, 1.4f);
            }
        }

        void OnDestroy()
        {
            BattlemageSfx.Stop(loop);
            BattlemageRuneWardFx s;
            if ((object)Hero != null && Live.TryGetValue(Hero, out s) && s == this) Live.Remove(Hero);
        }
    }
}
