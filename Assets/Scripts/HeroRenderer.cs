using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// The hero's view object: ground shadow, the lean / lift transform, dash trail, mount, skill body kick and the freeze /
    /// poison tints. Since 22/12/2026 (user: "xóa hết ... các nhân vật của người chơi liên quan tới người") the game has NO human hero art: the
    /// figure drawn here is the class's Astral Kin animal still (Sprites/astral-kin/&lt;figure&gt;.png, AstralKinDemo.FigureFor), mirrored when
    /// facing left, with a code breath on idle, a hurt tint and a fall-over on death. The local hero hides these renderers and is drawn by the
    /// animated Astral Kin figure (AstralKinDemo); other heroes, previews and captures show the still.
    /// Equipment is kept as data only (weapon tier / enhance band / empty hands): it drives the Animal blade (AnimalBladeOn / AnimalBladeTier),
    /// the slash glow (WeaponGlow) and the debug look (SetGear).
    /// </summary>
    public partial class HeroRenderer : MonoBehaviour
    {
        public static readonly string[] DirNames = { "down", "up", "left", "right" };

        sealed class Part { public GearPartSpec Spec; public int Tier, Band; public bool Enhanced, Empty; }

        readonly List<Part> parts = new List<Part>(2);
        HeroClassDef cls;
        HeldGearData gear;
        HeroDashTrail dashTrail;
        SpriteRenderer body, shadow;
        Transform lean;
        const float LeanDegrees = 6f, LeanSideDip = 0.02f, LeanFrontDip = 0.05f, LeanInSeconds = 0.06f, LeanOutSeconds = 0.09f;
        float leanAngle, leanDip;
        int tier;
        bool enhanced, debugLook;
        bool offhandEmpty;

        // Animal still: Sunshore-scale ppu of the Astral Kin figures (AstralKinDemo lineup 19.35 px per unit at map unit scale 1.5).
        const float StillPpu = 19.35f * MapUnitScale.SunshoreUnits;
        /// <summary>World height of a standing hero (the old human body), a size unit some skill FX scale by.</summary>
        public const float BodyUnits = 20.5f;
        const float BreathAmp = 0.0075f, BreathPeriod = 1.6f; // +-0.75 % y-scale around the feet
        const int DeathFadeSteps = 8;                          // death = 8 virtual frames (120 ms each in HeroController)
        const float CorpseAlpha = 0.75f, CorpseTiltDeg = 80f;
        static readonly Color HurtTint = new Color(1f, 0.72f, 0.72f);
        static readonly Color CorpseTint = new Color(0.62f, 0.62f, 0.7f, 1f);
        static readonly Dictionary<string, Sprite> stills = new Dictionary<string, Sprite>();
        Sprite still;
        float breathPhase;

        public HeroClassDef Class { get { return cls; } }
        public HeldGearData Gear { get { return gear; } }
        /// <summary>Glow colour (hex) of the worn main weapon's art tier, for the slash tint; null when bare-handed or without a manifest.</summary>
        public string WeaponGlow
        {
            get
            {
                if (gear == null) return null;
                foreach (Part p in parts)
                {
                    if (p.Spec.IsOffhand || p.Empty) continue;
                    OverlayEntry[] manifest = gear.Manifest(p.Spec.Id);
                    return manifest != null && p.Tier < manifest.Length ? manifest[p.Tier].glow : null;
                }
                return null;
            }
        }
        public int Tier { get { return tier; } }
        public bool Enhanced { get { return enhanced; } }
        /// <summary>True after a Q / E / R debug override, until the equipment is synced again.</summary>
        public bool DebugLook { get { return debugLook; } }
        /// <summary>True when no offhand item is equipped.</summary>
        public bool OffhandEmpty { get { return offhandEmpty; } }
        /// <summary>Art id of the pet flying with this hero (HeroPet); null = none.</summary>
        public string PetId { get; private set; }
        public void SetPet(string petId) { PetId = petId; }
        public string TierName
        {
            get
            {
                OverlayEntry[] m = gear != null ? gear.Manifest(cls.Parts[0].Id) : null;
                return m != null && tier < m.Length ? m[tier].name : "-";
            }
        }

        /// <summary>The Animal (Astral Kin) figure shows its own painted weapon: the hero holds a weapon and held gear is not hidden (riding).</summary>
        internal bool AnimalBladeOn => (parts.Count == 0 || parts.Exists(p => !p.Spec.IsOffhand && !p.Empty)) && !HideHeldGear;
        /// <summary>Equipped weapon tier 0-9: picks the lion's painted blade (AstralKinWalkFigure.Sword.cs).</summary>
        internal int AnimalBladeTier => weaponArt;
        /// <summary>No held weapon sprite exists any more (the Animal figure draws its own): always null.</summary>
        internal SpriteRenderer MainHand { get { return null; } }
        /// <summary>Continuous phase of the current motion (HeroController.Render), read by the Animal swing pose; -1 = none.</summary>
        public float RigPhase { get; set; } = -1f;
        /// <summary>Always true: the view keeps an 8-way facing (Dir8), which the Animal figure reads.</summary>
        public bool IsSoft { get { return true; } }
        /// <summary>View-only 8-way facing (Dir8 order); -1 = the cardinal of the facing passed to Show.</summary>
        public int Dir8 { get; set; } = -1;
        /// <summary>2.5D player camera yaw (View25D.YawDeg, set by HeroController); 0 for previews and 2D maps.</summary>
        public float ViewYaw { get; set; }
        /// <summary>Dir8 as seen on screen (ViewYaw applied); -1 when unset.</summary>
        public int ScreenDir8 { get { return View25D.ScreenDir8(Dir8, ViewYaw); } }

        public void Init(HeroClassDef classDef, HeldGearData gearData)
        {
            cls = classDef;
            gear = gearData;
            shadow = ProceduralSprites.Child(transform, "Shadow", ProceduralSprites.Shadow());
            shadow.transform.localScale = new Vector3(12f, 12f, 1f);
            shadow.color = new Color(1f, 1f, 1f, 0.3f);
            lean = new GameObject("Lean").transform; // pivots on the feet; the shadow stays out of it
            lean.SetParent(transform, false);
            GroundShadowBlobs.Attach(shadow, ShadowKind.Hero, lean);
            foreach (GearPartSpec spec in cls.Parts) parts.Add(new Part { Spec = spec });
            body = ProceduralSprites.Child(lean, "Body", null);
            still = StillFor(cls);
            breathPhase = Random.value * BreathPeriod;
            dashTrail = gameObject.AddComponent<HeroDashTrail>();
            dashTrail.Init(new[] { body });
        }

        /// <summary>The class's Astral Kin still (cached), or null when the art is missing.</summary>
        static Sprite StillFor(HeroClassDef c)
        {
            string key = AstralKinDemo.FigureFor(c);
            Sprite s;
            if (stills.TryGetValue(key, out s)) return s;
            Texture2D t = Resources.Load<Texture2D>("Sprites/astral-kin/" + key);
            if (t != null)
            {
                Rect r = AstralKinDemo.StillRect(key, t, out Vector2 pivot, out float px); // cleric-deer: one cell of its pose sheet
                s = Sprite.Create(t, r, pivot, StillPpu / px);
            }
            if (s == null) Debug.LogWarning("[ZenoniaProto] hero still missing: Sprites/astral-kin/" + key);
            stills[key] = s;
            return s;
        }

        /// <summary>Leaves and fades the dash afterimages; call after the figure is drawn.</summary>
        public void TickDashTrail(bool dashing, float dtMs) { dashTrail.Tick(dashing, dtMs); }

        /// <summary>Raises the whole figure off the ground, or steps it sideways; the shadow stays down. `ground` = view-only slide on the ground (figure + shadow).</summary>
        public void Lift(float units, float sideways = 0f, Vector2 ground = default(Vector2))
        {
            lean.localPosition = new Vector3(sideways + ground.x + kickShift.x, units + ground.y + kickShift.y, 0f);
            shadow.transform.localPosition = new Vector3(ground.x, ground.y, 0f);
        }

        /// <summary>Eases the figure into its walking lean, or back upright.</summary>
        public void Lean(bool walking, int dir, float dt)
        {
            float wantAngle = !walking ? 0f : dir == 2 ? LeanDegrees : dir == 3 ? -LeanDegrees : 0f;
            int sd = ScreenDir8;
            if (walking && sd >= 0 && sd % 4 != 0) wantAngle = (sd < 4 ? -LeanDegrees : LeanDegrees) * (sd % 2 == 1 ? 0.7f : 1f);
            float wantDip = !walking ? 0f : dir == 2 || dir == 3 ? LeanSideDip : LeanFrontDip;
            float k = 1f - Mathf.Exp(-dt / (walking ? LeanInSeconds : LeanOutSeconds));
            leanAngle += (wantAngle - leanAngle) * k;
            leanDip += (wantDip - leanDip) * k;
            TickKick(dt);
            lean.localRotation = Quaternion.Euler(0f, 0f, leanAngle + kickDeg);
            lean.localScale = new Vector3(FigureK * (1f + 0.5f * kickDip), FigureK * (1f - leanDip - kickDip), 1f);
        }

        float figureScale = 1f;

        /// <summary>Draws the figure this much larger around the feet; the shadow and the hero's footprint stay. Test switch: DevStartConfig.HeroScale.</summary>
        public float FigureScale
        {
            get { return figureScale * MapUnitScale.Current; }
            set { figureScale = value; if (lean != null) lean.localScale = new Vector3(FigureK, FigureK * (1f - leanDip), 1f); }
        }

        float FigureK
        {
            get
            {
                float k = FigureScale;
                return VisualPresetManager.AnimeLight && GameSession.Hero && GameSession.Hero.View == this ? k * VisualPresetManager.HeroArtScale : k;
            }
        }

        /// <summary>Frames of an anim: the still is one pose for everything; death fades over DeathFadeSteps.</summary>
        public int FrameCount(string anim, int dir)
        {
            if (anim == null || still == null) return 0;
            return anim == "death" ? DeathFadeSteps : 1;
        }

        /// <summary>True when this anim + facing can be drawn.</summary>
        public bool HasAnim(string anim, int dir) { return FrameCount(anim, dir) > 0; }

        int weaponArt, shieldArt;
        /// <summary>Offhand art pick (debug look); kept as data.</summary>
        public int ShieldArt { get { return shieldArt; } set { shieldArt = Mathf.Max(0, value); } }

        public void SetGear(int newTier, bool newEnhanced)
        {
            int max = gear != null ? Mathf.Max(1, gear.TierCount) : 10;
            weaponArt = ((newTier % max) + max) % max;
            tier = weaponArt;
            enhanced = newEnhanced;
            debugLook = true;
            foreach (Part p in parts) { p.Tier = tier; p.Enhanced = enhanced; p.Band = enhanced ? 1 : 0; p.Empty = false; }
            offhandEmpty = false;
        }

        /// <summary>The equipment: every part keeps its own slot's item tier / band (null = nothing in that hand).</summary>
        public void SetEquipmentGear(Item weapon, Item offhand)
        {
            debugLook = false;
            weaponArt = ItemInfo.ArtTier(weapon);
            shieldArt = ItemInfo.ArtTier(offhand);
            foreach (Part p in parts)
            {
                Item item = p.Spec.IsOffhand ? offhand : weapon;
                p.Empty = item == null;
                p.Tier = ClampTier(p.Spec.Id, ItemInfo.ArtTier(item));
                p.Band = EnhanceStats.VisualBand(item);
                p.Enhanced = p.Band > 0;
            }
            Part main = parts.Find(p => !p.Spec.IsOffhand) ?? (parts.Count > 0 ? parts[0] : null);
            tier = main != null ? main.Tier : 0;
            enhanced = main != null && main.Enhanced;
            offhandEmpty = offhand == null;
        }

        int ClampTier(string part, int t)
        {
            OverlayEntry[] m = gear != null ? gear.Manifest(part) : null;
            return m != null && m.Length > 0 ? Mathf.Clamp(t, 0, m.Length - 1) : Mathf.Max(0, t);
        }

        /// <summary>Draws one frame of the animal still. orderBase = GameConfig.OrderBase(feetY).</summary>
        /// <summary>No ground shadow (the menu portrait, HeroPortraitView): the blob and any FakeSun parts under it.</summary>
        public void HideGroundShadow()
        {
            if (shadow != null) shadow.gameObject.SetActive(false);
        }

        // Other heroes (not the local player) are drawn by their animated Astral Kin figure (AstralKinRemoteFigure, 26/12/2026); the still stays for
        // previews / portraits (no HeroController), riding and death.
        HeroController owner;
        bool ownerLooked, remoteTried, shadowHiddenByRemote;
        AstralKinRemoteFigure remoteFigure;

        bool DrawRemoteFigure(string anim, int orderBase, float alpha)
        {
            if (!ownerLooked) { ownerLooked = true; owner = GetComponentInParent<HeroController>(); }
            bool use = owner != null && owner != GameSession.Hero && anim != "death" && owner.Riding == null;
            if (use && remoteFigure == null && !remoteTried) { remoteTried = true; remoteFigure = AstralKinRemoteFigure.TryCreate(cls, transform); }
            if (!use || remoteFigure == null)
            {
                remoteFigure?.SetVisible(false);
                if (shadowHiddenByRemote) { shadowHiddenByRemote = false; shadow.gameObject.SetActive(true); }
                return false;
            }
            body.sprite = null;
            if (shadow.gameObject.activeSelf) { shadowHiddenByRemote = true; shadow.gameObject.SetActive(false); }
            remoteFigure.Draw(owner, orderBase, anim == "hurt", alpha);
            return true;
        }

        void OnDestroy() { remoteFigure?.Release(); remoteFigure = null; }

        public void Show(string anim, int dir, int frame, int orderBase, float alpha)
        {
            if (DrawRemoteFigure(anim, orderBase, alpha)) return;
            float a = alpha, tilt = 0f;
            float fallen = anim == "death" ? Mathf.Clamp01((frame + 1f) / DeathFadeSteps) : 0f;
            int sd = ForceScreenRow >= 0 ? ForceScreenRow : ScreenDir8;
            bool left = sd >= 0 ? sd >= 5 : dir == 2;
            if (anim == "death") { a *= Mathf.Lerp(1f, CorpseAlpha, fallen); tilt = (left ? 1f : -1f) * CorpseTiltDeg * fallen; }
            Color c = anim == "hurt" ? HurtTint : anim == "death" ? Color.Lerp(Color.white, CorpseTint, fallen) : Color.white;
            shadow.sortingOrder = orderBase;
            shadow.color = new Color(1f, 1f, 1f, 0.3f * a);
            body.sprite = still;
            body.flipX = left;
            body.color = new Color(c.r, c.g, c.b, a);
            body.sortingOrder = orderBase + 3;
            float sy = anim == "idle" ? 1f + BreathAmp * Mathf.Sin((Time.time + breathPhase) * (2f * Mathf.PI / BreathPeriod)) : 1f;
            body.transform.localScale = new Vector3(1f, sy, 1f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }
    }
}
