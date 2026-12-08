using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Shape of a weapon monster's swing trail: an overhead chop (an arc in the vertical plane through the facing), a straight thrust, or three short claw rakes.</summary>
    public enum MonsterSwingKind { Chop, Thrust, Claw }

    /// <summary>
    /// Per-monster basic-attack look (05/12/2026, Hall of Judgement playtest: the Oathbreaker Knight's greatsword left no trace and swung "slow, no weight"):
    /// frame pacing (Rpg.MonsterSwingTimeline, also read by the server for the snapshot frame), the RO3-style Mesh Trail (ArcRibbonFx through WarriorGrandFx.Slash,
    /// 3 translucent layers, sprite-rules: VFX are Particle System + Mesh Trail + shader, never sprite frames) and the impact (star, ground shock, stone dust,
    /// sparks, a screen kick when it lands on your hero). Any weapon monster opts in with `Swing = MonsterSwingStyle.X` on its MonsterDef; sizes are fractions
    /// of its drawn height (BodyHeightUnits x RenderScale), so the same preset fits a bigger or smaller body. Drawing: MonsterSwingFx; triggers: Monster.Swing.cs.
    /// </summary>
    public sealed class MonsterSwingStyle
    {
        public MonsterSwingTimeline Timeline;
        public MonsterSwingKind Kind;
        public ClericLightLook.Pal Pal;
        /// <summary>Fractions of the drawn height: trail width, swing radius (chop / claw) or thrust length, and the height of the swing centre (shoulder / chest).</summary>
        public float WidthH, ReachH, CentreH;
        /// <summary>Chop / claw: start and end angle in the swing plane (90 = straight up, 0 = forward level, negative = down in front).</summary>
        public float FromDeg, ToDeg;
        /// <summary>Chop / claw: the horizontal radius is ReachH x StretchX (a two-hand chop reaches far in front but not as high), and where the wind-up glint sits on the arc (deg).</summary>
        public float StretchX = 1f;
        /// <summary>Chop / claw: where the wind-up glint sits, the raised blade in the wind-up pose: this far behind the feet and this high (fractions of H).</summary>
        public float GlintBackH = 0.4f, GlintUpH = 0.8f;
        /// <summary>The swing centre sits this far ahead of the feet (fraction of H): a long-bodied beast strikes with its head, well in front of its feet.</summary>
        public float ForwardH;
        /// <summary>The swing plane leans this far off the facing toward the camera / screen right, so a chop straight at or away from the camera still shows as an arc.</summary>
        public float LeanDeg;
        public float TailMs, Alpha = 1f;
        /// <summary>Wind-up glint on the raised blade (ms before the sweep starts; 0 = none) and its size (fraction of H).</summary>
        public float GlintMs, GlintH;
        /// <summary>Impact: star size (fraction of H), ground shock radius (fraction of H, 0 = none), dust puffs, sparks; screen kick (720p px) when it hits your hero.</summary>
        public float ImpactH, ShockH;
        public int Dust, Sparks;
        public float KickPx;
        /// <summary>Hit-stop (ms of frozen local game clock, GameClock.HitStop) when the blow lands on your own hero: the heavier the weapon, the longer (ChatGPT review 05/12: Knight 25-35, Executioner 50-65).</summary>
        public float HitStopMs;
        /// <summary>Stone chips thrown up by the impact (dark brown particles).</summary>
        public int Chips;

        /// <summary>The look of `def`, or null (old even pacing, no trail). `--monster-swing-legacy` (test builds) turns every style off for before / after captures.</summary>
        public static MonsterSwingStyle For(MonsterDef def)
        {
            if (def == null || def.Swing == null) return null;
            if (legacy < 0) legacy = !ReleaseBuild.IsRelease && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--monster-swing-legacy") >= 0 ? 1 : 0;
            return legacy == 1 ? null : def.Swing;
        }
        static int legacy = -1;

        // Palettes: the weapon's own glow (Knight / Executioner: the violet rune light of their blades; Clockwork: brass). Never the boss-warning reds (sprite-rules, RO trailer style).
        static readonly ClericLightLook.Pal OathViolet = new ClericLightLook.Pal("MonOathViolet", 0xB27BE6, 0xE2C4FF, 0xFFF7FF, 0x6D49A8, new Color(0.32f, 0.18f, 0.48f));
        static readonly ClericLightLook.Pal GraveMagenta = new ClericLightLook.Pal("MonGraveMagenta", 0xD27AE6, 0xF4C9FF, 0xFFF6FF, 0x87449D, new Color(0.4f, 0.16f, 0.46f));
        static readonly ClericLightLook.Pal CogBrass = new ClericLightLook.Pal("MonCogBrass", 0xE3BE6E, 0xFFE9B0, 0xFFFCEE, 0x9C7738, new Color(0.4f, 0.32f, 0.14f));
        // Sagittarius (Galecrest Frontier, 05/12/2026, ChatGPT design): ivory claw light of the Galefang, weathered-stone grey with a pale turquoise edge for the Colossus' cleaver,
        // the Chieftain's storm turquoise. Never the boss-warning reds.
        static readonly ClericLightLook.Pal GaleIvory = new ClericLightLook.Pal("MonGaleIvory", 0xE8DFC6, 0xFFF8E6, 0xFFFFFF, 0x9C8F6E, new Color(0.36f, 0.33f, 0.24f));
        static readonly ClericLightLook.Pal SkyStone = new ClericLightLook.Pal("MonSkyStone", 0xB9CBC9, 0xDDF4EE, 0xFFFFFF, 0x6E8584, new Color(0.24f, 0.32f, 0.31f));
        static readonly ClericLightLook.Pal StormTeal = new ClericLightLook.Pal("MonStormTeal", 0x5FCFC0, 0xB8F4EA, 0xF4FFFC, 0x2F7F78, new Color(0.14f, 0.36f, 0.33f));
        // Celestial Archery Grounds (05/12/2026, ChatGPT design): the Sentinel's halberd gold, the Bastion's amber core light on white stone. Never the boss-warning reds.
        static readonly ClericLightLook.Pal HalberdGold = new ClericLightLook.Pal("MonHalberdGold", 0xE9C66A, 0xFFEDB4, 0xFFFDF2, 0x9A7A30, new Color(0.38f, 0.3f, 0.1f));
        static readonly ClericLightLook.Pal BastionAmber = new ClericLightLook.Pal("MonBastionAmber", 0xF2A85A, 0xFFD39A, 0xFFF6E4, 0x9A5E26, new Color(0.4f, 0.22f, 0.08f));
        // Lunar Reef Temple (05/12/2026, ChatGPT design): the Pearl Guardian's nacre cream, the Coralback Lobster's coral orange with a cream rim, Mooncarapace's crescent nacre with its violet rim. Never the boss-warning reds.
        static readonly ClericLightLook.Pal ShellNacre = new ClericLightLook.Pal("MonShellNacre", 0xE1C9AE, 0xFFF0D8, 0xFFFBF2, 0x8F7660, new Color(0.34f, 0.28f, 0.22f));
        static readonly ClericLightLook.Pal ReefCoral = new ClericLightLook.Pal("MonReefCoral", 0xE6A078, 0xF5D7AE, 0xFFF6EA, 0x9A5638, new Color(0.38f, 0.2f, 0.12f));
        static readonly ClericLightLook.Pal MoonNacre = new ClericLightLook.Pal("MonMoonNacre", 0xD9D1E8, 0xF4EEFF, 0xFFFFFF, 0x8B79B3, new Color(0.3f, 0.26f, 0.4f));
        /// <summary>Stone dust of the impact (warm grey smoke, darker than the pale temple floor so it reads; SkillLightMaterials.Smoke).</summary>
        // XIII Ophiuchus (06/12/2026, ChatGPT design): the Soldier's silver blade with a pale cyan rim, the Watcher's cyan-silver stone light, the Beast's ash red, the Colossus' void red,
        // the Worldbreaker's dark void violet-red. Never the boss-warning reds of a telegraph.
        static readonly ClericLightLook.Pal ShardSilver = new ClericLightLook.Pal("MonShardSilver", 0xC9D6E0, 0xB5DDE5, 0xFFFFFF, 0x6E7A8C, new Color(0.24f, 0.3f, 0.34f));
        static readonly ClericLightLook.Pal WatcherCyan = new ClericLightLook.Pal("MonWatcherCyan", 0x9AC4CD, 0xD6F0F2, 0xFFFFFF, 0x5B7A84, new Color(0.18f, 0.3f, 0.32f));
        static readonly ClericLightLook.Pal UnformAsh = new ClericLightLook.Pal("MonUnformAsh", 0xAE7185, 0xD9AEBC, 0xFFF0F4, 0x555065, new Color(0.3f, 0.16f, 0.22f));
        static readonly ClericLightLook.Pal NullVoid = new ClericLightLook.Pal("MonNullVoid", 0x9F5368, 0xD08EA0, 0xFFE8EE, 0x514C60, new Color(0.3f, 0.12f, 0.18f));
        public static readonly ClericLightLook.Pal DustPal = new ClericLightLook.Pal("MonStoneDust", 0x75685D, 0xA89A8C, 0xD9CEC2, 0x463C35, new Color(0.05f, 0.05f, 0.04f));

        /// <summary>Oathbreaker Knight (two-hand greatsword, sheet f0 sword cocked behind the head, f1 raised over the top, f2 blade in the ground in front, f3 recovering):
        /// overhead chop from behind the head to the ground in front, 55 ms sweep on the last 55 ms of the 90 ms top pose (a longer sweep ran ahead of the raised sword, ChatGPT review r2), impact pose 190 ms + recovery 200 ms.</summary>
        public static readonly MonsterSwingStyle Greatsword = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 90f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 190f, 200f }, SweepMs = 55f,
                CoilUnits = 1.2f, LungeUnits = 2.4f, ShudderMs = 70f },
            Kind = MonsterSwingKind.Chop, Pal = OathViolet, WidthH = 0.52f, ReachH = 0.62f, CentreH = 0.6f, FromDeg = 125f, ToDeg = -50f, StretchX = 1.4f, LeanDeg = 28f, TailMs = 90f, GlintBackH = 0.55f, GlintUpH = 0.86f,
            GlintMs = 240f, GlintH = 0.45f, ImpactH = 1.5f, ShockH = 0.6f, Dust = 3, Sparks = 12, KickPx = 2.2f, HitStopMs = 30f, Chips = 7,
        };

        /// <summary>Gravestone Executioner (great axe, sheet f0 axe raised behind, f1 axe already down in front = the impact, f2 low follow-through, f3 back up):
        /// no top pose, the sweep plays over the last 60 ms of the wind-up and f1 lands on the damage frame; the heaviest impact (wide shock, more dust, bigger kick).</summary>
        public static readonly MonsterSwingStyle Greataxe = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = -1, AfterFrames = new[] { 1, 2, 3 }, AfterMs = new[] { 210f, 130f, 190f }, SweepMs = 60f,
                CoilUnits = 1.6f, LungeUnits = 3f, ShudderMs = 90f },
            Kind = MonsterSwingKind.Chop, Pal = GraveMagenta, WidthH = 0.64f, Alpha = 0.78f, ReachH = 0.6f, CentreH = 0.55f, FromDeg = 120f, ToDeg = -55f, StretchX = 1.3f, LeanDeg = 28f, TailMs = 100f, GlintBackH = 0.36f, GlintUpH = 0.58f,
            GlintMs = 300f, GlintH = 0.42f, ImpactH = 1.6f, ShockH = 0.75f, Dust = 5, Sparks = 14, KickPx = 3f, HitStopMs = 60f, Chips = 10,
        };

        /// <summary>Clockwork Soldier (spear and gear shield, sheet f0 guard, f1 spear drawn back, f2 full thrust, f3 guard): the cocked pose holds 380 ms, a straight
        /// thrust trail over the last 60 ms, the thrust pose on the damage frame.</summary>
        public static readonly MonsterSwingStyle Spear = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 380f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 170f, 170f }, SweepMs = 60f,
                CoilUnits = 1f, LungeUnits = 2.2f, ShudderMs = 50f },
            Kind = MonsterSwingKind.Thrust, Pal = CogBrass, WidthH = 0.2f, ReachH = 1.05f, CentreH = 0.42f, TailMs = 120f,
            GlintMs = 200f, GlintH = 0.32f, ImpactH = 0.6f, ShockH = 0f, Dust = 1, Sparks = 6, KickPx = 1.6f, HitStopMs = 20f, Chips = 2,
        };

        /// <summary>Ironfang Hound (mechanical wolf, sheet f0 crouch, f1 forepaw up, f2 lunge bite, f3 back): three short brass claw rakes over the last 60 ms, the bite pose
        /// on the damage frame. Small, fast: no glint, no ground shock.</summary>
        public static readonly MonsterSwingStyle Claw = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 110f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 150f, 150f }, SweepMs = 60f,
                CoilUnits = 0.8f, LungeUnits = 2f, ShudderMs = 40f },
            Kind = MonsterSwingKind.Claw, Pal = CogBrass, WidthH = 0.11f, ReachH = 0.36f, CentreH = 0.36f, ForwardH = 0.55f, FromDeg = 75f, ToDeg = -45f, LeanDeg = 0f, TailMs = 110f,
            GlintMs = 0f, ImpactH = 0.5f, ShockH = 0f, Dust = 1, Sparks = 5, KickPx = 1.2f, HitStopMs = 15f,
        };

        /// <summary>Galefang Ravager (Lv51 beast, "Rending Claw": head down, a forepaw raised, a short pounce with a level claw rake; design 420 ms wind-up, 110 ms strike):
        /// a wide ivory claw arc swept across the front over the last 70 ms, three rakes like the hound's but twice as long and much wider (a 1.6H lion, not a wolf).</summary>
        public static readonly MonsterSwingStyle GaleClaw = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 140f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 160f, 160f }, SweepMs = 70f,
                CoilUnits = 1.9f, LungeUnits = 4f, ShudderMs = 60f }, // ChatGPT review: crouch lower in the wind-up, a clearer pounce
            Kind = MonsterSwingKind.Claw, Pal = GaleIvory, WidthH = 0.2f, ReachH = 0.5f, CentreH = 0.42f, ForwardH = 0.45f, FromDeg = 70f, ToDeg = -50f, LeanDeg = 10f, TailMs = 120f,
            GlintMs = 160f, GlintH = 0.3f, GlintBackH = -0.2f, GlintUpH = 0.7f, ImpactH = 0.9f, ShockH = 0.35f, Dust = 3, Sparks = 8, KickPx = 1.8f, HitStopMs = 25f, Chips = 3,
        };

        /// <summary>Skyhorn Colossus (Lv55 goat-giant, "Highland Cleaver": blade pulled back over the shoulder, a diagonal chop down; design 650 ms wind-up, 130 ms strike, trail ~1.6H
        /// grey-white with a pale turquoise edge, heavy impact with stone chips).</summary>
        public static readonly MonsterSwingStyle StoneCleaver = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 110f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 220f, 220f }, SweepMs = 65f,
                CoilUnits = 2.3f, LungeUnits = 3f, ShudderMs = 100f }, // ChatGPT review: a bigger pull-back before the chop, hit-stop 60
            Kind = MonsterSwingKind.Chop, Pal = SkyStone, WidthH = 0.6f, Alpha = 0.85f, ReachH = 0.62f, CentreH = 0.58f, FromDeg = 130f, ToDeg = -45f, StretchX = 1.35f, LeanDeg = 34f, TailMs = 110f,
            GlintBackH = 0.45f, GlintUpH = 0.9f, GlintMs = 280f, GlintH = 0.42f, ImpactH = 1.6f, ShockH = 0.7f, Dust = 5, Sparks = 12, KickPx = 2.8f, HitStopMs = 60f, Chips = 10,
        };

        /// <summary>Ivory Halberd Sentinel (Lv54, Celestial Archery Grounds, "quét kích ngang": sheet f0 guard, f1 halberd drawn back across the body, f2 the level sweep in front = the
        /// impact, f3 recover): a wide, flat gold arc at chest height, quick (55 ms sweep) after a readable 160 ms cocked pose.</summary>
        public static readonly MonsterSwingStyle HalberdSweep = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 160f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 190f, 170f }, SweepMs = 55f,
                CoilUnits = 1.4f, LungeUnits = 2.6f, ShudderMs = 60f },
            Kind = MonsterSwingKind.Chop, Pal = HalberdGold, WidthH = 0.42f, Alpha = 0.85f, ReachH = 0.7f, CentreH = 0.48f, FromDeg = 100f, ToDeg = -70f, StretchX = 1.8f, LeanDeg = 62f, TailMs = 110f,
            GlintBackH = 0.5f, GlintUpH = 0.7f, GlintMs = 220f, GlintH = 0.38f, ImpactH = 1.2f, ShockH = 0.5f, Dust = 3, Sparks = 10, KickPx = 2f, HitStopMs = 35f, Chips = 4,
        };

        /// <summary>Zephyr Bastion (Lv56 floating stone guardian, "dùng khiên đập xuống trước mặt": sheet f0 hover, f1 both shields raised high, f2 shields slammed into the ground in
        /// front = the impact, f3 lift back): a short heavy amber arc ending in a big dust / chip burst, the longest hit-stop of the dungeon's monsters.</summary>
        public static readonly MonsterSwingStyle ShieldSlam = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 200f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 240f, 220f }, SweepMs = 60f,
                CoilUnits = 2f, LungeUnits = 2.4f, ShudderMs = 110f },
            Kind = MonsterSwingKind.Chop, Pal = BastionAmber, WidthH = 0.5f, Alpha = 0.7f, ReachH = 0.5f, CentreH = 0.55f, FromDeg = 110f, ToDeg = -60f, StretchX = 1.25f, LeanDeg = 22f, TailMs = 100f,
            GlintBackH = 0.2f, GlintUpH = 1.0f, GlintMs = 300f, GlintH = 0.48f, ImpactH = 2.0f, ShockH = 1.2f, Dust = 11, Sparks = 10, KickPx = 3.2f, HitStopMs = 65f, Chips = 16,   // ChatGPT review: more ground dust, less of a slash ribbon than the Sentinel
        };

        /// <summary>Tempest Chieftain (Lv56 centaur field boss, plain attack = a glaive sweep in front, the "Tempest Sweep" look without its warning): a wide storm-teal arc.</summary>
        public static readonly MonsterSwingStyle TempestGlaive = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 120f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 220f, 220f }, SweepMs = 80f,
                CoilUnits = 1.6f, LungeUnits = 3.2f, ShudderMs = 90f },
            Kind = MonsterSwingKind.Chop, Pal = StormTeal, WidthH = 0.5f, Alpha = 0.85f, ReachH = 0.62f, CentreH = 0.5f, FromDeg = 120f, ToDeg = -50f, StretchX = 1.9f, LeanDeg = 40f, TailMs = 130f, // review: a wider sweep
            GlintBackH = 0.4f, GlintUpH = 0.85f, GlintMs = 280f, GlintH = 0.4f, ImpactH = 1.6f, ShockH = 1.1f, Dust = 8, Sparks = 14, KickPx = 3f, HitStopMs = 55f, Chips = 8,   // review: wind spreading low on the ground (wider shock + dust)
        };

        /// <summary>Pearl Guardian (Lv24 clam, "Shell Clap": sheet f0 both shell hands spread, f1 swinging in, f2 clapped shut in front = the impact, f3 back): design 300 ms wind-up, 90 ms hit,
        /// a short wide flat nacre arc in front (the two half shells pressing together), small nacre flakes, no big burst.</summary>
        public static readonly MonsterSwingStyle ShellClap = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 90f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 170f, 200f }, SweepMs = 55f,
                CoilUnits = 1f, LungeUnits = 1.8f, ShudderMs = 50f },
            Kind = MonsterSwingKind.Chop, Pal = ShellNacre, WidthH = 0.36f, Alpha = 0.85f, ReachH = 0.5f, CentreH = 0.4f, FromDeg = 95f, ToDeg = -75f, StretchX = 1.7f, LeanDeg = 70f, TailMs = 90f,
            GlintBackH = 0.3f, GlintUpH = 0.55f, GlintMs = 160f, GlintH = 0.3f, ImpactH = 0.9f, ShockH = 0.3f, Dust = 2, Sparks = 8, KickPx = 1.5f, HitStopMs = 25f, Chips = 3,
        };

        /// <summary>Coralback Lobster (Lv26, "Reef Crusher": sheet f0 big claw raised, f1 coming down, f2 claw slammed in front = the impact, f3 back): design 420 ms wind-up, 100 ms hit,
        /// a short flat wedge of coral orange with a cream rim, 4-6 coral chips thrown up, no wide shock (that is the boss's).</summary>
        public static readonly MonsterSwingStyle ReefCrusher = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 120f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 220f, 200f }, SweepMs = 60f,
                CoilUnits = 1.8f, LungeUnits = 2.6f, ShudderMs = 90f },
            Kind = MonsterSwingKind.Chop, Pal = ReefCoral, WidthH = 0.5f, Alpha = 0.85f, ReachH = 0.55f, CentreH = 0.5f, FromDeg = 120f, ToDeg = -55f, StretchX = 1.3f, LeanDeg = 30f, TailMs = 100f,
            GlintBackH = 0.35f, GlintUpH = 0.85f, GlintMs = 260f, GlintH = 0.4f, ImpactH = 1.4f, ShockH = 0.45f, Dust = 4, Sparks = 10, KickPx = 2.6f, HitStopMs = 50f, Chips = 6,
        };

        /// <summary>Mooncarapace (Lv27 dungeon boss, plain attack "Crescent Claw": claw pulled back, body lifted, a 100 deg sweep of the crescent claw in front; design 450 ms wind-up, 100 ms hit):
        /// a wide crescent nacre arc with a violet rim, a low sweep, heavy.</summary>
        public static readonly MonsterSwingStyle CrescentClaw = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 120f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 230f, 220f }, SweepMs = 75f,
                CoilUnits = 1.6f, LungeUnits = 3f, ShudderMs = 90f },
            Kind = MonsterSwingKind.Chop, Pal = MoonNacre, WidthH = 0.5f, Alpha = 0.85f, ReachH = 0.6f, CentreH = 0.42f, FromDeg = 110f, ToDeg = -60f, StretchX = 1.9f, LeanDeg = 55f, TailMs = 130f,
            GlintBackH = 0.4f, GlintUpH = 0.7f, GlintMs = 280f, GlintH = 0.4f, ImpactH = 1.6f, ShockH = 1.0f, Dust = 7, Sparks = 14, KickPx = 3f, HitStopMs = 55f, Chips = 8,
        };
        /// <summary>XIII Forgotten Soldier (Lv90, broken stone sword, design 0.45 s wind-up, a level sweep; its wrist and blade part from the body and snap back): a silver arc with a pale cyan rim.</summary>
        public static readonly MonsterSwingStyle ShatteredBlade = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 90f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 190f, 200f }, SweepMs = 60f,
                CoilUnits = 1.4f, LungeUnits = 2.6f, ShudderMs = 70f },
            Kind = MonsterSwingKind.Chop, Pal = ShardSilver, WidthH = 0.5f, Alpha = 0.9f, ReachH = 0.6f, CentreH = 0.5f, FromDeg = 110f, ToDeg = -55f, StretchX = 1.5f, LeanDeg = 35f, TailMs = 110f,
            GlintBackH = 0.4f, GlintUpH = 0.85f, GlintMs = 260f, GlintH = 0.4f, ImpactH = 1.3f, ShockH = 0.45f, Dust = 4, Sparks = 12, KickPx = 2.4f, HitStopMs = 35f, Chips = 5,
        };

        /// <summary>XIII Eternal Watcher (Lv90, "Ancient Pressure": both stone arms raised then pressed down in front, design 0.9 s wind-up): a short heavy cyan-silver wedge, wide dust, stone chips.</summary>
        public static readonly MonsterSwingStyle AncientPressure = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 140f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 260f, 240f }, SweepMs = 70f,
                CoilUnits = 1.6f, LungeUnits = 2.2f, ShudderMs = 110f },
            Kind = MonsterSwingKind.Chop, Pal = WatcherCyan, WidthH = 0.56f, Alpha = 0.8f, ReachH = 0.5f, CentreH = 0.55f, FromDeg = 100f, ToDeg = -80f, StretchX = 1.3f, LeanDeg = 25f, TailMs = 110f,
            GlintBackH = 0.25f, GlintUpH = 1.0f, GlintMs = 320f, GlintH = 0.45f, ImpactH = 1.8f, ShockH = 1.0f, Dust = 10, Sparks = 8, KickPx = 3.2f, HitStopMs = 60f, Chips = 14,
        };

        /// <summary>XIII Nameless Beast (Lv90, "Unform Lunge": crouch 0.4 s, lunge ~2.5 tiles and rake diagonally): three ash-red claw rakes, a few black-violet flecks.</summary>
        public static readonly MonsterSwingStyle UnformLunge = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 80f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 180f, 200f }, SweepMs = 55f,
                CoilUnits = 2.2f, LungeUnits = 5f, ShudderMs = 60f },
            Kind = MonsterSwingKind.Claw, Pal = UnformAsh, WidthH = 0.3f, Alpha = 0.9f, ReachH = 0.5f, CentreH = 0.45f, FromDeg = 70f, ToDeg = -40f, StretchX = 1.3f, ForwardH = 0.35f, LeanDeg = 30f, TailMs = 100f,
            GlintBackH = 0.3f, GlintUpH = 0.6f, GlintMs = 200f, GlintH = 0.3f, ImpactH = 1.1f, ShockH = 0.3f, Dust = 3, Sparks = 10, KickPx = 2.2f, HitStopMs = 30f, Chips = 3,
        };

        /// <summary>XIII Null Colossus (Lv90, "Gravity Collapse": both slab arms up, slammed down together, design 1.1 s wind-up): a heavy void-red slam, a wide ground shock, lots of rock.</summary>
        public static readonly MonsterSwingStyle GravityCollapse = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 160f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 280f, 260f }, SweepMs = 75f,
                CoilUnits = 1.4f, LungeUnits = 1.6f, ShudderMs = 130f },
            Kind = MonsterSwingKind.Chop, Pal = NullVoid, WidthH = 0.6f, Alpha = 0.8f, ReachH = 0.45f, CentreH = 0.55f, FromDeg = 100f, ToDeg = -85f, StretchX = 1.4f, LeanDeg = 20f, TailMs = 120f,
            GlintBackH = 0.2f, GlintUpH = 1.0f, GlintMs = 360f, GlintH = 0.5f, ImpactH = 2.0f, ShockH = 1.3f, Dust = 12, Sparks = 8, KickPx = 3.6f, HitStopMs = 70f, Chips = 18,
        };

        /// <summary>XIII Worldbreaker Abomination (Lv90 field boss, plain attack: a front claw sweep of the continental slab claws): a wide dark void arc, a low heavy sweep.</summary>
        public static readonly MonsterSwingStyle WorldbreakerClaw = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 130f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 240f, 230f }, SweepMs = 80f,
                CoilUnits = 1.6f, LungeUnits = 3f, ShudderMs = 100f },
            Kind = MonsterSwingKind.Chop, Pal = NullVoid, WidthH = 0.5f, Alpha = 0.85f, ReachH = 0.6f, CentreH = 0.4f, FromDeg = 115f, ToDeg = -55f, StretchX = 1.9f, LeanDeg = 45f, TailMs = 130f,
            GlintBackH = 0.4f, GlintUpH = 0.7f, GlintMs = 280f, GlintH = 0.4f, ImpactH = 1.7f, ShockH = 1.1f, Dust = 9, Sparks = 12, KickPx = 3.2f, HitStopMs = 60f, Chips = 12,
        };
        // Leo Gilded Dunes (07/12/2026, ChatGPT design leo-region-design-chatgpt.txt): the Sunfang's ivory fang light with a sun-gold rim, the Reaver's scratched gold scimitars,
        // the Praetorian's lava-core amber on black obsidian, Azrakhan's royal gold with a black-flame violet edge. Never the boss-warning reds of a telegraph.
        static readonly ClericLightLook.Pal FangIvory = new ClericLightLook.Pal("MonFangIvory", 0xEEDDB2, 0xFFF2CC, 0xFFFFFF, 0x9C8250, new Color(0.38f, 0.32f, 0.18f));
        static readonly ClericLightLook.Pal ScimitarGold = new ClericLightLook.Pal("MonScimitarGold", 0xE6C470, 0xFFEBB0, 0xFFFDF0, 0x8E6F2C, new Color(0.38f, 0.29f, 0.1f));
        static readonly ClericLightLook.Pal LavaAmber = new ClericLightLook.Pal("MonLavaAmber", 0xF0A050, 0xFFCF8A, 0xFFF3DC, 0x5E3A2A, new Color(0.42f, 0.2f, 0.06f));
        static readonly ClericLightLook.Pal TyrantGold = new ClericLightLook.Pal("MonTyrantGold", 0xE8BC5C, 0xFFE3A0, 0xFFFBEA, 0xB0502A, new Color(0.4f, 0.26f, 0.12f));

        /// <summary>Leo Sunspine Ravager (id leoSunfangRavager; Lv72 desert basilisk, redesigned 07/12 from the old lion: crouch, pounce ~2.5 tiles with the ivory fore-claws out, land and bite): three ivory-gold claw rakes, sand puffs.</summary>
        public static readonly MonsterSwingStyle SunfangPounce = new MonsterSwingStyle
        {
            // ChatGPT in-game review 07/12 P2: F2 100 / F3 140 / F4 180 ms, hit-stop 40-50 ms on F3. F1 (wind-up hold) stays windupMs 420 - 100 = 320 ms, not the suggested 220:
            // windupMs is the server's damage timing (MonsterDef), changing it needs a server rebuild.
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 100f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 140f, 180f }, SweepMs = 55f,
                CoilUnits = 2.2f, LungeUnits = 5f, ShudderMs = 60f },
            Kind = MonsterSwingKind.Claw, Pal = FangIvory, WidthH = 0.3f, Alpha = 0.9f, ReachH = 0.5f, CentreH = 0.45f, FromDeg = 70f, ToDeg = -40f, StretchX = 1.3f, ForwardH = 0.35f, LeanDeg = 30f, TailMs = 100f,
            GlintBackH = 0.3f, GlintUpH = 0.6f, GlintMs = 200f, GlintH = 0.3f, ImpactH = 1.1f, ShockH = 0.3f, Dust = 5, Sparks = 8, KickPx = 2.2f, HitStopMs = 45f, Chips = 2,
        };

        /// <summary>Leo Dune Reaver (Lv74 jackal-headed warrior, two curved greatblades crossed overhead then swept wide in front): a broad scratched-gold arc.</summary>
        public static readonly MonsterSwingStyle ReaverTwinBlades = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 90f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 190f, 200f }, SweepMs = 65f,
                CoilUnits = 1.4f, LungeUnits = 2.4f, ShudderMs = 70f },
            Kind = MonsterSwingKind.Chop, Pal = ScimitarGold, WidthH = 0.55f, Alpha = 0.9f, ReachH = 0.6f, CentreH = 0.5f, FromDeg = 120f, ToDeg = -50f, StretchX = 1.8f, LeanDeg = 40f, TailMs = 120f,
            GlintBackH = 0.4f, GlintUpH = 0.9f, GlintMs = 260f, GlintH = 0.42f, ImpactH = 1.4f, ShockH = 0.5f, Dust = 6, Sparks = 12, KickPx = 2.6f, HitStopMs = 40f, Chips = 4,
        };

        /// <summary>Leo Obsidian Praetorian (Lv76, the stone mace raised two-handed and slammed down, a shock wave runs out; design 0.9 s wind-up): a heavy lava-amber slam, wide sand shock, obsidian chips.</summary>
        public static readonly MonsterSwingStyle ObsidianMace = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 150f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 270f, 250f }, SweepMs = 72f,
                CoilUnits = 1.4f, LungeUnits = 1.8f, ShudderMs = 120f },
            Kind = MonsterSwingKind.Chop, Pal = LavaAmber, WidthH = 0.58f, Alpha = 0.82f, ReachH = 0.48f, CentreH = 0.55f, FromDeg = 100f, ToDeg = -85f, StretchX = 1.4f, LeanDeg = 22f, TailMs = 120f,
            GlintBackH = 0.2f, GlintUpH = 1.0f, GlintMs = 340f, GlintH = 0.5f, ImpactH = 1.9f, ShockH = 1.25f, Dust = 12, Sparks = 10, KickPx = 3.4f, HitStopMs = 65f, Chips = 16,
        };

        /// <summary>Leo Azrakhan, the Gilded Tyrant (Lv78 field boss, plain attack: a fore-paw swipe of the gold-armoured war lion): a wide royal-gold arc with a dark violet edge, low and heavy.</summary>
        public static readonly MonsterSwingStyle TyrantClaw = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 130f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 240f, 230f }, SweepMs = 80f,
                CoilUnits = 1.6f, LungeUnits = 3f, ShudderMs = 100f },
            Kind = MonsterSwingKind.Claw, Pal = TyrantGold, WidthH = 0.52f, Alpha = 0.88f, ReachH = 0.6f, CentreH = 0.4f, FromDeg = 80f, ToDeg = -45f, StretchX = 1.8f, ForwardH = 0.3f, LeanDeg = 40f, TailMs = 130f,
            GlintBackH = 0.4f, GlintUpH = 0.7f, GlintMs = 280f, GlintH = 0.4f, ImpactH = 1.7f, ShockH = 1.0f, Dust = 9, Sparks = 12, KickPx = 3.2f, HitStopMs = 60f, Chips = 8,
        };

        // Aries Embermaw Caldera (07/12/2026, ChatGPT design embermaw-design-chatgpt.txt): sheets drawn F1 wind-up, F2 top, F3 strike, F4 recover. Ember / basalt light on the dark volcanic
        // floor: the pangolin's hot scale-seam orange, the salamander's copper-gold claw light, the brute's dull forge red-orange, the Ravager's molten horn gold. Never the boss-warning pinks / reds.
        static readonly ClericLightLook.Pal ScaleEmber = new ClericLightLook.Pal("MonScaleEmber", 0xE8904A, 0xFFC27E, 0xFFF0D6, 0x5A3424, new Color(0.38f, 0.18f, 0.06f));
        static readonly ClericLightLook.Pal ClawCopper = new ClericLightLook.Pal("MonClawCopper", 0xE8B064, 0xFFDDA0, 0xFFFAEA, 0x7A4626, new Color(0.38f, 0.24f, 0.08f));
        static readonly ClericLightLook.Pal ForgeOrange = new ClericLightLook.Pal("MonForgeOrange", 0xE07A3C, 0xFFB070, 0xFFEAD0, 0x4A2A22, new Color(0.4f, 0.16f, 0.05f));
        static readonly ClericLightLook.Pal MoltenHorn = new ClericLightLook.Pal("MonMoltenHorn", 0xF0B050, 0xFFDC8E, 0xFFF8E2, 0x6A3420, new Color(0.42f, 0.22f, 0.06f));

        /// <summary>Aries Cindercoil Pangolin (Lv68: tucks in, curls into a spiked ball and rolls ~2.5 tiles at its target, then uncurls): a short low ember streak along the roll, ash puffs.</summary>
        public static readonly MonsterSwingStyle PangolinRoll = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 120f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 180f, 200f }, SweepMs = 60f,
                CoilUnits = 1.6f, LungeUnits = 6f, ShudderMs = 70f },
            Kind = MonsterSwingKind.Thrust, Pal = ScaleEmber, WidthH = 0.42f, Alpha = 0.8f, ReachH = 0.55f, CentreH = 0.25f, FromDeg = 10f, ToDeg = -10f, StretchX = 1.4f, ForwardH = 0.4f, LeanDeg = 0f, TailMs = 110f,
            GlintBackH = 0.2f, GlintUpH = 0.3f, GlintMs = 200f, GlintH = 0.3f, ImpactH = 1.1f, ShockH = 0.5f, Dust = 8, Sparks = 8, KickPx = 2.4f, HitStopMs = 45f, Chips = 6,
        };

        /// <summary>Aries Scorchmaw Salamander (Lv69 upright lava salamander, two quick claw swipes, half a tile forward on the second): copper-gold claw rakes.</summary>
        public static readonly MonsterSwingStyle SalamanderClaws = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 90f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 150f, 170f }, SweepMs = 55f,
                CoilUnits = 1.4f, LungeUnits = 4f, ShudderMs = 60f },
            Kind = MonsterSwingKind.Claw, Pal = ClawCopper, WidthH = 0.32f, Alpha = 0.9f, ReachH = 0.5f, CentreH = 0.55f, FromDeg = 75f, ToDeg = -45f, StretchX = 1.3f, ForwardH = 0.3f, LeanDeg = 30f, TailMs = 100f,
            GlintBackH = 0.3f, GlintUpH = 0.7f, GlintMs = 200f, GlintH = 0.3f, ImpactH = 1.1f, ShockH = 0.3f, Dust = 4, Sparks = 9, KickPx = 2.2f, HitStopMs = 40f, Chips = 2,
        };

        /// <summary>Aries Crucible Brute (Lv71, both huge upper arms raised and hammered down in front; design: ash dust and low stone chips): a heavy forge-orange slam with a wide ash shock.</summary>
        public static readonly MonsterSwingStyle BruteSlam = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 150f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 270f, 250f }, SweepMs = 72f,
                CoilUnits = 1.4f, LungeUnits = 1.6f, ShudderMs = 120f },
            Kind = MonsterSwingKind.Chop, Pal = ForgeOrange, WidthH = 0.62f, Alpha = 0.8f, ReachH = 0.46f, CentreH = 0.55f, FromDeg = 95f, ToDeg = -85f, StretchX = 1.5f, LeanDeg = 18f, TailMs = 120f,
            GlintBackH = 0.2f, GlintUpH = 1.0f, GlintMs = 340f, GlintH = 0.5f, ImpactH = 1.9f, ShockH = 1.3f, Dust = 13, Sparks = 8, KickPx = 3.4f, HitStopMs = 65f, Chips = 14,
        };

        /// <summary>Aries Magmahide Ravager (Lv70 field boss, plain attack: a sideways hook of the volcanic-stone horn, 0.45 s wind-up, 0.7 tile forward, 90 deg / 2.5 tiles): a low wide molten-gold arc.</summary>
        public static readonly MonsterSwingStyle MagmaHornHook = new MonsterSwingStyle
        {
            Timeline = new MonsterSwingTimeline { WindupFrame = 0, TopFrame = 1, TopMs = 110f, AfterFrames = new[] { 2, 3 }, AfterMs = new[] { 230f, 230f }, SweepMs = 75f,
                CoilUnits = 1.8f, LungeUnits = 4f, ShudderMs = 100f },
            Kind = MonsterSwingKind.Claw, Pal = MoltenHorn, WidthH = 0.55f, Alpha = 0.88f, ReachH = 0.6f, CentreH = 0.35f, FromDeg = 60f, ToDeg = -50f, StretchX = 1.9f, ForwardH = 0.35f, LeanDeg = 35f, TailMs = 130f,
            GlintBackH = 0.3f, GlintUpH = 0.5f, GlintMs = 260f, GlintH = 0.4f, ImpactH = 1.7f, ShockH = 1.0f, Dust = 10, Sparks = 12, KickPx = 3.2f, HitStopMs = 60f, Chips = 10,
        };
    }
}
