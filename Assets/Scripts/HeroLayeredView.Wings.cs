using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Worn wings (plans/261208-1100-warrior-wings, cosmetic, WingsCatalog). Art: Resources/Sprites/wings/&lt;key&gt;.png = 5 painted views
    /// (down, down-right, right, up-right, up; the left dirs mirror 3..1) + Data/wings/&lt;key&gt;.json (cell size, per view the neck pivot, behind /
    /// in front of the body, split into two wings for the flap). Tools/build-wings-overlay.py.
    /// The wings ride the frame's neck anchor (the body's HeadAnchor), so they follow idle, hover, fly and attack bodies alike. The flap is code
    /// (user approved 08/12 over pre-drawn frames; since 09/12 a bird hinge, WingsFlapShear, not a turn that tore the pair apart): each wing swings about its root near the spine, ChatGPT's amplitudes: idle ±15° / 1.6 s,
    /// fly ±30° / 0.8 s, attack up to 35°. Front / 3/4 views: the near and far wing are the two halves of the cell left / right of the pivot; the
    /// side view swings the whole pair with a horizontal squash.
    /// </summary>
    public sealed partial class HeroLayeredView
    {
        [System.Serializable] class WingsView { public float px, py, ax, ay, mx; public bool behind, split; } // ax, ay: neck point minus head anchor (female whole-cell heads), 0 = the anchor is the neck
        // mx: screen px the MIRRORED view (left dirs) moves sideways: the painted left bodies are not mirrors of the right ones (archer up-left is
        // ~40 px narrower on the wing side than up-right mirrored => the wing floated off the shoulder, 08/12). build-wings-overlay.py measures it.
        [System.Serializable] class WingsJson { public int cellW, cellH; public float size = 1f; public WingsView[] views; }

        sealed class WingsArt { public WingsJson Meta; public Sprite[] Whole, Left, Right; }
        static readonly System.Collections.Generic.Dictionary<string, WingsArt> wingsArt = new System.Collections.Generic.Dictionary<string, WingsArt>();

        SpriteRenderer wingL, wingR; // the art, each on a child of its pivot (WingsFlapShear needs two transforms)
        Transform wingRoot, wingPivotL, wingPivotR; // "L_WingL" / "L_WingR": jet FX (WingsJetFxRo3) ride these
        string wingsKey;
        /// <summary>Flap angle (degrees) of this frame, set by the renderer before Show (0 = wings at rest as painted).</summary>
        public float WingsFlapDeg;
        /// <summary>True while the hero moves on wings (fly body), set with WingsFlapDeg: jet wings thrust harder.</summary>
        public bool WingsFlying;
        WingsJetFx.Handle jet; // engine thrust FX of jet wings (WingsJetFx: mechanic-t3)

        /// <summary>Wings art key ("warrior-t1"), null = no wings.</summary>
        public void SetWings(string key, int glow = 0, string glowColor = null) { wingsKey = string.IsNullOrEmpty(key) ? null : key; wingsGlow = key == null ? 0 : glow; wingsGlowColor = glowColor; }
        int wingsGlow;
        string wingsGlowColor; // "#RRGGBB" per class design (WingsDef.GlowColor), null = Warrior gold
        WingsSparkle sparkle;

        internal static readonly bool OldCutWings = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--wings-old-cut") >= 0;

        WingsArt LoadWings(string key)
        {
            WingsArt art;
            if (wingsArt.TryGetValue(key, out art)) return art;
            // `--wings-old-cut` (user 26/12/2026, compare): Mechanic's old down view with the spine cut out (before the intact-wings fix)
            string sub = OldCutWings && key.StartsWith("mechanic", System.StringComparison.Ordinal) ? "old-cut/" : "";
            TextAsset ta = Resources.Load<TextAsset>("Data/wings/" + sub + key);
            Texture2D tex = Resources.Load<Texture2D>("Sprites/wings/" + sub + key);
            art = null;
            if (ta != null && tex != null)
            {
                WingsJson m = JsonUtility.FromJson<WingsJson>(ta.text);
                if (m != null && m.views != null && m.views.Length >= 5 && tex.width >= m.cellW * 5 && tex.height >= m.cellH) // a strip over the 4096 import cap comes in shrunk: no wings rather than a throw every frame
                {
                    art = new WingsArt { Meta = m, Whole = new Sprite[5], Left = new Sprite[5], Right = new Sprite[5] };
                    for (int v = 0; v < 5; v++)
                    {
                        WingsView w = m.views[v];
                        float x0 = v * m.cellW, pyUp = m.cellH - w.py; // texture y is up
                        art.Whole[v] = Make(tex, new Rect(x0, 0, m.cellW, m.cellH), new Vector2(w.px / m.cellW, pyUp / m.cellH));
                        if (!w.split) continue;
                        float splitX = Mathf.Round(w.px);
                        art.Left[v] = Make(tex, new Rect(x0, 0, splitX, m.cellH), new Vector2(1f, pyUp / m.cellH)); // pivot on its root (the spine)
                        art.Right[v] = Make(tex, new Rect(x0 + splitX, 0, m.cellW - splitX, m.cellH), new Vector2(0f, pyUp / m.cellH));
                    }
                }
            }
            wingsArt[key] = art;
            return art;
        }

        // FullRect: the default Tight mesh trims thin anti-aliased points (Mechanic T3 blade tips came out cut, user 26/12/2026)
        Sprite Make(Texture2D tex, Rect r, Vector2 pivot) { return Sprite.Create(tex, r, pivot, set.Ppu, 0, SpriteMeshType.FullRect); }

        void EnsureWingRenderers()
        {
            if (wingRoot != null) return;
            wingRoot = new GameObject("L_Wings").transform;
            wingRoot.SetParent(root, false);
            wingPivotL = new GameObject("L_WingL").transform; wingPivotL.SetParent(wingRoot, false);
            wingPivotR = new GameObject("L_WingR").transform; wingPivotR.SetParent(wingRoot, false);
            wingL = ProceduralSprites.Child(wingPivotL, "Art", null);
            wingR = ProceduralSprites.Child(wingPivotR, "Art", null);
        }

        void HideWings()
        {
            if (sparkle != null) sparkle.Set(0, 0, 1f);
            WingsJetFx.Hide(jet);
            if (wingL != null) wingL.sprite = null;
            if (wingR != null) wingR.sprite = null;
        }

        /// <summary>h: the frame's neck anchor; mirror: the body row is a mirrored right row.</summary>
        void PlaceWings(HeroLayeredSet.HeadAnchor h, int dir8, bool mirror, Color tint, int orderBase, float breathY)
        {
            WingsArt art = wingsKey != null && h != null ? LoadWings(wingsKey) : null;
            if (art == null) { HideWings(); return; }
            EnsureWingRenderers();
            if (wingsGlow > 0 && sparkle == null) sparkle = WingsSparkle.Attach(wingRoot);
            if (sparkle != null) sparkle.Set(wingsGlow, orderBase + (art.Meta.views[PaintedRow[dir8]].behind ? Ord.HairBack : Ord.WingsFront), set.Ppu, wingsGlowColor);
            int v = PaintedRow[dir8];
            bool flip = dir8 >= 5; // left dirs: the painted right view mirrored about its pivot
            WingsView w = art.Meta.views[v];
            float mx = flip ? (mirror ? -w.mx : w.mx) : 0f; // Local mirrors x on a mirrored body row, so pre-flip the offset there
            Vector2 p = Local(h.x + w.ax + mx, h.y + w.ay, mirror);
            wingRoot.localPosition = new Vector3(p.x, p.y * breathY, w.behind ? 0.003f : -0.0005f); // behind the body on the down / side views
            float size = art.Meta.size > 0f ? art.Meta.size : 1f; // per-tier size about the root (T2 +9 %, ChatGPT in-game review 08/12)
            wingRoot.localScale = new Vector3(size, size, 1f);
            int order = orderBase + (w.behind ? Ord.HairBack : Ord.WingsFront);
            jet = WingsJetFx.Place(jet, wingRoot, wingsKey, v, flip, order, set.Ppu, WingsFlying);
            Color c = new Color(1f, 1f, 1f, tint.a);
            float a = WingsFlapDeg;
            if (w.split && art.Left[v] != null)
            {
                // Bird flap (09/12 user): each half hinges at the spine, its span swings up / down, the spine edge stays joined (WingsFlapShear).
                Sprite leftS = flip ? art.Right[v] : art.Left[v], rightS = flip ? art.Left[v] : art.Right[v];
                Draw(wingL, leftS, flip, c, order); Draw(wingR, rightS, flip, c, order);
                wingL.transform.localPosition = Vector3.zero; wingR.transform.localPosition = Vector3.zero;
                WingsFlapShear.Apply(wingPivotL.transform, wingL.transform, a, -1);
                WingsFlapShear.Apply(wingPivotR.transform, wingR.transform, a, 1);
            }
            else
            {
                Draw(wingL, art.Whole[v], flip, c, order);
                wingR.sprite = null;
                wingL.transform.localPosition = Vector3.zero;
                // side view: the pair spreads behind the body (left of the pivot facing right): the same hinge, half the swing
                WingsFlapShear.Apply(wingPivotL.transform, wingL.transform, a * 0.5f, flip ? 1 : -1);
                WingsFlapShear.Reset(wingPivotR.transform, wingR.transform);
            }
        }
    }
}
