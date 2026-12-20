using System;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Layered hero path (docs/character-appearance-layered-spec.md, step B): body + mask recoloured by HeroRecolor.shader, hair, headgear,
    /// weapon / offhand on per-frame grips, fist (HeroLayeredView), 8 view dirs like the RO Soft path. Step D: the default style for every class
    /// with real art (Data/hero-layered/&lt;class&gt;/class.json, Tools/build-hero-layered-game-assets.py), local hero and others alike; the class's
    /// weapon / offhand on per-frame grips (Tools/build-hero-layered-grips.py), each hidden only when that hand has nothing equipped.
    /// `--hero-style classic|rosoft` turns it off; `--layered-test` draws every non-local
    /// hero with the synthetic set (Tools/build-hero-recolor-mask.py test-sheets). Appearance (CharacterAppearanceData) picks the palette colours; heroes other than the local one
    /// get a small crowd variation from their seed: walk phase and breath offset, figure scale 0.96-1.04.
    /// </summary>
    public partial class HeroRenderer
    {
        public const string LayeredTestSet = "Data/hero-layered/test/class";
        const float CrowdScaleMin = 0.96f, CrowdScaleRange = 0.08f;

        static bool? layeredTest;
        /// <summary>`--layered-test` on the command line (or set by a capture before heroes spawn).</summary>
        public static bool LayeredTestEnabled
        {
            get { if (layeredTest == null) layeredTest = Array.IndexOf(Environment.GetCommandLineArgs(), "--layered-test") >= 0; return layeredTest.Value; }
            set { layeredTest = value; }
        }

        HeroLayeredView layered;
        float crowdScale = 1f, crowdPhase;
        /// <summary>True on preview stages: no seeded crowd figure scale (0.96-1.04 by name made equal-height heroes differ up to 8 % side by side).</summary>
        public bool NoCrowdScale;

        public const string RoFantasyRoot = "Data/hero-layered/ro-fantasy/";
        static readonly System.Collections.Generic.Dictionary<string, bool> roFantasyHas = new System.Collections.Generic.Dictionary<string, bool>();

        /// <summary>
        /// Class json of a class's layered set, or null when the layered style is off. Default: the class's own RO Fantasy body
        /// (Data/hero-layered/ro-fantasy/&lt;class&gt;/class, Tools/build-ro-fantasy-hero-game-assets.py: body per class, fixed outfit, 3 dyeable
        /// hairstyles) when it exists, else the common gender body (Tools/build-hero-layered-game-assets.py). `--hero-style layered-common` = the common body.
        /// </summary>
        public static string LayeredSetFor(HeroClassDef def)
        {
            if (def == null || !LayeredStyleEnabled) return null;
            string cls = def.Name.ToLowerInvariant();
            string testSkin = (def.Id == HeroClass.Warrior && SoftCelDemo.Active ? TestSkinSet(cls, SoftCelDemo.WarriorSkin, "--soft-cel") : null) // DEMO 14/12: idle-down soft cel redraw
                              ?? (def.Id == HeroClass.Warrior ? TestSkinSet(cls, DevStartConfig.WarriorTestSkin(), "warriorTestSkin") : null)
                              ?? (def.Id == HeroClass.Archer ? TestSkinSet(cls, DevStartConfig.ArcherTestSkin(), "archerTestSkin") : null)
                              ?? (def.Id == HeroClass.Wizard ? TestSkinSet(cls, DevStartConfig.WizardTestSkin(), "wizardTestSkin") : null)
                              ?? TestSkinSet(cls, DevStartConfig.ClassTestSkin(), "classTestSkin");
            if (testSkin != null) return testSkin;
            if (RoFantasyStyleEnabled)
            {
                bool has;
                if (!roFantasyHas.TryGetValue(cls, out has)) roFantasyHas[cls] = has = Resources.Load<TextAsset>(RoFantasyRoot + cls + "/class") != null;
                if (has) return RoFantasyRoot + cls + "/class";
            }
            return "Data/hero-layered/" + cls + "/class";
        }

        /// <summary>
        /// TEST (28/11, any class 29/11): class json of a test skin, Data/classes/&lt;cls&gt;/test-skins/&lt;skin&gt;/class (Warrior: dev-start warriorTestSkin
        /// "trickster" / "pixel" / "trickster-modular"; every class: classTestSkin "trickster-modular", Tools/build-class-trickster-modular-skin.py,
        /// idle only), or null (unset, or this class has no such skin = its normal look). Walk / attack draw the idle frame with the stand-in motion.
        /// </summary>
        static string TestSkinSet(string cls, string skin, string field)
        {
            if (skin == null) return null;
            string path = "Data/classes/" + cls + "/test-skins/" + skin + "/class";
            bool has;
            if (!roFantasyHas.TryGetValue(path, out has))
            {
                roFantasyHas[path] = has = Resources.Load<TextAsset>(path) != null;
                if (!has) Debug.LogWarning("[ZenoniaProto] dev-start " + field + " '" + skin + "' has no set at " + path + " (normal look drawn)");
            }
            return has ? path : null;
        }

        /// <summary>The local player's resolved look (last SetAppearance with local = true), for views of the same hero (bag portrait).</summary>
        public static CharacterAppearanceData LocalLook { get; private set; }

        /// <summary>True when this hero draws a layered set.</summary>
        public bool IsLayered { get { return layered != null; } }

        /// <summary>The layered drawing (null on the paper doll path); the HUD portraits measure its hair and hat (RoHudPortraits).</summary>
        public HeroLayeredView LayeredView { get { return layered; } }

        /// <summary>The look in use, colours resolved (never null after SetAppearance).</summary>
        public CharacterAppearanceData Appearance { get; private set; }

        /// <summary>Draws this hero from a layered set from now on; false (nothing changes) when the set is missing.</summary>
        public bool UseLayered(string classJson)
        {
            HeroLayeredSet set = classJson != null ? HeroLayeredSet.Load(classJson) : null;
            if (set == null || lean == null) return false;
            if (layered == null) layered = new HeroLayeredView(set, lean);
            walkDownTooSet = classJson.Contains("/test-skins/hybrid-test/"); // 12/12: Hybrid V1.0 has idle + walk down
            idleDownOnlySet = walkDownTooSet || classJson.Contains("/test-skins/greatsword-palette-test/"); // `--test-idle-down-only` applies to these skins only
            ApplyLookToLayers();
            return true;
        }

        /// <summary>
        /// The character's look: palette colours (missing ones picked from `seed`, CharacterAppearanceData.SeedFor), hairstyle, headgear.
        /// classicHair: also dye the paper doll's layered hair with a CHOSEN palette colour (other players; the local hero keeps its device dye).
        /// local: the player's own hero, never varied.
        /// </summary>
        public void SetAppearance(CharacterAppearanceData raw, string seed, bool local, bool classicHair)
        {
            if (raw == null) raw = CharacterAppearanceData.Unset(cls != null ? cls.Name : null);
            Appearance = raw.Resolved(seed);
            if (local) LocalLook = Appearance;
            if (classicHair && raw.HasHairColor) HairColor = HeroPalettes.Hair(raw.hairColorIndex);
            crowdScale = local ? 1f : CrowdScaleMin + CrowdScaleRange * CharacterAppearanceData.Unit(seed, 1);
            crowdPhase = local ? 0f : CharacterAppearanceData.Unit(seed, 2);
            if (!local) breathPhase = crowdPhase * BreathPeriod;
            if (NoCrowdScale) crowdScale = 1f; // previews (character list / select / creation): every hero at its true size, 01/12 (user: males looked bigger)
            if (raw.stored) SkinLookFromSaved(raw); // 29/11: a chosen look (creation screen, save, NetAppearance) drives the face-layer skin, not dev-start
            ApplyLookToLayers();
        }

        /// <summary>The worn hat changed (equip / unequip, ArmorLooks.FromWorn): only the headgear id of the look in use changes.</summary>
        public void SetHeadgear(int id)
        {
            if (Appearance == null || Appearance.equippedHeadgearId == id) return;
            Appearance.equippedHeadgearId = id;
            ApplyLookToLayers();
        }

        void ApplyLookToLayers()
        {
            if (layered == null || Appearance == null) return;
            Color hairC = HeroPalettes.Hair(Appearance.hairColorIndex);
            Color32[] ramp = HeroPalettes.HairRamp(Appearance.hairColorIndex);
            int style = Appearance.hairStyle;
            if (layered.Set.OwnHairRamp != null) SkinHairLook(ref hairC, ref ramp, ref style); // TEST skin with its own hair colour (HeroRenderer.LayeredSkinHair.cs)
            layered.SetLook(hairC, HeroPalettes.Outfit(Appearance.outfitColorIndex), style, Appearance.equippedHeadgearId, ramp);
        }

        /// <summary>Figure scale with the crowd variation (layered heroes only: the other paths keep their exact size).</summary>
        float FigureK
        {
            get
            {
                float k = FigureScale * (layered != null ? crowdScale : 1f);
                return VisualPresetManager.AnimeLight && GameSession.Hero && GameSession.Hero.View == this
                    ? k * VisualPresetManager.HeroArtScale : k;
            }
        }

        int LayeredFrameCount(string anim)
        {
            if (anim == null) return 0;
            if (anim == "death") return DeathFadeSteps;
            if (StandIn(anim, LayeredAnim(anim))) return StandInFrames;
            return layered.Set.Frames(LayeredAnim(anim));
        }

        // Stand-in motion (RO Fantasy class bodies before their walk / attack art exists): the idle frame hops and tilts while walking, leans
        // back then lunges toward the facing on attacks. Per frame, cell px / degrees.
        const int StandInFrames = 4;
        const float CorpseAlpha = 0.75f, CorpseTiltDeg = 80f;                 // a fallen hero lying on its side, still readable
        static readonly Color CorpseTint = new Color(0.62f, 0.62f, 0.7f, 1f); // cool grey: reads as down, not as a living hero
        static readonly float[] WalkHopPx = { 0f, 3f, 0f, 3f }, WalkTiltDeg = { 2.5f, 0f, -2.5f, 0f };
        static readonly float[] AttackLungePx = { -3f, 5f, 7f, 2f }, AttackLeanDeg = { -3f, 6f, 8f, 2f };
        static readonly float[] FaceX = { 0f, 0.7f, 1f, 0.7f, 0f, -0.7f, -1f, -0.7f }, FaceY = { -1f, -0.7f, 0f, 0.7f, 1f, 0.7f, 0f, -0.7f };

        /// <summary>A moving game anim drawn with the idle frame because the set has no art for it yet.</summary>
        static bool StandIn(string anim, string painted)
        {
            return painted == "idle" && anim != null && anim != "idle" && anim != "hurt" && anim != "death";
        }

        /// <summary>(shift in local units, tilt in degrees) of the stand-in motion at frame f.</summary>
        void StandInPose(string anim, int dir8, int f, out Vector2 shift, out float tilt)
        {
            float ppu = layered.Set.Ppu;
            f = ((f % StandInFrames) + StandInFrames) % StandInFrames;
            if (anim == "walk" || anim == "dash")
            {
                shift = new Vector2(0f, WalkHopPx[f] / ppu);
                tilt = WalkTiltDeg[f];
                return;
            }
            int d = Mathf.Clamp(dir8, 0, 7);
            shift = new Vector2(FaceX[d], FaceY[d] * 0.4f) * (AttackLungePx[f] / ppu);
            tilt = -FaceX[d] * AttackLeanDeg[f]; // lean toward the side it strikes (clockwise = right)
        }

        /// <summary>
        /// Painted anim of a game anim: idle (idle, hurt, death), walk (walk, dash), combo step N -> attackN when painted (else attack1/2/3, step 4 cycles back to attack1),
        /// any other action (skill / cast pose, spin) -> attack2 (the thrust / point), else what the set resolves (test set: attack1 only).
        /// </summary>
        string LayeredAnim(string anim)
        {
            HeroLayeredSet set = layered.Set;
            if (anim == null || anim == "idle" || anim == "hurt" || anim == "death" || anim == "walk" || anim == "dash") return set.Resolve(anim);
            if (anim == "ride") return set.HasAnim("ride") ? "ride" : set.Resolve("idle"); // seated rider body (HeroRenderer.Mount.cs)
            if (set.HasAnim("attack") && !set.HasAnim("attack1")) return "attack"; // RO Fantasy bodies: one lock-target attack for every combo step / skill pose
            int step = cls.ComboAnims != null ? Array.IndexOf(cls.ComboAnims, anim) : -1;
            // a set painting every combo step (V6.2 Mechanic combo 02/12: attack1-4, the 4th fires the back cannon) plays its own step N;
            // otherwise step 4 cycles back to attack1
            string want = step >= 0 ? (set.HasAnim("attack" + (step + 1)) ? "attack" + (step + 1) : "attack" + (step % 3 + 1)) : set.HasAnim(anim) ? anim : "attack2";
            return set.HasAnim(want) ? want : set.Resolve(anim);
        }

        /// <summary>The main hand holds something: a non-offhand part with an item (SetEquipmentGear / SetGear), or no paper-doll parts at all.</summary>
        internal bool UsesGreatsword => layered != null && layered.Set.HasAnim("cyclone");
        internal int AnimalBladeTier => weaponArt;
        internal Sprite AnimalBlade => LayeredWeaponOn && !HideHeldGear ? layered.Set.Weapon("weapon", 0, weaponArt) : null;
        bool LayeredWeaponOn { get { return parts.Count == 0 || parts.Exists(p => !p.Spec.IsOffhand && !p.Empty); } }

        /// <summary>A skill pose's frame is counted on its classic sheet: spread it over the painted attack's frames.</summary>
        int PoseFrame(string anim, string painted, int frame, int n)
        {
            if (painted == anim || (cls.ComboAnims != null && Array.IndexOf(cls.ComboAnims, anim) >= 0)) return frame;
            Sprite[][] g;
            int orig = armed.TryGetValue(anim, out g) && g != null && g.Length > 0 && g[0] != null ? g[0].Length : 0;
            return orig > n ? frame * n / orig : frame;
        }

        /// <summary>The Warrior palette-test skin is drawn (UseLayered): with `--test-idle-down-only` it always shows its idle-down redraw.</summary>
        bool idleDownOnlySet;
        /// <summary>The Warrior hybrid-test skin: with `--test-idle-down-only` walking / dashing keeps its walk-DOWN frames (any facing).</summary>
        bool walkDownTooSet;

        void ShowLayered(string anim, int dir, int frame, int orderBase, float alpha)
        {
            // TEST (12/12/2026): every anim / facing draws the idle-down frame (motion, combat and FX unchanged), so the redraw is always visible;
            // the hybrid-test skin walks with its walk-down frames
            bool idleDownOnly = idleDownOnlySet && anim != "death" && DevStartConfig.TestIdleDownOnly();
            if (idleDownOnly)
            {
                if (walkDownTooSet && (anim == "walk" || anim == "dash")) anim = "walk";
                else { anim = "idle"; frame = 0; }
            }
            body.sprite = null;
            handOver.sprite = null;
            if (headLayer != null) headLayer.Hide();
            foreach (Part p in parts) { p.Sr.sprite = null; if (p.Fx != null) p.Fx.Hide(); }
            motion = anim == "idle" ? 0 : anim == "walk" ? 1 : 2;
            if (TryShowRig(anim, dir, frame, orderBase, alpha)) return; // `--hero-rig` TEST (HeroRenderer.Rig.cs)
            TickWings(anim); // worn wings: hover height + flap (HeroRenderer.Wings.cs)
            string painted = HoverAnim(LayeredAnim(anim), anim);
            int n = layered.Set.Frames(painted);
            float a = alpha;
            Vector2 shift = Vector2.zero;
            float tilt = 0f;
            if (StandIn(anim, painted) && !HoverMoving(anim)) // gliding on wings without a painted "fly": no walk hop
            {
                int f = anim == "walk" || anim == "dash" ? frame + Mathf.FloorToInt(crowdPhase * StandInFrames) : PoseFrame(anim, "attack-stand-in", frame, StandInFrames);
                StandInPose(anim, SoftRow(dir), f, out shift, out tilt);
                frame = 0;
            }
            if (painted == "fly" || HoverMoving(anim)) tilt += FlyLeanDeg(SoftRow(dir)); // wings: lean into the flight (HeroRenderer.Wings.cs)
            // Dead (19/12/2026): a fallen hero now lies there until "Return to town" or a Divine Ascension, so the layered body (no death art yet)
            // no longer fades to nothing: it topples over (tilt to the facing side) and settles grey and a little see-through.
            float fallen = anim == "death" ? Mathf.Clamp01((frame + 1f) / DeathFadeSteps) : 0f;
            if (anim == "death") { a *= Mathf.Lerp(1f, CorpseAlpha, fallen); tilt += (FaceX[SoftRow(dir) & 7] < 0f ? 1f : -1f) * CorpseTiltDeg * fallen; frame = 0; }
            else if (painted.StartsWith("attack", StringComparison.Ordinal)) frame = PoseFrame(anim, painted, frame, n);
            else if (painted == "fly" && n > 1) frame = Mathf.FloorToInt((Time.time + breathPhase) * n / HoverFlyPeriod) % n; // 4 frames over 0.8 s (ChatGPT)
            else if (painted == "walk" && n > 1) frame = (frame + Mathf.FloorToInt(crowdPhase * n)) % n; // crowd: not every walker steps in time
            Color c = anim == "hurt" ? HurtTint : anim == "death" ? Color.Lerp(Color.white, CorpseTint, fallen) : Color.white;
            shadow.sortingOrder = orderBase;
            shadow.color = new Color(1f, 1f, 1f, 0.3f * a);
            HoverShadow(); // hovering on wings: smaller, lighter ground blob (HeroRenderer.Wings.cs)
            float sy = painted == "idle" && anim != "death" ? 1f + BreathAmp * Mathf.Sin((Time.time + breathPhase) * (2f * Mathf.PI / BreathPeriod)) : 1f;
            layered.Show(painted, idleDownOnly ? 0 : SoftRow(dir), frame, orderBase, new Color(c.r, c.g, c.b, a), sy, LayeredWeaponOn && !HideHeldGear, !offhandEmpty && !HideHeldGear, shift, tilt); // riding hides both (HeroRenderer.Mount.cs)
        }
    }
}
