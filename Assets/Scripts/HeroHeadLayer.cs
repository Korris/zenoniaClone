#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Head as its own layer (idle in every facing and walk; every class with head art): the body draws a headless sheet and the head of the chosen hairstyle goes on top,
    /// scaled (sy) and moved per frame by Data/classes/&lt;class&gt;/head-anchors.json (frame px, y down: the breathing).
    /// Art: Sprites/classes/&lt;class&gt;/body/headless/&lt;anim&gt;.png (same grid as body/bare) and Sprites/classes/&lt;class&gt;/heads/&lt;style&gt;/&lt;dir&gt;.png,
    /// a full 192 cell in the body's frame space with the head where frame 0 has it (Tools/build-head-layer.py).
    /// A frame uses the layer only when it has an anchor, a headless sheet row and a head for the style; everything else keeps the whole body.
    /// </summary>
    public sealed partial class HeroHeadLayer
    {
        [Serializable] class HeadFrame { public float x; public float y; public float s; public float sy; public float angle; } // s: uniform scale, sy: extra vertical scale (breathing), both about the cell bottom, 0 = 1
        [Serializable] class HeadAnim { public string anim; public string dir; public HeadFrame[] frames; }
        [Serializable] class HeadFile { public HeadAnim[] anims; }

        const int MaxStyles = 10;
        const float NearerZ = -0.001f; // same sorting order as the body, drawn just in front of it (the front gear and the fist stay above)

        readonly SpriteRenderer sr;
        readonly string root; // e.g. classes/warrior
        readonly Dictionary<string, HeadFrame[]> anchors = new Dictionary<string, HeadFrame[]>();
        readonly Dictionary<string, HeadFrame[]> outfitAnchors = new Dictionary<string, HeadFrame[]>();
        readonly Dictionary<string, Sprite[][]> headless = new Dictionary<string, Sprite[][]>();       // the class's Lv1 body
        readonly Dictionary<string, Sprite[][]> outfitHeadless = new Dictionary<string, Sprite[][]>(); // the worn armour outfit's (SetBodyFolder)
        readonly string headlessFolder; // Sprites/... folder of the Lv1 headless sheets
        string outfitFolder;            // Sprites/... folder of the outfit's headless sheets, null = none worn
        readonly Dictionary<string, Sprite> heads = new Dictionary<string, Sprite>(); // "style/dir" -> sprite, null = none painted
        readonly Dictionary<string, Sprite[][]> appearanceFrames = new Dictionary<string, Sprite[][]>();
        readonly HeroHairLayers hair; // shared bald face + hair layers (heads/face, heads/hair); null = one full head per style (heads/<style>)
        int style;

        /// <summary>Hair dye cycle (layered heads only): -1 = the style's own colour; ignored by full-head classes.</summary>
        public int HairDye
        {
            get { return hair != null ? hair.Dye : -1; }
            set { if (hair != null) hair.Dye = hair.PresetCount > 0 ? ((value + 1) % (hair.PresetCount + 1) + hair.PresetCount + 1) % (hair.PresetCount + 1) - 1 : -1; }
        }

        /// <summary>Number of hairstyles with a facing-down head (heads/0 .. heads/N-1).</summary>
        public int StyleCount { get; private set; }

        /// <summary>Chosen hairstyle; out of range wraps. Local look only for now (not saved, not networked).</summary>
        public int Style
        {
            get { return style; }
            set { style = StyleCount > 0 ? ((value % StyleCount) + StyleCount) % StyleCount : 0; }
        }

        HeroHeadLayer(Transform parent, string classRoot, HeadFile file)
        {
            root = classRoot;
            headlessFolder = "Sprites/" + classRoot + "/body/headless/";
            foreach (HeadAnim a in file.anims) if (a != null && a.frames != null) anchors[a.anim + "/" + a.dir] = a.frames;
            sr = ProceduralSprites.Child(parent, "Head", null);
            sr.transform.localPosition = new Vector3(0f, 0f, NearerZ);
            hair = HeroHairLayers.TryCreate(classRoot, sr);
            if (hair != null) StyleCount = hair.CountStyles(MaxStyles);
            else while (StyleCount < MaxStyles && HeadSprite(StyleCount, "down") != null) StyleCount++;
            LoadBaldBody(parent);
        }

        /// <summary>Head layer of a class, or null when it has no head-anchors.json or no heads/0 art (silently: the class draws its whole body).</summary>
        public static HeroHeadLayer Create(HeroClassDef cls, Transform parent)
        {
            if (cls == null || string.IsNullOrEmpty(cls.BareFolder) || !cls.BareFolder.EndsWith("/body/bare")) return null;
            string classRoot = cls.BareFolder.Substring(0, cls.BareFolder.Length - "/body/bare".Length);
            var asset = Resources.Load<TextAsset>("Data/" + classRoot + "/head-anchors");
            if (asset == null) return null;
            HeadFile file;
            try { file = JsonUtility.FromJson<HeadFile>(asset.text); }
            catch (Exception e) { Debug.LogError("[ZenoniaProto] head-anchors.json of " + classRoot + ": " + e.Message); return null; }
            if (file == null || file.anims == null) return null;
            var layer = new HeroHeadLayer(parent, classRoot, file);
            return layer.StyleCount > 0 ? layer : null;
        }

        /// <summary>The sprite the head renderer draws: the full head of a style, or for layered heads the shared bald face (hair goes on top).</summary>
        Sprite HeadSprite(int s, string dir)
        {
            if (hair != null) return hair.Face(dir);
            string key = s + "/" + dir;
            Sprite sp;
            if (!heads.TryGetValue(key, out sp)) heads[key] = sp = HeroHairLayers.LoadCell("Sprites/" + root + "/heads/" + key);
            return sp;
        }

        Sprite[] HeadlessRow(string anim, int row, bool outfitBody)
        {
            Dictionary<string, Sprite[][]> cache = outfitBody ? outfitHeadless : headless;
            Sprite[][] grid;
            if (!cache.TryGetValue(anim, out grid))
            {
                string path = (outfitBody ? outfitFolder : headlessFolder) + anim;
                grid = SpriteSheet.TryLoad(path) != null ? SpriteSheet.Grid(path, GameConfig.FramePx, GameConfig.FramePx, GameConfig.FramePpu, new Vector2(0.5f, 0f)) : null;
                cache[anim] = grid;
            }
            return SpriteSheet.Row(grid, row);
        }

        Sprite AppearanceFrame(string anim, int row, int frame, bool outfitBody)
        {
            string folder = outfitBody && outfitFolder != null ? outfitFolder : headlessFolder;
            folder = folder.Substring(0, folder.Length - "headless/".Length);
            string path = folder + "appearance/" + style + "/" + anim;
            Sprite[][] grid;
            if (!appearanceFrames.TryGetValue(path, out grid))
            {
                grid = SpriteSheet.TryLoad(path) != null
                    ? SpriteSheet.Grid(path, GameConfig.FramePx, GameConfig.FramePx, GameConfig.FramePpu, new Vector2(0.5f, 0f)) : null;
                appearanceFrames[path] = grid;
            }
            Sprite[] frames = SpriteSheet.Row(grid, row);
            return frames != null && frame >= 0 && frame < frames.Length ? frames[frame] : null;
        }

        /// <summary>
        /// For a frame drawn with the Lv1 bare body: the headless body sprite to draw instead, and the head placed on top; null (head hidden) when the frame keeps the whole body.
        /// </summary>
        /// outfitBody: the frame draws the worn outfit's bare sheet (its headless sheet is used); false = the Lv1 bare sheet (rows an outfit has not painted keep the Lv1 headless body too).
        public Sprite Apply(string anim, string dirName, int row, int frame, bool mirror, int bodyOrder, Color tint, bool outfitBody = false)
        {
            // Compiled appearance frames keep the authored face/neck on the body.
            // Hair selection changes the complete frame at the exact same index;
            // no independent head Transform can drift from this animation.
            Sprite appearance = AppearanceFrame(anim, row, frame, outfitBody);
            if (appearance != null) { Hide(); return appearance; }
            HeadFrame[] frames;
            if (mirror && dirName == "left") dirName = "right"; // HeroClassDef.MirrorLeft (Mechanic attack3/4): the right frame mirrored, its head and anchors too
            if (overHair != null) overHair.sprite = null;
            // Hair on the painted bald head (HeroHeadLayer.BaldBody.cs): the Lv1 body keeps its own head, only the hair is placed.
            // Armour outfits use their own bald sheet + hair anchors where painted (Wizard outfit D tiers, idle down), else the headless path below.
            Sprite bald = hair != null ? ApplyBaldBody(anim, dirName, row, frame, mirror, bodyOrder, tint, outfitBody && outfitFolder != null) : null;
            if (bald != null) return bald;
            Sprite head = HeadSprite(style, dirName);
            bool flipHead = false;
            if (head == null && dirName == "left") { head = HeadSprite(style, "right"); flipHead = head != null; } // left: the right head mirrored (anchors are registered against it)
            Sprite[] bodyRow = head != null && anchors.TryGetValue(anim + "/" + dirName, out frames) && frame < frames.Length && frames[frame] != null ? HeadlessRow(anim, row, outfitBody && outfitFolder != null) : null;
            if (bodyRow == null || frame >= bodyRow.Length || bodyRow[frame] == null) { Hide(); return null; }
            HeadFrame a = anchors[anim + "/" + dirName][frame];
            HeadFrame[] outfitFrames;
            if (outfitBody && outfitAnchors.TryGetValue(anim + "/" + dirName, out outfitFrames)
                && frame < outfitFrames.Length && outfitFrames[frame] != null)
                a = outfitFrames[frame];
            sr.sprite = head;
            sr.flipX = mirror != flipHead;
            sr.color = tint;
            sr.sortingOrder = bodyOrder;
            Transform t = sr.transform;
            t.localPosition = new Vector3((mirror ? -a.x : a.x) * GearOverlays.FrameUnit, -a.y * GearOverlays.FrameUnit, NearerZ);
            t.localRotation = Quaternion.Euler(0f, 0f, mirror ? a.angle : -a.angle); // clockwise in frame space, about the cell's bottom centre
            float sc = a.s > 0f ? a.s : 1f;
            t.localScale = new Vector3(sc, sc * (a.sy > 0f ? a.sy : 1f), 1f); // the sheet breathes by a vertical scale about the sole for most classes
            if (hair != null) hair.Show(style, flipHead ? "right" : dirName, sr.flipX, tint, bodyOrder); // children of the head: same move, scale and mirror
            return bodyRow[frame];
        }

        public void Hide() { sr.sprite = null; if (hair != null) hair.Hide(); if (overHair != null) overHair.sprite = null; }

        /// <summary>Body the head sits on: an armour outfit folder (e.g. classes/warrior/body/set-t1, painted in the Lv1 poses so the head anchors
        /// are shared) or null for the class's Lv1 body. Outfit anims without a headless sheet keep the outfit's whole body.</summary>
        public void SetBodyFolder(string outfitFolder)
        {
            string want = outfitFolder != null ? "Sprites/" + outfitFolder + "/headless/" : null;
            if (want == this.outfitFolder) return;
            this.outfitFolder = want;
            outfitHeadless.Clear();
            outfitAnchors.Clear();
            LoadOutfitHair(outfitFolder);
            // Larger outfits can raise the neck while keeping each hairstyle at its normal size.
            var asset = outfitFolder != null ? Resources.Load<TextAsset>("Sprites/" + outfitFolder + "/head-anchors") : null;
            if (asset != null)
            {
                try
                {
                    HeadFile file = JsonUtility.FromJson<HeadFile>(asset.text);
                    if (file != null && file.anims != null)
                        foreach (HeadAnim a in file.anims)
                            if (a != null && a.frames != null) outfitAnchors[a.anim + "/" + a.dir] = a.frames;
                }
                catch (Exception e) { Debug.LogError("[ZenoniaProto] outfit head-anchors: " + e.Message); }
            }
        }

        /// <summary>H in the editor and development builds: next hairstyle for the local hero. Temporary test key, read like DevBuffKey.</summary>
        public static bool CycleKeyPressed() { return HPressed(false); }

        /// <summary>Shift+H in test builds: next hair dye (layered heads; local look only, not saved or networked yet).</summary>
        public static bool DyeKeyPressed() { return HPressed(true); }

        /// <summary>Ctrl+H in test builds: next face style (layered sets with face layers: the Trickster modular test skin; local look only).</summary>
        public static bool FaceKeyPressed() { return HPressed(false, true); }

        /// <summary>Ctrl+Shift+H in test builds: next eye (iris) colour of the face layer (Trickster modular test skin; local look only).</summary>
        public static bool EyeKeyPressed() { return HPressed(true, true); }

        /// <summary>Shift+X / Shift+Z in test builds: next / previous shield art of a baked skin (independent of the sword tier); 0 = none.
        /// X / Z, not E / Q: the desktop web HUD maps Q / E to the HP / MP potions (InputAdapter.UseWebBindings), sword tier = X / Z (30/11).</summary>
        public static int ShieldKeyStep()
        {
            if (ReleaseBuild.IsRelease) return 0;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))) return 0;
            return Input.GetKeyDown(KeyCode.X) ? 1 : Input.GetKeyDown(KeyCode.Z) ? -1 : 0;
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null || !kb.shiftKey.isPressed) return 0;
            return kb[Key.X].wasPressedThisFrame ? 1 : kb[Key.Z].wasPressedThisFrame ? -1 : 0;
#else
            return 0;
#endif
        }

        /// <summary>True while Shift is held (X / Z then step the shield, not the sword tier).</summary>
        public static bool ShiftHeld()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#elif ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
#else
            return false;
#endif
        }

        static bool HPressed(bool shift, bool ctrl = false)
        {
            if (ReleaseBuild.IsRelease) return false; // test key like E / Q: on in every test build, off in a release
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.H) && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) == shift
                && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) == ctrl;
#elif ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            return kb != null && kb[Key.H].wasPressedThisFrame && kb.shiftKey.isPressed == shift && kb.ctrlKey.isPressed == ctrl;
#else
            return false;
#endif
        }
    }
}
