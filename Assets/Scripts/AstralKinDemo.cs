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
        bool human;
        // Class hotkeys always select human artwork. F10 can then opt into the Warrior skin.
        internal static void SelectHuman()
        {
            if (activeSkin == null) return;
            activeSkin.human = true;
            activeSkin.RestoreClassic();
        }
        internal static SpriteRenderer HeldSword(HeroController hero) =>
            DrawsAnimal(hero) ? activeSkin.heroWalk?.HeldSword : null;
        static AstralKinDemo activeSkin;
        internal static bool UsesLionStance(HeroController hero) =>
            hero != null && DrawsAnimal(hero) && activeSkin.heroFigure == "warrior-lion" &&
            VisualPresetManager.AnimeLight && hero.View?.UsesGreatsword == true && hero.View.AnimalBlade != null;
        internal static bool DrawsAnimal(HeroController hero) =>
            hero == GameSession.Hero && activeSkin != null && activeSkin.isActiveAndEnabled &&
            activeSkin.heroFigure != null && !activeSkin.human;
        AstralKinRaceButton raceButton;
        readonly System.Collections.Generic.List<Renderer> hiddenRenderers = new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<Canvas> hiddenCanvases = new System.Collections.Generic.List<Canvas>();
        internal static bool HumanKey(HeroController hero) =>
            !ReleaseBuild.IsRelease && hero != null && hero.Class?.Id == HeroClass.Warrior &&
            !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift);
        string heroFigure;           // --astral-hero NAME
        SpriteRenderer heroBody, heroShadow;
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
            // its own class (AutoFigure, resolved once the hero exists). `--classic-hero` keeps the old human art (fallback / comparison).
            if (string.IsNullOrEmpty(figure) && Array.IndexOf(a, "--classic-hero") < 0) figure = AutoFigure;
            if (!lineup && string.IsNullOrEmpty(figure)) return;
            var d = root.AddComponent<AstralKinDemo>();
            d.lineup = lineup;
            d.heroFigure = string.IsNullOrEmpty(figure) ? null : figure;
            d.hideHero = Array.IndexOf(a, "--hide-hero") >= 0 || d.heroFigure != null;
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
            if (!ReleaseBuild.IsRelease && heroFigure != null && !UiWindows.ChatTyping &&
                Input.GetKeyDown(KeyCode.F10) && HumanKey(GameSession.Hero))
            {
                human = !human;
                Debug.Log("[Astral] F10 " + (human ? "Warrior human" : heroFigure));
            }
            if (!lineup || data == null || data.figures == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            IGameMap map = MapRegistry.Current;
            bool here = map != null && string.Equals(map.Id, data.map, StringComparison.OrdinalIgnoreCase);
            if (here && built == null) Build();
            else if (!here && built != null) { Destroy(built.gameObject); built = null; }
        }

        void LateUpdate()
        {
            if (!hideHero) return;
            HeroController me = GameSession.Hero;
            if (me == null) return;
            bool showHuman = human;
            if (heroBody != null && heroBody.transform.parent.gameObject.activeSelf == showHuman)
                heroBody.transform.parent.gameObject.SetActive(!showHuman);
            if (raceButton != null && raceButton.gameObject.activeSelf == showHuman)
                raceButton.gameObject.SetActive(!showHuman);
            if (showHuman) return;
            bool animalRide = me.Riding != null && me.Class?.Id == HeroClass.Warrior &&
                me.View != null && heroFigure != null &&
                (heroFigure == AutoFigure || heroFigure.StartsWith("warrior-", StringComparison.Ordinal));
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

        void OnDisable() => RestoreClassic();
        void OnDestroy()
        {
            if (activeSkin == this) activeSkin = null;
            heroWalk?.ClearBeachArt();
            heroWalk?.ReleaseBladePalette();
        }

        /// <summary>The local hero drawn as an Astral Kin figure at its feet (--astral-hero): slide + bob while moving, mirrored facing left.</summary>
        void PlaceHeroFigure(HeroController me)
        {
            if (heroBody == null)
            {
                if (heroFigure == AutoFigure) // lion of the hero's class (Battlemage = wizard art key, figures use the shown name)
                {
                    HeroClassDef cls = me.Class;
                    heroFigure = (cls != null ? cls.Title : "warrior").ToLowerInvariant() + "-lion";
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
                heroBody = ProceduralSprites.Child(go.transform, "Body", Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), ppu));
                heroPpu = ppu;
                heroWalk = AstralKinWalkFigure.TryCreate(heroFigure, ppu, heroBody.sprite);
                if (heroWalk != null) { heroWalk.Attach(heroBody); raceButton = AstralKinRaceButton.Create(transform, () => heroFigure, SwitchRace); }
                GroundShadowBlobs.Attach(heroShadow, ShadowKind.Hero, null, 0.3f, null, tex.height / ppu,
                    go.GetComponentsInChildren<SpriteRenderer>(true));
                lastFeet = me.Position;
                Debug.Log("[ZenoniaProto] --astral-hero: drawing the hero as " + heroFigure);
            }
            Vector2 feet = me.Position;
            bool moving = (feet - lastFeet).sqrMagnitude > 0.0001f;
            lastFeet = feet;
            bobPhase = moving ? bobPhase + Time.deltaTime * BobHz : 0f;
            float bob = moving ? Mathf.Abs(Mathf.Sin(bobPhase * Mathf.PI)) * BobUnits : 0f;
            Transform root = heroBody.transform.parent;
            root.position = new Vector3(feet.x, feet.y, 0f);
            // Warrior layers are authored at Sunshore scale. Keep the feet anchored across map changes.
            if (heroFigure.StartsWith("warrior-", StringComparison.OrdinalIgnoreCase))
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
                return;
            }
            heroBody.transform.localPosition = new Vector3(0f, bob, 0f);
            heroBody.flipX = me.Facing == 2; // 2 = left
            bool dead = me.IsDead;
            heroBody.enabled = heroShadow.enabled = !dead;
            int order = GameConfig.OrderBase(feet.y);
            heroShadow.sortingOrder = order;
            heroBody.sortingOrder = order + 3;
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
