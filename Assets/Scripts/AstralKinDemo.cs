using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// DEMO (14/12/2026, user: "put all those characters on the soft cel beach and open the game for me to see"). `--astral-lineup` (dev builds
    /// only) stands the 18 Astral Kin idle-DOWN figures (6 classes x lion / rabbit / fox, ChatGPT v3 direction + Astral Kin Style Bible V1.0,
    /// docs/reference/art-direction/astral-kin-style-bible/) as static props on the open sand south of Beach 1's shipwreck (world anchor in
    /// Resources/Data/astral-kin/lineup.json, Tools/build-astral-kin-figures.py): one whole PNG each, no layers, no collision, ground + contact
    /// shadow, sorted by feet like the villagers. Built whenever the map on screen is the json's map (any spawn, any save, after the character
    /// screens: a normal launch reaches the map only after the player picks a hero), removed when another map is shown.
    /// `--hide-hero` (captures of the lineup): the local hero's renderers are switched off every frame.
    /// `--astral-hero NAME` (user 14/12: "make me the Warrior lion"): the local hero is DRAWN as the figure Sprites/astral-kin/NAME (e.g.
    /// warrior-lion): its own renderers (body, wings, weapon) are switched off and the figure follows its feet with the lineup's ppu and
    /// shadows; only the idle-down picture exists, so walking slides it with a small code bob, facing left mirrors it, attacks keep the pose
    /// (combat, weapon FX and skills run as usual). Works with or without --astral-lineup / --soft-cel.
    /// Without the flags nothing is created.
    /// </summary>
    public sealed class AstralKinDemo : MonoBehaviour
    {
        [Serializable] class Figure { public string sprite, name; }
        [Serializable] class Lineup { public string map = "sunshoreBeach1"; public float ppu = 19.35f, spacingX = 34f, spacingY = 44f, offsetX = 0f, offsetY = 40f; public int columns = 6; public float[] anchor; public Figure[] figures; } // anchor [x, y]: world point of the grid (else the hero's spot)

        Lineup data;
        Transform built;
        float nextCheck;
        bool hideHero, lineup;
        // Class hotkeys F1-F6 select that class's animal (user 22/12/2026: "gắn nó vào từng f1=>f6"). The F10 human toggle and
        // `--classic-hero` were removed the same day (user: "F10 gỡ luôn"): the local hero is always drawn as its animal.
        internal static SpriteRenderer HeldSword(HeroController hero) =>
            DrawsAnimal(hero) ? activeSkin.heroWalk?.HeldSword : null;
        static AstralKinDemo activeSkin;
        /// <summary>Pixels per unit of the animated figures (lineup.json ppu / hero scale): the local hero and every other hero (AstralKinRemoteFigure) share it.</summary>
        internal static float FigurePpu => (activeSkin != null && activeSkin.data != null ? activeSkin.data.ppu : 12.901788f) / Mathf.Max(0.1f, DevStartConfig.HeroScale());
        /// <summary>Root scale of the animated figures on the current map (same rule as PlaceHeroFigure).</summary>
        internal static float FigureRootScale => MapUnitScale.Current / MapUnitScale.SunshoreUnits * VisualPresetManager.HeroArtScale;

        internal static bool DeerLotus(HeroController hero, out Vector2 point)
        {
            point=default;
            if (!hero || !DrawsAnimal(hero) || activeSkin.deerCleric==null) return false;
            Vector2 tip=hero.Facing==0 ? new Vector2(2,152) : hero.Facing==1 ? new Vector2(120,200) :
                new Vector2(hero.Facing==2 ? -144 : 144,166);
            point=hero.Position+tip*(1.51f/activeSkin.heroPpu*activeSkin.heroBody.transform.parent.lossyScale.x);
            return true;
        }
        /// <summary>World point of the fox Archer's arrow rest on the drawn bow (release pose of the hero's facing): the basic arrow is DRAWN
        /// from there (ComboProjectile launchOffset); the shot's sim start / range stay RangedAimRules' (shared with the server).</summary>
        internal static bool FoxBowNock(HeroController hero, out Vector2 point)
        {
            point = default;
            if (!hero || !DrawsAnimal(hero) || activeSkin.foxArcher == null || activeSkin.heroBody == null) return false;
            point = hero.Position + activeSkin.foxArcher.BowRest(hero.Facing) * activeSkin.heroBody.transform.parent.lossyScale.x;
            return true;
        }
        /// <summary>Astral Kin figure of a class: Sprites/astral-kin/&lt;name&gt;.png (the still drawn for every hero, HeroRenderer).</summary>
        internal static string FigureFor(HeroClassDef cls)
        {
            HeroClass id = cls != null ? cls.Id : HeroClass.Warrior;
            return id == HeroClass.Mechanic ? "mechanic-rabbit" :
                id == HeroClass.Cleric ? "cleric-deer" :
                id == HeroClass.Archer ? "archer-fox" :
                id == HeroClass.Wizard ? "battlemage-cat" :   // Battlemage (wizard id) = purple cat mage, 22/12/2026
                id == HeroClass.Assassin ? "assassin-wolf" :  // grey wolf, twin daggers, 22/12/2026
                "warrior-lion";
        }
        /// <summary>The part of Sprites/astral-kin/&lt;figure&gt;.png that is ONE standing figure, with its feet pivot and how many still-pixels one of its pixels counts as.
        /// Every figure PNG is a single still except cleric-deer, a 4x4 pose sheet (AstralDeerCleric): its idle-down cell (pose 0, drawn 1.51x). 23/12/2026 the menu portrait
        /// and the HUD head showed the whole deer sheet ("con deer cleric bị lỗi hiển thị 1 đống sprite").</summary>
        internal static Rect StillRect(string figure, Texture2D t, out Vector2 feetPivot, out float pxScale)
        {
            if (figure == "cleric-deer" && t.width >= 274 && t.height >= 309)
            {
                Rect r = new Rect(50, t.height - 309, 224, 309);
                feetPivot = new Vector2((159 - 50) / r.width, (309 - 294) / r.height);
                pxScale = 1.51f;
                return r;
            }
            feetPivot = new Vector2(0.5f, 0f);
            pxScale = 1f;
            return new Rect(0, 0, t.width, t.height);
        }

        internal static bool UsesLionStance(HeroController hero) =>
            hero != null && DrawsAnimal(hero) && activeSkin.heroFigure == "warrior-lion" &&
            hero.View != null && hero.View.AnimalBladeOn; // planted lion stance while it holds its painted blade (any visual preset)
        internal static bool DrawsAnimal(HeroController hero) =>
            hero == GameSession.Hero && activeSkin != null && activeSkin.isActiveAndEnabled &&
            activeSkin.heroFigure != null;
        AstralKinRaceButton raceButton;
        readonly System.Collections.Generic.List<Renderer> hiddenRenderers = new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<Canvas> hiddenCanvases = new System.Collections.Generic.List<Canvas>();
        string heroFigure;           // --astral-hero NAME
        string requestedFigure;      // what the command line asked for (AutoFigure by default), reapplied when the hero is respawned
        HeroController figureOwner;  // hero the figure was built for; a class switch (F1-F6) may respawn it or reuse it with a new class
        HeroClass figureClass;       // class the figure was built for
        SpriteRenderer heroBody, heroShadow;
        AstralRabbitMechanic rabbitMechanic;
        AstralDeerCleric deerCleric;
        AstralFoxArcher foxArcher;
        AstralCatBattlemage catBattlemage;
        AstralWolfAssassin wolfAssassin;
        MechanicV4IdleTest.Overlay v4Idle; // Delete: V4 Cozy Storybook idle-down test (24/12/2026)
        AstralSeatedRider seatedRider; // rabbit / cat / fox / deer sitting on a mount (null = no seated sheet: walks on the ground as before)
        AstralKinWalkFigure heroWalk; // layered 4-direction walk (AstralKinWalkFigure.cs) when its data exists for this figure
        float heroPpu;
        static readonly string[] Races = { "lion", "rabbit", "fox" }; // race switch order (AstralKinRaceButton)
        const string AutoFigure = "<auto-lion>"; // default (no --astral-hero): "<class>-lion", picked when the hero exists
        Vector2 lastFeet;
        float bobPhase;
        const float BobUnits = 0.9f, BobHz = 3.2f; // walk bob of the sliding figure (world units, cycles per second)

        /// <summary>Adds the spawner when `--astral-lineup` is on the command line (Bootstrap, after the session started).</summary>
        public static void AttachIfRequested(GameObject root)
        {
            string[] a = Bootstrap.LaunchArgs ?? Environment.GetCommandLineArgs();
            int h = Array.IndexOf(a, "--astral-hero");
            string figure = h >= 0 && h + 1 < a.Length ? a[h + 1].Trim().ToLowerInvariant() : null;
            bool lineup = Array.IndexOf(a, "--astral-lineup") >= 0 && !ReleaseBuild.IsRelease;
            // 16/12/2026, user: "gắn nhân vật sư tử vào luôn nha ko xài nhân vật cũ nữa": with no --astral-hero the hero is drawn as the lion of
            // its own class (AutoFigure, resolved once the hero exists). Always on: `--classic-hero` was removed 22/12/2026.
            if (string.IsNullOrEmpty(figure)) figure = AutoFigure;
            var d = root.AddComponent<AstralKinDemo>();
            d.lineup = lineup;
            d.heroFigure = d.requestedFigure = figure;
            d.hideHero = true;
        }

        void Awake()
        {
            activeSkin = this;
            gameObject.AddComponent<ClassicHeroRestore>().owner = this;
            TextAsset ta = Resources.Load<TextAsset>("Data/astral-kin/lineup");
            data = ta != null ? JsonUtility.FromJson<Lineup>(ta.text) : null;
            if (data == null || data.figures == null) Debug.LogWarning("[ZenoniaProto] --astral-lineup: Data/astral-kin/lineup missing");
            else Debug.Log("[ZenoniaProto] --astral-lineup: " + data.figures.Length + " figures for map " + data.map);
        }

        void Update()
        {
            if (!lineup || data == null || data.figures == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            IGameMap map = MapRegistry.Current;
            bool here = map != null && string.Equals(map.Id, data.map, StringComparison.OrdinalIgnoreCase);
            if (here && built == null) Build();
            else if (!here && built != null) { Destroy(built.gameObject); built = null; }
        }

        void LateUpdate()
        {
            HeroController me = GameSession.Hero;
            if (me == null) return;
            // ReferenceEquals: the old hero is destroyed on a class switch and Unity's == then reports it as null.
            if (requestedFigure != null && !ReferenceEquals(figureOwner, null) &&
                (!ReferenceEquals(figureOwner, me) || me.Class?.Id != figureClass)) RebuildForNewHero(me);
            if (!hideHero) return;
            // The mount stays visible when the figure sits on it: the Warrior (own seated layers) or a figure with a seated sheet (AstralSeatedRider).
            bool animalRide = me.Riding != null && me.View != null && heroFigure != null &&
                ((me.Class?.Id == HeroClass.Warrior && (heroFigure == AutoFigure || heroFigure.StartsWith("warrior-", StringComparison.Ordinal))) ||
                 seatedRider != null);
            foreach (Renderer r in me.GetComponentsInChildren<Renderer>(true))
                if (r.enabled && (!animalRide || !me.View.IsAnimalMountPart(r))) { hiddenRenderers.Add(r); r.enabled = false; }
            foreach (Canvas c in me.GetComponentsInChildren<Canvas>(true))
                if (c.enabled) { hiddenCanvases.Add(c); c.enabled = false; }
            if (heroFigure != null) PlaceHeroFigure(me);
        }

        // Restore only components hidden by the skin before the next simulation update.
        internal void RestoreClassic()
        {
            foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
            foreach (Canvas c in hiddenCanvases) if (c != null) c.enabled = true;
            hiddenRenderers.Clear();
            hiddenCanvases.Clear();
        }

        /// <summary>The hero was respawned (F1-F6 class switch): drop the old figure and pick the new class's animal
        /// (an explicit --astral-hero figure is kept only while the class still matches it).</summary>
        void RebuildForNewHero(HeroController me)
        {
            hiddenRenderers.Clear();
            hiddenCanvases.Clear();
            ReleaseFigure();
            string cls = me.Class != null ? me.Class.Title.ToLowerInvariant() + "-" : "";
            heroFigure = requestedFigure == AutoFigure || !requestedFigure.StartsWith(cls, StringComparison.Ordinal) ? AutoFigure : requestedFigure;
            hideHero = true;
            figureOwner = null;
        }

        void ReleaseFigure()
        {
            heroWalk?.ClearBeachArt();
            heroWalk?.ReleaseBladePalette();
            rabbitMechanic?.Release();
            deerCleric?.Release();
            foxArcher?.Release();
            catBattlemage?.Release();
            wolfAssassin?.Release();
            seatedRider?.Release(); seatedRider = null;
            heroWalk = null; rabbitMechanic = null; deerCleric = null; foxArcher = null; catBattlemage = null; wolfAssassin = null;
            if (raceButton != null) { Destroy(raceButton.gameObject); raceButton = null; }
            if (heroBody != null) Destroy(heroBody.transform.parent.gameObject);
            heroBody = heroShadow = null;
        }

        void OnDisable() => RestoreClassic();
        void OnDestroy()
        {
            if (activeSkin == this) activeSkin = null;
            ReleaseFigure();
        }

        /// <summary>The local hero drawn as an Astral Kin figure at its feet (--astral-hero): slide + bob while moving, mirrored facing left.</summary>
        void PlaceHeroFigure(HeroController me)
        {
            if (heroBody == null)
            {
                figureOwner = me;
                figureClass = me.Class != null ? me.Class.Id : HeroClass.Warrior;
                if (heroFigure == AutoFigure) // lion of the hero's class (Battlemage = wizard art key, figures use the shown name)
                {
                    heroFigure = FigureFor(me.Class);
                    if (Resources.Load<Texture2D>("Sprites/astral-kin/" + heroFigure) == null) { Debug.LogWarning("[ZenoniaProto] astral hero: no " + heroFigure + ", keeping the classic art"); heroFigure = null; hideHero = false; return; }
                }
                Texture2D tex = Resources.Load<Texture2D>("Sprites/astral-kin/" + heroFigure);
                if (tex == null) { Debug.LogWarning("[ZenoniaProto] --astral-hero: missing Sprites/astral-kin/" + heroFigure); heroFigure = null; return; }
                float ppu = (data != null ? data.ppu : 19.35f) / Mathf.Max(0.1f, DevStartConfig.HeroScale());
                var go = new GameObject("AstralKinHero_" + heroFigure);
                // World Integration V1.1 step 3 (16/12): the hero's ground shadow is a FakeSun blob like every monster (map profile colour,
                // contact + cast along the map's sun); this sprite only draws with `--shadows off`. The two black ellipses of the demo are gone.
                heroShadow = ProceduralSprites.Child(go.transform, "Shadow", ProceduralSprites.Shadow());
                heroShadow.transform.localScale = new Vector3(10f, 10f, 1f); // ~12 units of body under the 17-unit-wide figure (cape / tail excluded): contact ~ the two shoes
                heroShadow.color = new Color(0f, 0f, 0f, 0.3f);
                heroBody = ProceduralSprites.Child(go.transform, "Body", heroFigure=="cleric-deer" ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), ppu));
                heroPpu = ppu;
                if (heroFigure=="cleric-deer")
                {
                    var shader=Resources.Load<Shader>("Shaders/AstralDeer");
                    deerCleric=new AstralDeerCleric(heroBody,tex,ppu,shader);
                }
                else if (heroFigure == "mechanic-rabbit") rabbitMechanic = AstralRabbitMechanic.Create(heroBody, ppu);
                else if (heroFigure == "archer-fox" && (foxArcher = AstralFoxArcher.Create(heroBody, ppu)) != null) { }
                else if (heroFigure == "battlemage-cat" && (catBattlemage = AstralCatBattlemage.Create(heroBody, ppu)) != null) { }
                else if (heroFigure == "assassin-wolf" && (wolfAssassin = AstralWolfAssassin.Create(heroBody, ppu)) != null) { }
                else heroWalk = AstralKinWalkFigure.TryCreate(heroFigure, ppu, heroBody.sprite);
                if (rabbitMechanic != null || deerCleric != null || foxArcher != null || catBattlemage != null)
                    seatedRider = AstralSeatedRider.TryCreate(heroFigure, go.transform, ppu, heroShadow);
                v4Idle = new MechanicV4IdleTest.Overlay(go.transform, heroShadow);   // Delete: V4 Cozy Storybook idle-down test (24/12/2026)
                if (heroWalk != null) { heroWalk.Attach(heroBody); raceButton = AstralKinRaceButton.Create(transform, () => heroFigure, SwitchRace); }
                GroundShadowBlobs.Attach(heroShadow, ShadowKind.Hero, null, 0.3f, null, deerCleric!=null ? 444f/ppu : tex.height / ppu,
                    go.GetComponentsInChildren<SpriteRenderer>(true));
                lastFeet = me.Position;
                Debug.Log("[ZenoniaProto] --astral-hero: drawing the hero as " + heroFigure);
            }
            Vector2 feet = me.Position;
            bool moving = (feet - lastFeet).sqrMagnitude > 0.0001f;
            lastFeet = feet;
            v4Idle?.Restore();
            bobPhase = moving ? bobPhase + Time.deltaTime * BobHz : 0f;
            float bob = moving ? Mathf.Abs(Mathf.Sin(bobPhase * Mathf.PI)) * BobUnits : 0f;
            Transform root = heroBody.transform.parent;
            root.position = new Vector3(feet.x, feet.y, 0f);
            // Warrior layers are authored at Sunshore scale. Keep the feet anchored across map changes.
            if (deerCleric != null || rabbitMechanic != null || foxArcher != null || catBattlemage != null || wolfAssassin != null || heroFigure.StartsWith("warrior-", StringComparison.OrdinalIgnoreCase))
            {
                float scale = MapUnitScale.Current / MapUnitScale.SunshoreUnits * VisualPresetManager.HeroArtScale;
                root.localScale = new Vector3(scale, scale, 1f);
            }
            if (heroWalk != null) // layered walk: frames carry their own bob, 4-way facing, no mirroring
            {
                int ord = GameConfig.OrderBase(feet.y);
                heroShadow.enabled = !me.IsDead && me.Riding == null;
                heroShadow.sortingOrder = ord;
                heroWalk.Update(me, moving, me.IsDead, ord);
                v4Idle?.Apply(me, moving, heroFigure, heroPpu, ord, heroWalk); // R5 poses on the rig's timeline + tween / squash / lean (fx in sync)
                return;
            }
            if (seatedRider != null)
            {
                int seatOrder = GameConfig.OrderBase(feet.y);
                bool sits = seatedRider.Draw(me, seatOrder);
                heroShadow.enabled = !me.IsDead && !sits; // the mount has its own ground blob
                heroShadow.sortingOrder = seatOrder;
                if (sits) return;
            }
            if (deerCleric != null) deerCleric.Draw(me,moving);
            else if (rabbitMechanic != null) rabbitMechanic.Draw(me, moving);
            else if (foxArcher != null) foxArcher.Draw(me, moving);
            else if (catBattlemage != null) catBattlemage.Draw(me, moving);
            else if (wolfAssassin != null) wolfAssassin.Draw(me, moving);
            else
            {
                heroBody.transform.localPosition = new Vector3(0f, bob, 0f);
                heroBody.flipX = me.Facing == 2;
            }
            bool dead = me.IsDead;
            heroBody.enabled = heroShadow.enabled = !dead;
            int order = GameConfig.OrderBase(feet.y);
            heroShadow.sortingOrder = order;
            heroBody.sortingOrder = order + 3;
            if (rabbitMechanic == null || !rabbitMechanic.UsingR4) v4Idle?.Apply(me, moving, heroFigure, heroPpu, order); // R4 sheets draw the rabbit's idle themselves // R4 sheets draw the rabbit's idle themselves
        }

        /// <summary>Race button / key Y: next race of the same class (warrior-lion -> -rabbit -> -fox), idle figure + walk layers swap now.</summary>
        void SwitchRace()
        {
            if (heroWalk == null || heroFigure == null) return;
            int dash = heroFigure.LastIndexOf('-');
            string cls = heroFigure.Substring(0, dash), race = heroFigure.Substring(dash + 1);
            string next = Races[(Array.IndexOf(Races, race) + 1) % Races.Length];
            Texture2D tex = Resources.Load<Texture2D>("Sprites/astral-kin/" + cls + "-" + next);
            if (tex == null) return;
            Sprite idle = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), heroPpu);
            if (!heroWalk.SetRace(next, idle)) return;
            heroFigure = cls + "-" + next;
            Debug.Log("[ZenoniaProto] --astral-hero: race switched to " + heroFigure);
        }

        void Build()
        {
            HeroController me = GameSession.Hero;
            bool anchored = data.anchor != null && data.anchor.Length == 2;
            if (!anchored && me == null) return; // no fixed spot and no hero yet: try again on the next check
            Vector2 home = anchored ? new Vector2(data.anchor[0], data.anchor[1]) : me.Position;
            float ppu = data.ppu / Mathf.Max(0.1f, DevStartConfig.HeroScale()); // same on-screen size as the heroes (FigureScale)
            int cols = Mathf.Max(1, data.columns);
            built = new GameObject("AstralKinLineup").transform;
            int made = 0;
            for (int i = 0; i < data.figures.Length; i++)
            {
                Figure f = data.figures[i];
                Texture2D tex = Resources.Load<Texture2D>(f.sprite);
                if (tex == null) { Debug.LogWarning("[ZenoniaProto] --astral-lineup: missing " + f.sprite); continue; }
                int c = i % cols, r = i / cols;
                Vector2 feet = home + new Vector2(data.offsetX + (c - (cols - 1) * 0.5f) * data.spacingX, data.offsetY + r * data.spacingY); // spacingY < 0: rows run south
                var go = new GameObject("AstralKin_" + f.name);
                go.transform.SetParent(built, false);
                go.transform.position = new Vector3(feet.x, feet.y, 0f);
                int order = GameConfig.OrderBase(feet.y);
                // ChatGPT in-game R1 (14/12): the round blob read as a cushion -> narrower (-18 %), flatter (-28 %), lighter (-20 %), plus a
                // small soft contact shadow right under the shoes (alpha 0.2)
                SpriteRenderer shadow = ProceduralSprites.Child(go.transform, "Shadow", ProceduralSprites.Shadow());
                shadow.transform.localScale = new Vector3(10f, 10f, 1f);
                shadow.color = new Color(0f, 0f, 0f, 0.3f);
                shadow.sortingOrder = order;
                GroundShadowBlobs.Attach(shadow, ShadowKind.Hero, null, 0.3f, null, tex.height / ppu); // same FakeSun blob as the playing hero (16/12)
                Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), ppu);
                SpriteRenderer body = ProceduralSprites.Child(go.transform, "Body", s);
                body.sortingOrder = order + 3;
                made++;
            }
            Debug.Log("[ZenoniaProto] --astral-lineup: built " + made + " figures at " + home);
        }
    }
}
