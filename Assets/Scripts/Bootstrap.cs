using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Zero-setup entry point: runs after any scene loads (Play on the default empty scene works) and builds the whole
    /// prototype at runtime -- camera, the start map's ground / props / villagers, monsters, HUD (IMGUI + UGUI RPG block) and the class select that spawns the hero.
    /// </summary>
    public static class Bootstrap
    {
        const string RootName = "ZenoniaProto";
        public static string[] LaunchArgs { get; private set; }

#if UNITY_EDITOR
        const string EditorSweetLionTestKey = "Zenonia.PlayTest.SweetCitadelWarriorLion";

        static string[] WithEditorPlayTest(string[] cmd)
        {
            if (!UnityEditor.EditorPrefs.GetBool(EditorSweetLionTestKey, false)) return cmd;
            UnityEditor.EditorPrefs.DeleteKey(EditorSweetLionTestKey);
            string[] test = { "--map", "sweetCitadel1", "--class", "warrior", "--astral-hero", "warrior-lion", "--god" };
            var combined = new string[cmd.Length + test.Length];
            cmd.CopyTo(combined, 0);
            test.CopyTo(combined, cmd.Length);
            return combined;
        }
#endif

        /// <summary>
        /// TEST (28/11): dev-start.json "startMap" acts as `--map &lt;id&gt;` for an offline normal start when the command line names no map.
        /// A map that only exists with the pre-Taurus maps (Frost Hollow) also turns them on, as `--legacy-maps` would.
        /// </summary>
        static string[] WithDevStartMap(string[] cmd, bool captureRun)
        {
            string map = DevStartConfig.StartMap();
            if (map == null || captureRun || !NetMode.IsOffline || Array.IndexOf(cmd, "--map") >= 0) return cmd;
            if (MapRegistry.FindLaunch(map) == null) ZenoniaProto.Rpg.WorldFlags.LegacyEnabled = true;
            if (MapRegistry.FindLaunch(map) == null) { Debug.LogWarning("[ZenoniaProto] dev-start startMap '" + map + "' is not a map"); return cmd; }
            var withMap = new string[cmd.Length + 2];
            cmd.CopyTo(withMap, 0);
            withMap[cmd.Length] = "--map";
            withMap[cmd.Length + 1] = map;
            return withMap;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (GameObject.Find(RootName) != null) return; // already built (e.g. scene reloaded)

            string[] cmd = Environment.GetCommandLineArgs();
#if UNITY_EDITOR
            cmd = WithEditorPlayTest(cmd);
#endif
            NetMode.Current = NetMode.ParseMode(cmd);
            NetLaunchArgs.Parse(cmd);
            bool captureRun = DebugCapture.Requested(cmd);
            if (captureRun) ZenoniaProto.Rpg.WorldFlags.LegacyEnabled = true; // the debug captures and bots were written for the pre-Taurus maps (Frost Hollow's tiles)
            cmd = WithDevStartMap(cmd, captureRun);
            LaunchArgs = cmd;
            MapRegistry.ParseLaunch(cmd, captureRun); // --map <id>; offline normal start = MapRegistry.StartMapId (Taurus), --legacy-maps brings the old maps back
            bool headless = NetMode.IsHeadless;
            bool paced = headless || (Application.isBatchMode && !NetMode.IsOffline); // dedicated server and unattended bot clients run at 30 fps, no vsync
            if (!NetMode.IsOffline) ZenoniaProto.Rpg.SaveStore.Enabled = false; // online play never touches the offline saves

            // Smoothness first: present on every vblank, never throttle, keep running when the Editor loses focus.
            // A dedicated server has no display: it paces itself at the 30 Hz sim tick instead.
            QualitySettings.vSyncCount = paced ? 0 : 1;
            Application.targetFrameRate = paced ? NetLaunchArgs.TickRate : Application.isMobilePlatform ? 60 : -1; // phones ignore vSyncCount and default to 30 fps
            if (Application.isMobilePlatform) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.runInBackground = true;
            GraphicsQuality.Apply(); // Settings > Graphics (Low / Medium / High): MSAA, anisotropic; 3D maps read it for shadows / grass

            // Static state survives play sessions when Domain Reload is disabled in Editor settings.
            Monster.ResetStatics();
            ZoneHost.ResetState();
            LocalPlayer.ResetState();
            GameClock.ResetState();
            DamageNumber.ResetState();
            CameraFollow.ResetState();
            GearOverlays.ResetState();
            HeldGlowBaker.ResetState();
            LootDrop.ResetStatics();
            NetEventBus.ResetState();
            LootSprites.ResetState();
            HeadgearArt.ResetState();
            ItemEnhanceSlotFx.ResetState();
            BagSprites.ResetState();
            UiKit.ResetState();
            InputAdapter.BotHeld = null;
            InputAdapter.BotPressed = null;
            FeelConfig.BloomOn = true;
            FeelConfig.FxOn = true;

            var root = new GameObject(RootName);
            Zone.CreateMain(root.transform);
            root.AddComponent<GameClock>();
            if (NetMode.NoViews) { StartWithoutViews(root); return; }
            root.AddComponent<DamageNumber>();

            Camera cam = SetupCamera();
            WorldBuilder.Build(root.transform);
            SlashEffect.Init(root.transform);
            SwordTrail.Init(root.transform);
            ImpactFx.Init(root.transform);
            BurstFx.Init(root.transform);
            ComboProjectile.Init(root.transform);
            VfxAnim.Init(root.transform);
            ShockRing.Init(root.transform);
            DaggerFx.Init(root.transform);
            AssassinAttackFx.Init(root.transform); // painted Assassin combo FX (2026-11-08 board)
            RuneFx.Init(root.transform);
            HolySmite.Init(root.transform);
            UltimateFx.Init(root.transform);
            GameSfx.Init(root.transform);
            GameMusic.Init(root.transform);
            GameMusic.Play(MapRegistry.Current.Music);
            ScreenFlash.ResetState();

            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.Target = null;
            CameraWheelZoom.Attach(cam); // PC only: mouse-wheel zoom, read from PlayerPrefs before the first Configure
            follow.Configure();
            // Frame the entrance behind the class select screen until a hero exists.
            cam.transform.position = new Vector3(GameConfig.HeroStart.x + 40f, GameConfig.HeroStart.y + 30f, -10f);

            if (!NetMode.IsClient && MapRegistry.Current.Hostile) MonsterSpawner.SpawnAll(root.transform); // a client shows the server's monsters instead; the village is a safe town
            GameSession session = GameSession.Create(root.transform, follow);
            root.AddComponent<NameTags>();
            root.AddComponent<PlayerIndicatorRing>(); // online and offline: mint double ring under your own hero only (unlike any buff ring)
            root.AddComponent<LocalHeroMarker>(); // online: chevron over your hero when someone stands in front of it
            root.AddComponent<TargetMarker>();    // red ring + fixed HP bar: online the monster you hit last; online and offline the Warrior's locked / walked-to monster

            // Bloom (Built-in pipeline OnRenderImage) + F6 / F hotkeys; the camera is switched to HDR by BloomEffect.
            var bloom = cam.GetComponent<BloomEffect>();
            if (bloom == null) bloom = cam.gameObject.AddComponent<BloomEffect>();
            root.AddComponent<FeelHotkeys>().Init(bloom);
            MapTeleportTestList.Attach(root); // TEST builds, offline: M world map + list of every map, click = teleport
            // DayNightCycle is intentionally not attached; the world stays at neutral daytime.
            GroundShadowRenderer.Attach(cam); // FakeSun soft shadows: unit blobs + baked prop shadows, max-opacity mask (`--shadows off` = old unit ellipses)
            View25DWorld.AttachIfRequested(root, cam); // 2.5D maps (View25D.Maps, + Hydra arena with --view25d); after bloom: the atmosphere pass runs last
            RenderScaleCamera.Attach(cam);            // world camera at RenderScale.Current (Settings > Resolution / Dynamic resolution), HUD stays native
            FpsOverlay.Attach(root);                  // test / dev builds: FPS + ms readout under the status block (F12 hides)
            FpsLog.AttachIfRequested(root);           // --fps-log: uncapped frame rate, average logged every 5 s

            root.AddComponent<Hud>();
            RpgHud.Create(root.transform);
            TouchControls.Create(root.transform);
            Minimap.Create(root.transform); // above the touch layer, under the windows
            MapTransfer.Create(root.transform); // portals + fade between maps (offline)
            WindowsHost.Create(root.transform); // dialogue, quest offer, chat windows + the Talk prompt (above the touch layer)
            CharacterListScreen.Create(root.transform); // Select Character (beach journal; online after login, offline at start / Change hero): CREATE -> the camp below
            CharacterCampScreen.Create(root.transform); // the Create Character camp (one screen: class by tapping a hero at camp + name), replaces the class + look steps
            session.StartFromCommandLine();
            DebugCapture.AttachIfRequested(root, session);
            AstralKinDemo.AttachIfRequested(root); // `--astral-lineup`: 18 Astral Kin idle-down figures near the start (demo)
            AstralKinBuddy.AttachIfRequested(root); // `--astral-buddy mechanic-rabbit`: a second hero standing still beside the hero (style compare)
            BeachPropsDemo.AttachIfRequested(root); // `--soft-cel --beach-props a|b`: ChatGPT's two Beach 1 prop styles to compare (demo)
        }

        /// <summary>
        /// Dedicated server world: the zones of every map, their monsters (ZoneHost) and the bolt pool, with no camera, ground sprite, FX, audio, HUD, touch controls or
        /// class select. Heroes arrive later as headless entities (HeroController.InitHeadless).
        /// </summary>
        static void StartWithoutViews(GameObject root)
        {
            ComboProjectile.Init(root.transform);
            if (NetMode.IsClient)
            {
                // Unattended bot client (-nographics): the real client code path -- NetClient, proxies as view-less entities, input sender, bots -- without a camera or any art.
                GameSession bot = GameSession.Create(root.transform, null);
                bot.StartFromCommandLine();
                DebugCapture.AttachIfRequested(root, bot);
                return;
            }
            if (!NetMode.IsHeadless) { Debug.LogError("[ZenoniaProto] --nographics needs --mode server or --mode client"); Application.Quit(); return; }
            if (HeadlessBench.AttachIfRequested(root)) { MonsterSpawner.SpawnAll(root.transform); return; } // benchmark: Frost Hollow in the plain single zone, its own heroes, no network
            if (ZoneServer.Begin(root) == null) Application.Quit();
        }

        static Camera SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            return cam;
        }
    }
}
