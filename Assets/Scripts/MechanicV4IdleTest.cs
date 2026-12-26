#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Temporary A/B test (24/12/2026, user: "bỏ r3 vào game của mình ở nút del", then "làm idle lại cho các nhân vật còn lại"): Delete swaps the
    /// standing idle-down pose of the Astral Kin hero for ChatGPT's "Cozy Storybook" V4 painting of that figure
    /// (Sprites/astral-kin/v4-idle/&lt;figure&gt;.png + Data/astral-kin/v4-idle.json, Tools/build-astral-v4-idle-test.py), drawn with the plain sprite
    /// shader (its outline is painted, no ink pass). `--mechanic-v4` / `--v4-idle` start with it on (captures). Only idle facing down changes;
    /// walking, attacks, riding and the other directions keep the current art. Ticked by FeelHotkeys, drawn by AstralKinDemo.
    /// </summary>
    public static class MechanicV4IdleTest
    {
        [System.Serializable] class Entry { public string figure; public float height, feetX, feetY; }
        [System.Serializable] class Table { public Entry[] figures; }

        public static bool On { get; private set; }
        /// <summary>Insert (or `--r5`): Mechanic R5 walk / idle sheet (R4 with a slightly thicker, darker outline) instead of R4; `--r5-flip S` toggles once at S s.</summary>
        public static bool R5 { get; private set; }
        static bool argChecked;
        static float flipAt, r5FlipAt;
        static Material plain;
        static Table table;
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        static bool DeleteDown()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Delete);
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb[Key.Delete].wasPressedThisFrame;
#else
            return false;
#endif
        }

        static bool InsertDown()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Insert);
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb[Key.Insert].wasPressedThisFrame;
#else
            return false;
#endif
        }

        public static void Tick()
        {
            if (!argChecked)
            {
                argChecked = true;
                string[] a = System.Environment.GetCommandLineArgs();
                On = System.Array.IndexOf(a, "--mechanic-v4") >= 0 || System.Array.IndexOf(a, "--v4-idle") >= 0;
                // `--v4-idle-flip S`: toggle once at S seconds, so one capture run (`--shots 8,10`) shoots old and new in the very same scene
                int f = System.Array.IndexOf(a, "--v4-idle-flip");
                if (f >= 0 && f + 1 < a.Length) float.TryParse(a[f + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out flipAt);
                R5 = System.Array.IndexOf(a, "--r5") >= 0;
                int g = System.Array.IndexOf(a, "--r5-flip");
                if (g >= 0 && g + 1 < a.Length) float.TryParse(a[g + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r5FlipAt);
            }
            if (flipAt > 0f && Time.time >= flipAt) { flipAt = 0f; On = !On; }
            if (r5FlipAt > 0f && Time.time >= r5FlipAt) { r5FlipAt = 0f; R5 = !R5; }
            if (!UiWindows.ChatTyping && InsertDown()) { R5 = !R5; Debug.Log("[ZenoniaProto] Mechanic sheet: " + (R5 ? "R5" : "R4") + " (Insert)"); }
            if (UiWindows.ChatTyping || !DeleteDown()) return;
            On = !On;
            Debug.Log("[ZenoniaProto] Astral idle: " + (On ? "V4 Cozy Storybook (Delete)" : "current art"));
        }

        /// <summary>The V4 idle-down sprite of `figure` (feet pivot, world height from the table at the hero's `ppu`); null when it has none.</summary>
        public static Sprite For(string figure, float ppu)
        {
            if (figure == null) return null;
            Sprite s;
            if (Sprites.TryGetValue(figure, out s)) return s;
            if (table == null)
            {
                TextAsset ta = Resources.Load<TextAsset>("Data/astral-kin/v4-idle");
                table = ta != null ? JsonUtility.FromJson<Table>(ta.text) : new Table();
            }
            Entry e = table.figures == null ? null : System.Array.Find(table.figures, x => x.figure == figure);
            Texture2D tex = e != null ? Resources.Load<Texture2D>("Sprites/astral-kin/v4-idle/" + figure) : null;
            // `height` = the figure's height in hero-ppu pixels (ears / antlers to soles), measured against the current idle on screen.
            s = tex == null || e.height <= 0 ? null : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(e.feetX, e.feetY),
                tex.height * ppu / e.height, 0, SpriteMeshType.FullRect);
            Sprites[figure] = s;
            return s;
        }

        static Material Plain
        {
            get { if (!plain) plain = new Material(Shader.Find("Sprites/Default")); return plain; }
        }

        /// <summary>One hero's overlay: hides the figure's renderers and draws the V4 still while the hero stands facing down.</summary>
        public sealed class Overlay
        {
            readonly Transform root;
            readonly SpriteRenderer shadow, sr, srNext;   // srNext: the next trick key cross-fading in (smooth key changes)
            readonly List<Renderer> hidden = new List<Renderer>(), scratch = new List<Renderer>();

            public Overlay(Transform root, SpriteRenderer shadow)
            {
                this.root = root; this.shadow = shadow;
                sr = ProceduralSprites.Child(root, "V4Idle", null);
                sr.sharedMaterial = Plain;
                sr.enabled = false;
                srNext = ProceduralSprites.Child(root, "V4IdleNext", null);
                srNext.sharedMaterial = Plain;
                srNext.enabled = false;
            }

            /// <summary>Start of the frame, before the figure draws: gives the hidden renderers back.</summary>
            public void Restore()
            {
                sr.enabled = srNext.enabled = false;
                foreach (Renderer r in hidden) if (r != null) r.enabled = true;
                hidden.Clear();
            }

            // Playful idle tricks (25/12/2026, user: "sư tử có trò sẵn rồi mà"): the old layered lion idle has a sword trick and a sneeze;
            // ChatGPT repainted their key poses in R5 (Sprites/astral-kin/walk/flat/<figure>-trick-<name>-r5, 3x2 cells of the walk cell
            // layout, Tools/build-warrior-lion-flat-walk.py trick). They follow the layered rig's OWN timeline (AstralKinWalkFigure.IdleTrickFrame,
            // still running hidden under this overlay), so its sneeze cloud / sword-impact fx stay on the pose ("2 cái trò vui bị lệch").
            // warrior-walk.json idleDown: specials 0 = data frames 2..16 (sword), 1 = 17..24 (sneeze) -> painted cell per data frame.
            // sword (25/12 redraw, user: "vung kiếm lên, kiếm nặng quá rớt chạm đất" + "thiếu step quay về idle"): 8 cells = crouch, heave,
            // overhead wobble, losing it, CLANG (tip in the ground, fx at data frame 9), sheepish, pull it out, back to the idle pose
            // + 25/12 "đang cắm kiếm xuống mà đổi qua default ko dính dáng gì": cells 8 (sword pops free) / 9 (swing back to the carry) on
            // the new data frames 25 / 26 appended to special 0, then cell 7 (idle, sheepish glance) before the still idle
            static readonly int[] SwordCells = { 0, 1, 2, 2, 2, 3, 3, 4, 4, 5, 5, 5, 5, 6, 8 };
            static readonly int[] SwordTail = { 9, 7 };   // data frames 25, 26
            static readonly int[] SneezeCells = { 1, 2, 2, 4, 3, 5, 5, 0 };
            static readonly Dictionary<string, Sprite[]> Tricks = new Dictionary<string, Sprite[]>();

            static Sprite[] TrickCells(string figure, string name, float ppu)
            {
                string key = figure + "-trick-" + name;
                if (Tricks.TryGetValue(key, out Sprite[] cells)) return cells;
                var tex = Resources.Load<Texture2D>("Sprites/astral-kin/walk/flat/" + key + "-r5");
                cells = null;
                if (tex != null)
                {
                    // sword: 4 x 2 roomy cells (build-warrior-lion-flat-walk.py TRICK_CELL); sneeze: 3 x 2 walk cells (warrior-walk.json)
                    bool big = name == "sword";
                    int cols = big ? 5 : 3;   // sword: 5 x 2 (10 keys)
                    float cw = big ? 520 : 420, ch = big ? 560 : 470, fx = big ? 260 : 210, sole = big ? 550 : 460;
                    float k = tex.width / (cw * cols);
                    cells = new Sprite[cols * 2];
                    for (int n = 0; n < cells.Length; n++)
                        cells[n] = Sprite.Create(tex, new Rect((n % cols) * cw * k, tex.height - (n / cols + 1) * ch * k, cw * k, ch * k),
                            new Vector2(fx / cw, (ch - sole) / ch), ppu * k);
                }
                Tricks[key] = cells;
                return cells;
            }

            /// <summary>The painted trick cell for the rig's idle data frame `trickFrame`, or null (plain idle / no sheet).</summary>
            static Sprite Trick(string figure, float ppu, int trickFrame)
            {
                if (trickFrame >= 2 && trickFrame < 2 + SwordCells.Length)
                    return TrickCells(figure, "sword", ppu)?[SwordCells[trickFrame - 2]];
                if (trickFrame >= 25 && trickFrame < 25 + SwordTail.Length)
                    return TrickCells(figure, "sword", ppu)?[SwordTail[trickFrame - 25]];
                if (trickFrame >= 17 && trickFrame < 17 + SneezeCells.Length)
                    return TrickCells(figure, "sneeze", ppu)?[SneezeCells[trickFrame - 17]];
                return null;
            }

            /// <summary>End of the frame, after the figure drew. `rig` = the layered lion (null for other heroes): its idle timeline picks the
            /// trick key, and its tween / squash / lean / breathing drive this picture (25/12: "chuyển cảnh trông gượng gạo và ko mượt").</summary>
            public void Apply(HeroController me, bool moving, string figure, float ppu, int order, AstralKinWalkFigure rig = null)
            {
                if (moving || me.IsDead || me.Riding != null || me.IsBasicAttacking || me.IsCasting) return;
                if (!On) return;
                // Facing 0 down = <figure>, 1 up = <figure>-up, 2 left = <figure>-left, 3 right = <figure>-right (24/12 Warrior lion);
                // no sprite for that facing = keep the current art
                int fc = me.Facing;
                Sprite still = For(fc == 0 ? figure : figure + (fc == 1 ? "-up" : fc == 2 ? "-left" : "-right"), ppu);
                // 25/12 user: "làm cái sprite 2 trò mới y chang sprite cũ, chỉ đổi qua tông màu mới": while an idle trick plays, the layered
                // rig itself draws it with its R5-repainted layers (AstralKinWalkFigure.Beach.cs Display, Sprites/astral-kin-r5/), so step aside.
                // (The ChatGPT-invented trick sheets / Trick() mapping below are kept but unused.)
                int trickFrame = rig != null && fc == 0 ? rig.IdleTrickFrame : -1;
                if (trickFrame >= 0) return;
                if (still == null) return;
                Show(still, order, rig, fc);
            }

            /// <summary>Hides the figure's renderers and draws `s` at the feet (with the rig's squash / lean / breathing when given).</summary>
            void Show(Sprite s, int order, AstralKinWalkFigure rig, int fc)
            {
                root.GetComponentsInChildren(true, scratch);
                foreach (Renderer r in scratch)
                {
                    if (!r.enabled || r == sr || r == srNext || r == shadow) continue;
                    hidden.Add(r);
                    r.enabled = false;
                }
                // squash about the soles (anticipation / stretch + breathing) and lean, as the layered rig plays them (down / up views only:
                // the rig's layered idle runs there)
                bool motion = rig != null && fc <= 1;
                Vector3 scale = motion ? new Vector3(rig.IdleSquash.x, rig.IdleSquash.y, 1f) : Vector3.one;
                Quaternion lean = motion ? Quaternion.Euler(0f, 0f, rig.IdleLean) : Quaternion.identity;
                foreach (SpriteRenderer r in new[] { sr, srNext })
                {
                    r.transform.localPosition = Vector3.zero;
                    r.transform.localScale = scale;
                    r.transform.localRotation = lean;
                }
                sr.sprite = s;
                sr.color = Color.white;
                sr.sortingOrder = order + 3;
                sr.enabled = true;
                // No cross-fade between keys: two half-transparent poses read as a ghost image (user 25/12: "nhìn như bị dư ảnh").
                // Smoothness comes from more painted in-between keys instead; `next` is kept for that mapping check only.
                srNext.enabled = false;
            }
        }
    }
}
