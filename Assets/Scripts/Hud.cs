using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// IMGUI HUD (top-left, below the UGUI RpgHud block with level / HP / MP / EXP / potions): class skill line, FPS readout identical in spirit
    /// to the web one (avg FPS and worst frame, refreshed twice a second), controls, and the Frostfang King boss bar (top centre) while the boss is alive.
    /// Everything but the boss bar is hidden by default (F8 shows it) and while the inventory window is open.
    /// Strings are rebuilt only when their value changes, so the HUD itself does not generate per-frame garbage.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        const float RefreshSeconds = 0.5f;
        float windowTime, worstMs;
        int frames, shownFps;
        int shownWorstMs;
        string fpsText = "FPS --";
        string toggleText = "";
        string bossText = "";
        int toggleState = -1;
        int lastBossHp = -1;
        GUIStyle label, small, center;

        /// <summary>Always start with Debug Look / FPS / key help hidden. F8 toggles it for this session only.</summary>
        bool debugHud;
        internal static bool Hidden { get; private set; }
        CanvasGroup visibility;
        bool faded;

        internal static void ToggleVisibility()
        {
            Hidden = !Hidden;
            if (!Hidden) TouchControls.RestoreButtons();
        }

        void LateUpdate()
        {
            // Windows share UiCanvas. Let them take input when opened by keyboard.
            bool hide = Hidden && GameSession.Hero != null && !UiWindows.BlocksGameplay &&
                !InventoryPanel.IsOpen && !HeroChangeScreen.IsOpen && !AccountScreenGui.MenuOpen;
            if (hide == faded && (!hide || visibility)) return;
            if (hide && !visibility) visibility = UiKit.Canvas(transform).gameObject.AddComponent<CanvasGroup>();
            if (visibility)
            {
                visibility.alpha = hide ? 0f : 1f;
                visibility.blocksRaycasts = !hide;
                visibility.interactable = !hide;
            }
            faded = hide;
        }

        void OnDisable()
        {
            Hidden = faded = false;
            if (visibility) Destroy(visibility);
        }

        void Update()
        {
            if (GameSession.Hero != null && !UiWindows.ChatTyping && Input.GetKeyDown(KeyCode.F11) && !ShiftKey.Held()) // Shift+F11 = DevReviveKey
                ToggleVisibility();
            if (InputAdapter.Pressed(GameKey.DebugHudToggle))
            {
                debugHud = !debugHud;
            }
            float dt = Time.unscaledDeltaTime; // real frame time (hit-stop does not hide hitches)
            frames++;
            windowTime += dt;
            worstMs = Mathf.Max(worstMs, dt * 1000f);
            if (windowTime >= RefreshSeconds)
            {
                shownFps = Mathf.RoundToInt(frames / windowTime);
                shownWorstMs = Mathf.RoundToInt(worstMs);
                fpsText = "FPS " + shownFps + "  ·  max " + shownWorstMs + "ms";
                frames = 0; windowTime = 0f; worstMs = 0f;
            }
        }

        /// <summary>Video capture: only the boss bar from this IMGUI layer (no skill line / FPS / help); the touch controls hide too.</summary>
        public static bool CaptureClean;

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            HeroController hero = GameSession.Hero;
            if (hero == null || HeroChangeScreen.IsOpen) return; // the hero select is showing; IMGUI would draw on top of it
            ScreenFlash.Draw(); // under the HUD
            if (Hidden) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
                center = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            float s = Screen.height / 640f;
            label.fontSize = Mathf.RoundToInt(15f * s);
            small.fontSize = Mathf.RoundToInt(12f * s);
            center.fontSize = Mathf.RoundToInt(14f * s);

            if (InventoryPanel.IsOpen || CaptureClean || !debugHud) { DrawBossBar(s); GUI.color = Color.white; return; }

            // Signature skill (L) with cooldown, under the UGUI level / HP / MP / EXP block
            float x = 12f * s, w = 236f * s, h = 20f * s;
            float y = (RpgHud.BlockHeight + 12f) * s;
            if (hero.Rpg != null)
            {
                float cd = hero.SkillCooldownLeftMs;
                string txt = "[T] skills  " + MagazineLine(hero.Rpg) + (cd > 0f ? "   [L] cd " + (cd / 1000f).ToString("F1") + "s" : "");
                small.normal.textColor = new Color(0.6f, 1f, 0.7f);
                Fill(new Rect(x - 2f, y, 560f * s, 18f * s), new Color(0.03f, 0.06f, 0.1f, 0.8f));
                GUI.Label(new Rect(x + 4f * s, y, 556f * s, 18f * s), txt, small);
            }
            y -= 6f * s;

            // FPS (green near 60+, amber when dipping, red when laggy)
            Color fpsColor = shownFps >= 55 ? new Color(0.49f, 1f, 0.6f) : shownFps >= 40 ? new Color(1f, 0.84f, 0.42f) : new Color(1f, 0.42f, 0.42f);
            if (!FpsOverlay.Visible) // the always-on FpsOverlay already shows it
            {
                Fill(new Rect(x - 2f, y + h + 8f * s, 190f * s, 20f * s), new Color(0.03f, 0.07f, 0.12f, 0.8f));
                label.normal.textColor = fpsColor;
                GUI.Label(new Rect(x + 6f * s, y + h + 8f * s, 190f * s, 20f * s), fpsText, label);
            }

            small.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
            float ly = y + h + 34f * s;
            Fill(new Rect(x - 4f, ly - 2f, 560f * s, 112f * s), new Color(0.03f, 0.07f, 0.12f, 0.72f)); // keeps the text readable on bright snow
            GUI.Label(new Rect(x, ly, 600f * s, 18f * s), hero.GearLabel, small);
            GUI.Label(new Rect(x, ly + 18f * s, 600f * s, 18f * s), "Move WASD/Arrows   Attack J/Space (" + hero.Class.ComboLabel + ")   Dash K", small);
            GUI.Label(new Rect(x, ly + 36f * s, 600f * s, 18f * s), "[B] Inventory / enhance   [1] HP potion   [2] MP potion   Loot: walk over it", small);
            GUI.Label(new Rect(x, ly + 54f * s, 600f * s, 18f * s), VisualPresetManager.Available ? "F6 Archer   F7 Anime   F8 Original   Shift+F8 Soft   F9 Split   F11 HUD   F12 / Shift+F12 outline   Ctrl+F12 Bloom" :"Switch class F1 Warrior F2 Wizard F3 Mechanic F4 Assassin F5 Cleric F6 Archer F11 HUD (own save)   [F12 / Shift+F12] outline   [Ctrl+F12] bloom[F7] touch buttons   [F9] collision  [Ctrl+F9] edit it", small);
            ly += 18f * s;
            int state = (FeelConfig.BloomOn ? 1 : 0) | (FeelConfig.FxOn ? 2 : 0);
            if (state != toggleState)
            {
                toggleState = state;
                toggleText = "[F12] Bloom: " + (FeelConfig.BloomOn ? "ON" : "OFF") + "    [F] Effects: " + (FeelConfig.FxOn ? "ON" : "OFF") + "    (toggle to A/B compare)";
            }
            small.normal.textColor = new Color(1f, 0.9f, 0.55f, 0.95f);
            GUI.Label(new Rect(x, ly + 54f * s, 600f * s, 18f * s), toggleText, small);
            DrawBossBar(s);
            GUI.color = Color.white;
        }

        const float BossBarRange = 160f; // world units (10 tiles), roughly the half-width of the screen plus a margin

        /// <summary>The boss whose bar is shown: the Wanted Boss when it is near the hero (a raid fights it), else the map boss when near, else null.</summary>
        public static Monster BarBoss()
        {
            HeroController hero = GameSession.Hero;
            if (hero == null) return null;
            Monster w = Monster.Wanted, b = Monster.Boss;
            if (w != null && !w.IsDying && (w.Feet - hero.Position).sqrMagnitude < BossBarRange * BossBarRange) return w;
            return b != null && !b.IsDying && (b.Feet - hero.Position).sqrMagnitude < BossBarRange * BossBarRange ? b : null;
        }

        public static bool BossBarVisible() { return BarBoss() != null; }


        void DrawBossBar(float s)
        {
            if (UiScreens.UseNew(UiScreen.Boss) || RoHud.Active) return; // the Adventure Paper bar (BossBarView) / the RO Soft bar (RoHudBossBar) shows the boss instead
            Monster boss = BarBoss();
            if (boss == null) return;
            int hp = Mathf.CeilToInt(boss.Hp);
            if (hp != lastBossHp) { lastBossHp = hp; bossText = boss.DisplayName + "   " + hp + " / " + (int)boss.MaxHp; }
            float w = 360f * s, h = 24f * s, x = (Screen.width - w) * 0.5f, y = 14f * s;
            Fill(new Rect(x - 2f, y - 2f, w + 4f, h + 4f), new Color(0.03f, 0.04f, 0.08f, 0.9f));
            Fill(new Rect(x, y, w * Mathf.Clamp01(boss.Hp / boss.MaxHp), h), new Color(0.35f, 0.7f, 1f));
            center.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y, w, h), bossText, center);
        }

        /// <summary>Magazine slots 1-8 as "1 Arcane Bolt  2 -  3 Fireball ..." (skill tree loadout; "-" = empty).</summary>
        static string MagazineLine(Rpg.PlayerState p)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Rpg.SkillLoadout.Slots; i++)
            {
                Rpg.SkillDef d = Rpg.SkillTable.Get(p.ClassId, p.Loadout[i]);
                sb.Append(i + 1).Append(' ').Append(d != null ? d.Name : "-").Append("  ");
            }
            return sb.ToString();
        }

        static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
